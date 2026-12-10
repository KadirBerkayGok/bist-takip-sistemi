using BistWeb.Models;
using BistWeb.Veri;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System.Diagnostics;

namespace BistWeb.Controllers
{
    // yonetici ana sayfasi (dashboard) + baglanti testi
    public class HomeController : Controller
    {
        private readonly IConfiguration _config;                 // appsettings.json okumak icin
        private readonly Veritabani _db;                          // sql calistirma yardimcisi
        private readonly PiyasaSorgulari _piyasa;                 // canli fiyat sorgulari

        public HomeController(IConfiguration config, Veritabani db, PiyasaSorgulari piyasa)
        {
            _config = config;
            _db = db;
            _piyasa = piyasa;
        }

        public IActionResult Index()
        {
            if (Oturum.MusteriModu(HttpContext))                  // musteri modundaysa yonetici panelini gostermiyorum
                return RedirectToAction("Index", "Musteri");

            var ozet = new AnaSayfaOzet();
            try
            {
                // ust kartlardaki sayilar: her biri ayri bir alt sorgu, tek SELECT'te topladim
                ozet = _db.Getir(@"
                    SELECT (SELECT COUNT(*) FROM Hisse)                         AS HisseSayisi,
                           (SELECT COUNT(*) FROM FiyatGecmisi)                  AS FiyatSayisi,
                           (SELECT COUNT(*) FROM Sinyal)                        AS SinyalSayisi,
                           (SELECT COUNT(*) FROM Kullanici)                     AS KullaniciSayisi,
                           (SELECT COUNT(*) FROM IslemLog WHERE Hata IS NOT NULL) AS HataSayisi,   -- sadece hata iceren loglar
                           (SELECT MAX(Tarih) FROM FiyatGecmisi)                AS SonFiyatTarihi,
                           (SELECT MAX(GuncellemeZamani) FROM AnlikFiyat)       AS SonCanliGuncelleme",
                    r => new AnaSayfaOzet
                    {
                        HisseSayisi = (int)r["HisseSayisi"],
                        FiyatSayisi = (int)r["FiyatSayisi"],
                        SinyalSayisi = (int)r["SinyalSayisi"],
                        KullaniciSayisi = (int)r["KullaniciSayisi"],
                        HataSayisi = (int)r["HataSayisi"],
                        SonFiyatTarihi = r.TarihYaDaNull("SonFiyatTarihi"),
                        SonCanliGuncelleme = r.TarihYaDaNull("SonCanliGuncelleme"),
                    })!;

                // piyasa ozeti: canli fiyatlardan yukselen / dusen ve en cok degisenler
                var fiyatlar = _piyasa.CanliFiyatlar(sparklineIle: true);
                ozet.Yukselen = fiyatlar.Count(f => f.DegisimYuzde > 0);
                ozet.Dusen = fiyatlar.Count(f => f.DegisimYuzde < 0);
                ozet.OrtalamaDegisim = fiyatlar.Count == 0 ? null : fiyatlar.Average(f => f.DegisimYuzde ?? 0);
                ozet.EnCokYukselen = fiyatlar.Where(f => f.DegisimYuzde > 0).OrderByDescending(f => f.DegisimYuzde).Take(5).ToList();
                ozet.EnCokDusen = fiyatlar.Where(f => f.DegisimYuzde < 0).OrderBy(f => f.DegisimYuzde).Take(5).ToList();

                // son 8 sinyal (kapanis fiyatiyla birlikte)
                ozet.SonSinyaller = _db.Listele(@"
                    SELECT TOP 8 s.HisseId, h.Sembol, s.Tarih, s.SinyalTuru, f.Kapanis
                    FROM Sinyal s
                    JOIN Hisse h ON h.HisseId = s.HisseId
                    LEFT JOIN FiyatGecmisi f ON f.HisseId = s.HisseId AND f.Tarih = s.Tarih   -- sinyal gunundeki kapanis
                    ORDER BY s.Tarih DESC, h.Sembol",
                    SinyalController.SinyalOku);

                // loglari ikiye ayiriyorum: normal islemler ve hatalar ayri kutularda gorunsun
                ozet.SonIslemler = _db.Listele(
                    "SELECT TOP 6 LogId, Zaman, Mesaj, Hata FROM IslemLog WHERE Hata IS NULL ORDER BY LogId DESC",
                    LogController.LogOku);
                ozet.SonHatalar = _db.Listele(
                    "SELECT TOP 4 LogId, Zaman, Mesaj, Hata FROM IslemLog WHERE Hata IS NOT NULL ORDER BY LogId DESC",
                    LogController.LogOku);
            }
            catch (SqlException ex)                               // sql server kapaliysa sayfa yine acilsin
            {
                ViewBag.Hata = "Veritabanına bağlanılamadı: " + ex.Message;
            }
            return View(ozet);
        }

        public IActionResult Privacy() => View();

        // adim 23: veritabani baglanti testi
        public IActionResult BaglantiTest()
        {
            try
            {
                using var baglanti = new SqlConnection(_config.GetConnectionString("Bist"));   // appsettings'teki baglanti
                baglanti.Open();                                                               // baglanmayi dene
                using var komut = new SqlCommand("SELECT COUNT(*) FROM Hisse", baglanti);      // basit bir sorgu
                int sayi = Convert.ToInt32(komut.ExecuteScalar());                             // tek deger oku
                return Content("Bağlantı başarılı. Hisse tablosunda " + sayi + " kayıt var.");
            }
            catch (Exception ex)
            {
                return Content("Bağlantı hatası: " + ex.Message);
            }
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
