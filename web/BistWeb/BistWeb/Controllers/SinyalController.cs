using BistWeb.Models;
using BistWeb.Veri;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using static BistWeb.Veri.Veritabani;

namespace BistWeb.Controllers
{
    // 04_sinyal.sql'deki view'lari gosteren sayfa + sp_GunlukYukleme'yi calistiran buton
    public class SinyalController : Controller
    {
        private readonly Veritabani _db;
        public SinyalController(Veritabani db) => _db = db;

        public IActionResult Index(string? trend)
        {
            var durumlar = _db.Listele(@"
                SELECT HisseId, Sembol, SirketAdi, SektorAdi, SonTarih, SonKapanis, SMA20, SMA50,
                       Trend, SonSinyal, SonSinyalTarihi
                FROM vw_HisseDurum
                WHERE (@Trend IS NULL OR Trend = @Trend)
                ORDER BY SonSinyalTarihi DESC, Sembol",
                r => new HisseDurum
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
                },
                P("@Trend", string.IsNullOrEmpty(trend) ? null : trend));

            ViewBag.Trend = trend;
            ViewBag.SonYukleme = _db.Getir(
                "SELECT TOP 1 Zaman, Mesaj FROM IslemLog WHERE Mesaj LIKE N'sp_GunlukYukleme%' ORDER BY LogId DESC",
                r => $"{Bicim.TarihSaat((DateTime)r["Zaman"])} - {(string)r["Mesaj"]}");
            ViewBag.StagingSatir = Convert.ToInt32(_db.Deger("SELECT COUNT(*) FROM StagingFiyat"));
            return View(durumlar);
        }

        // tek hissenin grafigi ve sinyal gecmisi
        // gun = islem gunu sayisi (126 ~ 6 ay)
        public IActionResult Detay(int id, int gun = 126)
        {
            gun = Math.Clamp(gun, 30, 750);
            var durum = _db.Getir(@"
                SELECT HisseId, Sembol, SirketAdi, SektorAdi, SonTarih, SonKapanis, SMA20, SMA50,
                       Trend, SonSinyal, SonSinyalTarihi
                FROM vw_HisseDurum WHERE HisseId = @Id",
                r => new HisseDurum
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
                },
                P("@Id", id));
            if (durum is null) return NotFound();

            // son N gunun kapanis + ortalamalari, sinyal olan gunleri isaretliyorum
            var noktalar = _db.Listele(@"
                SELECT g.Tarih, g.Kapanis, g.SMA20, g.SMA50, s.SinyalTuru
                FROM (SELECT TOP (@Gun) * FROM vw_TeknikGosterge WHERE HisseId = @Id ORDER BY Tarih DESC) g
                LEFT JOIN Sinyal s ON s.HisseId = g.HisseId AND s.Tarih = g.Tarih
                ORDER BY g.Tarih",
                r => new GrafikNoktasi
                {
                    Tarih = (DateTime)r["Tarih"],
                    Kapanis = (decimal)r["Kapanis"],
                    SMA20 = r.DecimalYaDaNull("SMA20"),
                    SMA50 = r.DecimalYaDaNull("SMA50"),
                    Sinyal = r.MetinYaDaNull("SinyalTuru"),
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

            ViewBag.Gun = gun;
            return View(new HisseDetay { Durum = durum, Noktalar = noktalar, Sinyaller = sinyaller });
        }

        // "Veriyi Guncelle" butonu: stored procedure'u calistiriyorum
        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Guncelle()
        {
            try
            {
                using var baglanti = _db.BaglantiAc();
                using var komut = new SqlCommand("sp_GunlukYukleme", baglanti)
                {
                    CommandType = System.Data.CommandType.StoredProcedure,
                    CommandTimeout = 120,
                };
                using var r = komut.ExecuteReader();
                if (r.Read())
                    TempData["Basari"] = $"Veri güncellendi: {r["EklenenFiyat"]} yeni fiyat, " +
                                         $"{r["GuncellenenFiyat"]} güncellenen fiyat, toplam {r["ToplamSinyal"]} sinyal.";
            }
            catch (SqlException ex)
            {
                // prosedur hata olunca her seyi geri aliyor ve IslemLog'a yaziyor
                TempData["Hata"] = "Güncelleme başarısız, işlem geri alındı: " + ex.Message;
            }
            return RedirectToAction(nameof(Index));
        }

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
