using System.Data;
using System.Text.Json;
using Microsoft.Data.SqlClient;

namespace BistWeb.Veri
{
    // Toplu BIST akisini saniyede bir kontrol eder. Veritabanina sunucu saatini
    // degil, veri saglayicinin bildirdigi gercek son islem zamanini yazar.
    public sealed class PiyasaVeriAkisi : BackgroundService
    {
        private static readonly TimeSpan YenilemeAraligi = TimeSpan.FromSeconds(1);
        private readonly Veritabani _db;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<PiyasaVeriAkisi> _logger;
        private DateTime _sonHataLogu = DateTime.MinValue;

        public PiyasaVeriAkisi(
            Veritabani db,
            IHttpClientFactory httpClientFactory,
            ILogger<PiyasaVeriAkisi> logger)
        {
            _db = db;
            _httpClientFactory = httpClientFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            await Guncelle(stoppingToken);
            using var zamanlayici = new PeriodicTimer(YenilemeAraligi);
            while (await zamanlayici.WaitForNextTickAsync(stoppingToken))
                await Guncelle(stoppingToken);
        }

        private async Task Guncelle(CancellationToken cancellationToken)
        {
            try
            {
                var hisseler = _db.Listele(
                    "SELECT HisseId, Sembol FROM Hisse ORDER BY Sembol",
                    r => (HisseId: (int)r["HisseId"], Sembol: (string)r["Sembol"]));
                if (hisseler.Count == 0)
                    return;

                var istemci = _httpClientFactory.CreateClient("PiyasaAkisi");
                var hisseIdleri = hisseler.ToDictionary(h => h.Sembol, h => h.HisseId, StringComparer.OrdinalIgnoreCase);
                var fiyatlar = new List<FiyatNoktasi>();

                // Spark ucu tek istekte en fazla 20 sembol kabul ediyor.
                foreach (var paket in hisseler.Chunk(20))
                {
                    var kodlar = string.Join(',', paket.Select(h => h.Sembol + ".IS"));
                    var adres = $"https://query1.finance.yahoo.com/v7/finance/spark?symbols={kodlar}&range=1d&interval=1m";
                    using var cevap = await istemci.GetAsync(adres, cancellationToken);
                    cevap.EnsureSuccessStatusCode();
                    await using var akis = await cevap.Content.ReadAsStreamAsync(cancellationToken);
                    using var belge = await JsonDocument.ParseAsync(akis, cancellationToken: cancellationToken);
                    fiyatlar.AddRange(FiyatlariOku(belge.RootElement, hisseIdleri));
                }

                if (fiyatlar.Count > 0)
                    Kaydet(fiyatlar);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                // Uygulama kapanirken normal iptal.
            }
            catch (Exception ex)
            {
                if (DateTime.UtcNow - _sonHataLogu >= TimeSpan.FromSeconds(30))
                {
                    _logger.LogWarning(ex, "Canlı piyasa akışı bu turda güncellenemedi.");
                    _sonHataLogu = DateTime.UtcNow;
                }
            }
        }

