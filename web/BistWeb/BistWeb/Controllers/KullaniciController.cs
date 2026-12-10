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
        };

        public IActionResult Index()
        {
            var liste = _db.Listele(
                "SELECT KullaniciId, KullaniciAdi, Eposta, Bakiye, KayitTarihi FROM Kullanici ORDER BY KullaniciAdi",
                Oku);
            return View(liste);
        }

        public IActionResult Ekle() => View("Form", new Kullanici());

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Ekle(Kullanici model)
        {
            if (!ModelState.IsValid) return View("Form", model);
            try
            {
                // KayitTarihi'ni yazmiyorum: DEFAULT GETDATE() kendisi dolduruyor
                _db.Calistir("INSERT INTO Kullanici (KullaniciAdi, Eposta, Bakiye) VALUES (@Ad, @Eposta, @Bakiye)",
                    P("@Ad", model.KullaniciAdi.Trim()), P("@Eposta", model.Eposta.Trim()), P("@Bakiye", model.Bakiye));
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
                "SELECT KullaniciId, KullaniciAdi, Eposta, Bakiye, KayitTarihi FROM Kullanici WHERE KullaniciId = @Id",
                Oku, P("@Id", id));
            return model is null ? NotFound() : View("Form", model);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Duzenle(Kullanici model)
        {
            if (!ModelState.IsValid) return View("Form", model);
            try
            {
                _db.Calistir(@"UPDATE Kullanici SET KullaniciAdi = @Ad, Eposta = @Eposta, Bakiye = @Bakiye
                               WHERE KullaniciId = @Id",
                    P("@Ad", model.KullaniciAdi.Trim()), P("@Eposta", model.Eposta.Trim()),
                    P("@Bakiye", model.Bakiye), P("@Id", model.KullaniciId));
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
