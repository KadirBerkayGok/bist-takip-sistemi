using BistWeb.Models;
using static BistWeb.Veri.Veritabani;

namespace BistWeb.Veri
{
    // birden fazla sayfanin kullandigi piyasa sorgulari
    // (canli fiyatlar, kayan serit, ana sayfa, musteri paneli)
    public class PiyasaSorgulari
    {
        private readonly Veritabani _db;
        public PiyasaSorgulari(Veritabani db) => _db = db;

        // AnlikFiyat tablosu + hisse bilgileri + son sinyal.
        // degisim yuzdesini tabloda tutmuyorum, burada hesapliyorum (turetilmis veri saklanmiyor)
        public List<AnlikFiyatSatiri> CanliFiyatlar(bool sparklineIle = false)
        {
            var liste = _db.Listele(@"
                SELECT a.HisseId, h.Sembol, h.SirketAdi, s.SektorAdi, a.SonFiyat, a.OncekiKapanis,
                       CAST((a.SonFiyat - a.OncekiKapanis) * 100.0
                            / NULLIF(a.OncekiKapanis, 0) AS DECIMAL(8,2)) AS DegisimYuzde,   -- NULLIF: 0'a bolme hatasi olmasin
                       a.GuncellemeZamani,
                       d.SonSinyal
                FROM AnlikFiyat a
                JOIN Hisse h  ON h.HisseId = a.HisseId                       -- sembol ve sirket adi
                JOIN Sektor s ON s.SektorId = h.SektorId                     -- sektor adi
                LEFT JOIN vw_HisseDurum d ON d.HisseId = a.HisseId           -- son AL/SAT sinyali (view'dan)
                ORDER BY h.Sembol",
                r => new AnlikFiyatSatiri
                {
                    HisseId = (int)r["HisseId"],
                    Sembol = (string)r["Sembol"],
                    SirketAdi = (string)r["SirketAdi"],
                    SektorAdi = (string)r["SektorAdi"],
                    SonFiyat = (decimal)r["SonFiyat"],
                    OncekiKapanis = r.DecimalYaDaNull("OncekiKapanis"),
                    DegisimYuzde = r.DecimalYaDaNull("DegisimYuzde"),
                    GuncellemeZamani = (DateTime)r["GuncellemeZamani"],
                    SonSinyal = r.MetinYaDaNull("SonSinyal"),
                });

            if (sparklineIle)
            {
                // her hissenin son 30 kapanisi: ROW_NUMBER ile hisse basina en yeni 30 satir
                var kapanislar = _db.Listele(@"
                    SELECT HisseId, Kapanis
                    FROM (SELECT HisseId, Tarih, Kapanis,
                                 ROW_NUMBER() OVER (PARTITION BY HisseId ORDER BY Tarih DESC) AS rn   -- 1 = en yeni gun
                          FROM FiyatGecmisi) x
                    WHERE rn <= 30                                            -- son 30 gun
                    ORDER BY HisseId, Tarih",                                 // grafik eskiden yeniye cizilsin
                    r => (HisseId: (int)r["HisseId"], Kapanis: (decimal)r["Kapanis"]));

                var grup = kapanislar.GroupBy(k => k.HisseId)                 // c# tarafinda hisseye gore ayiriyorum
                                     .ToDictionary(g => g.Key, g => g.Select(k => k.Kapanis).ToList());
                foreach (var s in liste)
                    if (grup.TryGetValue(s.HisseId, out var seri)) s.SonKapanislar = seri;
            }
            return liste;
        }

        // musterinin izleme listesindeki hisse id'leri
        public HashSet<int> Izlenenler(int kullaniciId) =>
            _db.Listele("SELECT HisseId FROM IzlemeListesi WHERE KullaniciId = @K",
                r => (int)r["HisseId"], P("@K", kullaniciId)).ToHashSet();
    }
}
