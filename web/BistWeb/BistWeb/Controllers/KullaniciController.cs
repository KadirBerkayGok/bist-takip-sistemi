using BistWeb.Models;
using BistWeb.Veri;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using static BistWeb.Veri.Veritabani;

namespace BistWeb.Controllers
{
    // Kullanici tablosu icin CRUD
    [YoneticiGerekli]
    public class KullaniciController : Controller
    {
        private readonly Veritabani _db;
        public KullaniciController(Veritabani db) => _db = db;

        // okuyucu satirini Kullanici nesnesine ceviren ortak fonksiyon
        private static Kullanici Oku(SqlDataReader r) => new()
        {
            KullaniciId = (int)r["KullaniciId"],
            KullaniciAdi = (string)r["KullaniciAdi"],
            Eposta = (string)r["Eposta"],
            Bakiye = (decimal)r["Bakiye"],
            KayitTarihi = (DateTime)r["KayitTarihi"],
            Rol = (string)r["Rol"],
        };

        public IActionResult Index()
        {
            var liste = _db.Listele(
                "SELECT KullaniciId, KullaniciAdi, Eposta, Bakiye, KayitTarihi, Rol FROM Kullanici ORDER BY Rol DESC, KullaniciAdi",
                Oku);
            return View(liste);
        }

        public IActionResult Ekle() => View("Form", new Kullanici());

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Ekle(Kullanici model)
        {
            if (string.IsNullOrEmpty(model.Sifre))                        // yeni kullanicida sifre zorunlu
                ModelState.AddModelError(nameof(model.Sifre), "Yeni kullanıcı için şifre zorunlu.");
            if (!ModelState.IsValid) return View("Form", model);
            try
            {
                // KayitTarihi'ni yazmiyorum: DEFAULT GETDATE() kendisi dolduruyor.
                // ekleme ve sifre ayni batch'te: SCOPE_IDENTITY() yeni kullanicinin id'si
                _db.Calistir(@"
                    INSERT INTO Kullanici (KullaniciAdi, Eposta, Bakiye, Rol) VALUES (@Ad, @Eposta, @Bakiye, @Rol);
                    DECLARE @Yeni INT = SCOPE_IDENTITY();
                    EXEC sp_SifreBelirle @Yeni, @Sifre;                   -- tuz + SHA2_256 hash (14_giris.sql)",
                    P("@Ad", model.KullaniciAdi.Trim()), P("@Eposta", model.Eposta.Trim()), P("@Bakiye", model.Bakiye),
                    P("@Rol", model.Rol), P("@Sifre", model.Sifre));
                TempData["Basari"] = $"{model.KullaniciAdi} eklendi.";
                return RedirectToAction(nameof(Index));
            }
            catch (SqlException ex)                                       // ayni kullanici adi / e-posta (UNIQUE)
            {
                ModelState.AddModelError("", HataMesaji(ex));
                return View("Form", model);
            }
        }

        public IActionResult Duzenle(int id)
        {
            var model = _db.Getir(
                "SELECT KullaniciId, KullaniciAdi, Eposta, Bakiye, KayitTarihi, Rol FROM Kullanici WHERE KullaniciId = @Id",
                Oku, P("@Id", id));
            return model is null ? NotFound() : View("Form", model);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Duzenle(Kullanici model)
        {
            if (!ModelState.IsValid) return View("Form", model);
            try
            {
                // bakiye degisirse trg_Kullanici_BakiyeGecmisi eski/yeni degeri BakiyeGecmisi'ne yazar
                _db.Calistir(@"UPDATE Kullanici SET KullaniciAdi = @Ad, Eposta = @Eposta, Bakiye = @Bakiye, Rol = @Rol
                               WHERE KullaniciId = @Id;
                               IF @Sifre IS NOT NULL EXEC sp_SifreBelirle @Id, @Sifre;   -- sifre bos birakildiysa degismez",
                    P("@Ad", model.KullaniciAdi.Trim()), P("@Eposta", model.Eposta.Trim()),
                    P("@Bakiye", model.Bakiye), P("@Rol", model.Rol), P("@Id", model.KullaniciId),
                    P("@Sifre", string.IsNullOrEmpty(model.Sifre) ? null : model.Sifre));
                TempData["Basari"] = "Kullanıcı güncellendi.";
                return RedirectToAction(nameof(Index));
            }
            catch (SqlException ex)
            {
                ModelState.AddModelError("", HataMesaji(ex));
                return View("Form", model);
            }
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Sil(int id)
        {
            try
            {
                _db.Calistir("DELETE FROM Kullanici WHERE KullaniciId = @Id", P("@Id", id));
                TempData["Basari"] = "Kullanıcı silindi.";
            }
            catch (SqlException ex) when (ex.Number == 547)               // izleme / portfoy kaydi var (FK)
            {
                TempData["Hata"] = "Bu kullanıcının izleme listesi ya da portföy işlemi var; önce onlar silinmeli.";
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
