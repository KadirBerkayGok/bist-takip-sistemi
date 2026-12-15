using BistWeb.Models;
using BistWeb.Veri;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using static BistWeb.Veri.Veritabani;

namespace BistWeb.Controllers
{
    // 04_sinyal.sql'deki view'lari gosteren sayfalar + sp_GunlukYukleme'yi calistiran buton.
    // listeyi ve detayi musteri de gorur; "Veriyi Guncelle" sadece yoneticide.
    public class SinyalController : Controller
    {
        private readonly Veritabani _db;
        private readonly PortfoyServisi _portfoy;
        private readonly PiyasaSorgulari _piyasa;

        public SinyalController(Veritabani db, PortfoyServisi portfoy, PiyasaSorgulari piyasa)
        {
            _db = db;
            _portfoy = portfoy;
            _piyasa = piyasa;
        }

        // Grafik menusu ve /Sinyal adresi dogrudan gercek mum grafigini acar.
        public IActionResult Index()
        {
            var ilk = _db.Deger(@"
                SELECT TOP 1 h.HisseId
                FROM Hisse h
                WHERE EXISTS (SELECT 1 FROM FiyatGecmisi f WHERE f.HisseId = h.HisseId)
                ORDER BY h.Sembol");
            return ilk is null
                ? RedirectToAction("Index", "Home")
                : RedirectToAction(nameof(Detay), new { id = Convert.ToInt32(ilk), gun = 126 });
        }

        // vw_HisseDurum'daki tum hisseler; trend'e gore filtrelenebilir
        public IActionResult Liste(string? trend)
        {
            var durumlar = _db.Listele(@"
                SELECT HisseId, Sembol, SirketAdi, SektorAdi, SonTarih, SonKapanis, SMA20, SMA50,
                       Trend, SonSinyal, SonSinyalTarihi
                FROM vw_HisseDurum                                           -- 04_sinyal.sql'deki view
                WHERE (@Trend IS NULL OR Trend = @Trend)                     -- YUKARI / ASAGI filtresi
                ORDER BY SonSinyalTarihi DESC, Sembol",                      // en yeni sinyal ustte
                DurumOku,
                P("@Trend", string.IsNullOrEmpty(trend) ? null : trend));

            ViewBag.Trend = trend;
            ViewBag.MusteriModu = Oturum.MusteriModu(HttpContext);
            if (!ViewBag.MusteriModu)                                         // bu bilgiler sadece yoneticiye
            {
                ViewBag.SonYukleme = _db.Getir(
                    "SELECT TOP 1 Zaman, Mesaj FROM IslemLog WHERE Mesaj LIKE N'sp_GunlukYukleme%' ORDER BY LogId DESC",
                    r => $"{Bicim.TarihSaat((DateTime)r["Zaman"])} · {(string)r["Mesaj"]}");
                ViewBag.StagingSatir = Convert.ToInt32(_db.Deger("SELECT COUNT(*) FROM StagingFiyat"));   // bekleyen ham veri
            }
            return View("Index", durumlar);
        }

        // tek hissenin grafigi ve sinyal gecmisi
        public IActionResult Detay(int id, int gun = 126)                     // gun = islem gunu (126 ~ 6 ay)
        {
            gun = Math.Clamp(gun, 30, 750);                                   // asiri degerleri sinirla
            var durum = _db.Getir(@"
                SELECT HisseId, Sembol, SirketAdi, SektorAdi, SonTarih, SonKapanis, SMA20, SMA50,
                       Trend, SonSinyal, SonSinyalTarihi
                FROM vw_HisseDurum WHERE HisseId = @Id",
                DurumOku, P("@Id", id));
            if (durum is null) return NotFound();

            // Son N gunun gercek OHLC + hacim verisini fiyat tablosundan aliyorum.
            // Ortalamalar, Bollinger bantlari ve sinyaller ayni tarihe LEFT JOIN ediliyor;
            // boylece gosterge eksigi olan ilk gunlerde de mum/hacim verisi kaybolmuyor.
            var noktalar = _db.Listele(@"
                WITH SonFiyat AS (
                    SELECT TOP (@Gun) HisseId, Tarih, Acilis, Yuksek, Dusuk, Kapanis, Hacim
                    FROM FiyatGecmisi
                    WHERE HisseId = @Id
                    ORDER BY Tarih DESC
                )
                SELECT f.Tarih, f.Acilis, f.Yuksek, f.Dusuk, f.Kapanis, f.Hacim,
                       g.SMA20, g.SMA50, s.SinyalTuru, b.BollingerUst, b.BollingerAlt
                FROM SonFiyat f
                LEFT JOIN vw_TeknikGosterge g ON g.HisseId = f.HisseId AND g.Tarih = f.Tarih
                LEFT JOIN Sinyal s ON s.HisseId = f.HisseId AND s.Tarih = f.Tarih
                LEFT JOIN (SELECT Tarih, BollingerUst, BollingerAlt
                           FROM vw_GelismisGosterge WHERE HisseId = @Id) b ON b.Tarih = f.Tarih
                ORDER BY f.Tarih",                                            // grafik icin eskiden yeniye
                r => new GrafikNoktasi
                {
                    Tarih = (DateTime)r["Tarih"],
                    Acilis = r.DecimalYaDaNull("Acilis"),
                    Yuksek = r.DecimalYaDaNull("Yuksek"),
                    Dusuk = r.DecimalYaDaNull("Dusuk"),
                    Kapanis = (decimal)r["Kapanis"],
                    Hacim = r["Hacim"] is DBNull ? null : Convert.ToInt64(r["Hacim"]),
                    SMA20 = r.DecimalYaDaNull("SMA20"),
                    SMA50 = r.DecimalYaDaNull("SMA50"),
                    Sinyal = r.MetinYaDaNull("SinyalTuru"),
                    BollingerUst = r.DecimalYaDaNull("BollingerUst"),
                    BollingerAlt = r.DecimalYaDaNull("BollingerAlt"),
                },
                P("@Id", id), P("@Gun", gun));

            var sinyaller = _db.Listele(@"
                SELECT s.HisseId, h.Sembol, s.Tarih, s.SinyalTuru, f.Kapanis
                FROM Sinyal s
                JOIN Hisse h ON h.HisseId = s.HisseId
                LEFT JOIN FiyatGecmisi f ON f.HisseId = s.HisseId AND f.Tarih = s.Tarih
                WHERE s.HisseId = @Id
                ORDER BY s.Tarih DESC",
                SinyalOku, P("@Id", id));

            var canliPiyasa = _piyasa.CanliFiyatlar();
            var piyasaListesi = _db.Listele(@"
                SELECT HisseId, Sembol, SirketAdi, SektorAdi, SonTarih, SonKapanis, SMA20, SMA50,
                       Trend, SonSinyal, SonSinyalTarihi
                FROM vw_HisseDurum
                ORDER BY Sembol",
                DurumOku);

            var detay = new HisseDetay
            {
                Durum = durum,
                Noktalar = noktalar,
                Sinyaller = sinyaller,
                PiyasaListesi = piyasaListesi,
                CanliPiyasa = canliPiyasa,
                Canli = canliPiyasa.FirstOrDefault(c => c.HisseId == id),   // canli fiyat kutusu icin
                Gosterge = GostergeOku(id),
            };

            // musteri ise: bu hisseyi izliyor mu, elinde kac lot var
            if (Oturum.MusteriModu(HttpContext) && Oturum.MusteriId(HttpContext) is int musteriId)
            {
                detay.Izleniyor = _piyasa.Izlenenler(musteriId).Contains(id);
                detay.EldekiAdet = _portfoy.EldekiAdet(musteriId, id);
            }

            ViewBag.Gun = gun;
            ViewBag.MusteriModu = Oturum.MusteriModu(HttpContext);
            return View(detay);
        }

        // "Veriyi Guncelle" butonu: stored procedure'u calistiriyorum (adim 26)
        [HttpPost, ValidateAntiForgeryToken, YoneticiGerekli]
        public IActionResult Guncelle()
        {
            try
            {
                using var baglanti = _db.BaglantiAc();
                using var komut = new SqlCommand("sp_GunlukYukleme", baglanti)
                {
                    CommandType = System.Data.CommandType.StoredProcedure,    // EXEC sp_GunlukYukleme
                    CommandTimeout = 120,                                     // buyuk yuklemede 30 sn yetmeyebilir
                };
                using var r = komut.ExecuteReader();                          // prosedur ozet tablo donduruyor
                if (r.Read())
                    TempData["Basari"] = $"Veri güncellendi: {r["EklenenFiyat"]} yeni fiyat, " +
                                         $"{r["GuncellenenFiyat"]} güncellenen fiyat, toplam {r["ToplamSinyal"]} sinyal.";
            }
            catch (SqlException ex)
            {
                // prosedur hata olunca her seyi ROLLBACK ediyor ve IslemLog'a yaziyor
                TempData["Hata"] = "Güncelleme başarısız, işlem geri alındı: " + ex.Message;
            }
            return RedirectToAction(nameof(Index));
        }

        // gelismis gostergeler: tek sorguda view'lar, fonksiyon ve alt sorgular (13_gostergeler.sql, 09_fonksiyon.sql)
        private GelismisGosterge? GostergeOku(int id)
        {
            try
            {
                return _db.Getir(@"
                    SELECT g.RSI14, g.BollingerUst, g.BollingerOrta, g.BollingerAlt, g.Yuksek52H, g.Dusuk52H,
                           (SELECT GetiriYuzde FROM dbo.fn_HisseGetiri(@Id, 21))  AS Getiri1Ay,    -- table-valued fonksiyon
                           (SELECT GetiriYuzde FROM dbo.fn_HisseGetiri(@Id, 63))  AS Getiri3Ay,
                           (SELECT GetiriYuzde FROM dbo.fn_HisseGetiri(@Id, 252)) AS Getiri1Yil,
                           ss.SektorIciSira, ss.SektordekiHisse,
                           b.SinyalSayisi, b.BasariliSinyal, b.OrtGetiri
                    FROM (SELECT TOP 1 * FROM vw_GelismisGosterge
                          WHERE HisseId = @Id ORDER BY Tarih DESC) g                         -- son gun
                    OUTER APPLY (SELECT SektorIciSira, SektordekiHisse
                                 FROM vw_SektorSiralama WHERE HisseId = @Id) ss               -- RANK() sonucu
                    OUTER APPLY (SELECT COUNT(*) AS SinyalSayisi, ISNULL(SUM(Basarili), 0) AS BasariliSinyal,
                                        CAST(AVG(Getiri20Gun) AS DECIMAL(8,2)) AS OrtGetiri
                                 FROM vw_SinyalBasari
                                 WHERE HisseId = @Id AND Basarili IS NOT NULL) b",            // LEAD() ile 20 gun sonrasi
                    r => new GelismisGosterge
                    {
                        RSI14 = r.DecimalYaDaNull("RSI14"),
                        BollingerUst = r.DecimalYaDaNull("BollingerUst"),
                        BollingerOrta = r.DecimalYaDaNull("BollingerOrta"),
                        BollingerAlt = r.DecimalYaDaNull("BollingerAlt"),
                        Yuksek52H = r.DecimalYaDaNull("Yuksek52H"),
                        Dusuk52H = r.DecimalYaDaNull("Dusuk52H"),
                        Getiri1Ay = r.DecimalYaDaNull("Getiri1Ay"),
                        Getiri3Ay = r.DecimalYaDaNull("Getiri3Ay"),
                        Getiri1Yil = r.DecimalYaDaNull("Getiri1Yil"),
                        SektorIciSira = r["SektorIciSira"] is DBNull ? null : Convert.ToInt32(r["SektorIciSira"]),
                        SektordekiHisse = r["SektordekiHisse"] is DBNull ? null : Convert.ToInt32(r["SektordekiHisse"]),
                        SinyalSayisi = Convert.ToInt32(r["SinyalSayisi"]),
                        BasariliSinyal = Convert.ToInt32(r["BasariliSinyal"]),
                        OrtSinyalGetiri = r.DecimalYaDaNull("OrtGetiri"),
                    },
                    P("@Id", id));
            }
            catch (SqlException) { return null; }                             // 09/13 sql dosyalari calistirilmamissa sayfa yine acilsin
        }

        // vw_HisseDurum satirini nesneye ceviriyor
        private static HisseDurum DurumOku(SqlDataReader r) => new()
        {
            HisseId = (int)r["HisseId"],
            Sembol = (string)r["Sembol"],
            SirketAdi = (string)r["SirketAdi"],
            SektorAdi = (string)r["SektorAdi"],
            SonTarih = r.TarihYaDaNull("SonTarih"),
            SonKapanis = r.DecimalYaDaNull("SonKapanis"),
            SMA20 = r.DecimalYaDaNull("SMA20"),
            SMA50 = r.DecimalYaDaNull("SMA50"),
            Trend = (string)r["Trend"],
            SonSinyal = r.MetinYaDaNull("SonSinyal"),
            SonSinyalTarihi = r.TarihYaDaNull("SonSinyalTarihi"),
        };

        // diger sayfalar da (ana sayfa, musteri paneli) kullaniyor
        internal static SinyalSatiri SinyalOku(SqlDataReader r) => new()
        {
            HisseId = (int)r["HisseId"],
            Sembol = (string)r["Sembol"],
            Tarih = (DateTime)r["Tarih"],
            SinyalTuru = (string)r["SinyalTuru"],
            Kapanis = r.DecimalYaDaNull("Kapanis"),
        };
    }
}