        private static List<FiyatNoktasi> FiyatlariOku(
            JsonElement kok,
            IReadOnlyDictionary<string, int> hisseIdleri)
        {
            var sonuc = new List<FiyatNoktasi>();
            if (!kok.TryGetProperty("spark", out var spark)
                || !spark.TryGetProperty("result", out var sonuclar)
                || sonuclar.ValueKind != JsonValueKind.Array)
                return sonuc;

            foreach (var sonucElemani in sonuclar.EnumerateArray())
            {
                var sembol = sonucElemani.GetProperty("symbol").GetString()
                    ?.Replace(".IS", "", StringComparison.OrdinalIgnoreCase);
                if (sembol is null || !hisseIdleri.TryGetValue(sembol, out var hisseId))
                    continue;

                if (!sonucElemani.TryGetProperty("response", out var yanitlar)
                    || yanitlar.GetArrayLength() == 0)
                    continue;

                var meta = yanitlar[0].GetProperty("meta");
                if (!OndalikOku(meta, "regularMarketPrice", out var sonFiyat)
                    || !meta.TryGetProperty("regularMarketTime", out var zamanElemani)
                    || !zamanElemani.TryGetInt64(out var unixZamani))
                    continue;

                decimal? oncekiKapanis = null;
                if (OndalikOku(meta, "previousClose", out var onceki)
                    || OndalikOku(meta, "chartPreviousClose", out onceki))
                    oncekiKapanis = onceki;

                var islemZamani = DateTimeOffset.FromUnixTimeSeconds(unixZamani)
                    .ToOffset(TimeSpan.FromHours(3)).DateTime;
                sonuc.Add(new FiyatNoktasi(hisseId, sonFiyat, oncekiKapanis, islemZamani));
            }

            return sonuc;
        }

        private static bool OndalikOku(JsonElement nesne, string alan, out decimal deger)
        {
            deger = 0;
            return nesne.TryGetProperty(alan, out var eleman)
                && eleman.ValueKind == JsonValueKind.Number
                && eleman.TryGetDecimal(out deger);
        }

        private void Kaydet(IReadOnlyCollection<FiyatNoktasi> fiyatlar)
        {
            using var baglanti = _db.BaglantiAc();
            using var transaction = baglanti.BeginTransaction();
            using var komut = new SqlCommand("""
                MERGE AnlikFiyat AS hedef
                USING (SELECT @HisseId AS HisseId, @SonFiyat AS SonFiyat,
                              @OncekiKapanis AS OncekiKapanis, @IslemZamani AS IslemZamani) AS kaynak
                    ON hedef.HisseId = kaynak.HisseId
                WHEN MATCHED AND
                     (hedef.SonFiyat <> kaynak.SonFiyat
                      OR ISNULL(hedef.OncekiKapanis, -1) <> ISNULL(kaynak.OncekiKapanis, -1)
                      OR hedef.GuncellemeZamani <> kaynak.IslemZamani) THEN
                    UPDATE SET SonFiyat = kaynak.SonFiyat,
                               OncekiKapanis = kaynak.OncekiKapanis,
                               GuncellemeZamani = kaynak.IslemZamani
                WHEN NOT MATCHED THEN
                    INSERT (HisseId, SonFiyat, OncekiKapanis, GuncellemeZamani)
                    VALUES (kaynak.HisseId, kaynak.SonFiyat, kaynak.OncekiKapanis, kaynak.IslemZamani);
                """, baglanti, transaction);

            komut.Parameters.Add("@HisseId", SqlDbType.Int);
            var sonFiyatParametresi = komut.Parameters.Add("@SonFiyat", SqlDbType.Decimal);
            sonFiyatParametresi.Precision = 18;
            sonFiyatParametresi.Scale = 4;
            var oncekiParametresi = komut.Parameters.Add("@OncekiKapanis", SqlDbType.Decimal);
            oncekiParametresi.Precision = 18;
            oncekiParametresi.Scale = 4;
            komut.Parameters.Add("@IslemZamani", SqlDbType.DateTime);

            try
            {
                foreach (var fiyat in fiyatlar)
                {
                    komut.Parameters["@HisseId"].Value = fiyat.HisseId;
                    komut.Parameters["@SonFiyat"].Value = fiyat.SonFiyat;
                    komut.Parameters["@OncekiKapanis"].Value = fiyat.OncekiKapanis ?? (object)DBNull.Value;
                    komut.Parameters["@IslemZamani"].Value = fiyat.IslemZamani;
                    komut.ExecuteNonQuery();
                }
                transaction.Commit();
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }

        private sealed record FiyatNoktasi(
            int HisseId,
            decimal SonFiyat,
            decimal? OncekiKapanis,
            DateTime IslemZamani);
    }
}
