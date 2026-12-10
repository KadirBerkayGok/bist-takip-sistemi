using BistWeb.Models;
using BistWeb.Veri;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System.Diagnostics;

namespace BistWeb.Controllers
{
    public class HomeController : Controller
    {
        private readonly IConfiguration _config;
        private readonly Veritabani _db;

        public HomeController(IConfiguration config, Veritabani db)
        {
            _config = config;
            _db = db;
        }

        // ana sayfa: ozet sayilar, son sinyaller, son loglar
        public IActionResult Index()
        {
            var ozet = new AnaSayfaOzet();
            try
            {
                ozet = _db.Getir(@"
                    SELECT (SELECT COUNT(*) FROM Hisse)        AS HisseSayisi,
                           (SELECT COUNT(*) FROM FiyatGecmisi) AS FiyatSayisi,
                           (SELECT COUNT(*) FROM Sinyal)       AS SinyalSayisi,
                           (SELECT COUNT(*) FROM Kullanici)    AS KullaniciSayisi,
                           (SELECT MAX(Tarih) FROM FiyatGecmisi)          AS SonFiyatTarihi,
                           (SELECT MAX(GuncellemeZamani) FROM AnlikFiyat) AS SonCanliGuncelleme",
                    r => new AnaSayfaOzet
                    {
                        HisseSayisi = (int)r["HisseSayisi"],
                        FiyatSayisi = (int)r["FiyatSayisi"],
                        SinyalSayisi = (int)r["SinyalSayisi"],
                        KullaniciSayisi = (int)r["KullaniciSayisi"],
                        SonFiyatTarihi = r.TarihYaDaNull("SonFiyatTarihi"),
                        SonCanliGuncelleme = r.TarihYaDaNull("SonCanliGuncelleme"),
                    })!;

                ozet.SonSinyaller = _db.Listele(@"
                    SELECT TOP 10 s.HisseId, h.Sembol, s.Tarih, s.SinyalTuru, f.Kapanis
                    FROM Sinyal s
                    JOIN Hisse h ON h.HisseId = s.HisseId
                    LEFT JOIN FiyatGecmisi f ON f.HisseId = s.HisseId AND f.Tarih = s.Tarih
                    ORDER BY s.Tarih DESC, h.Sembol",
                    SinyalController.SinyalOku);

                ozet.SonLoglar = _db.Listele(
                    "SELECT TOP 6 Zaman, Mesaj, Hata FROM IslemLog ORDER BY LogId DESC",
                    r => ((DateTime)r["Zaman"], (string)r["Mesaj"], r.MetinYaDaNull("Hata")));
            }
            catch (SqlException ex)
            {
                ViewBag.Hata = "Veritabanına bağlanılamadı: " + ex.Message;
            }
            return View(ozet);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        public IActionResult BaglantiTest()
        {
            try
            {
                using var baglanti = new SqlConnection(_config.GetConnectionString("Bist"));
                baglanti.Open();
                using var komut = new SqlCommand("SELECT COUNT(*) FROM Hisse", baglanti);
                int sayi = Convert.ToInt32(komut.ExecuteScalar());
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