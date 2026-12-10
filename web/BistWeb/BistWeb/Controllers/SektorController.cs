using BistWeb.Models;
using BistWeb.Veri;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using static BistWeb.Veri.Veritabani;

namespace BistWeb.Controllers
{
    // Sektor tablosu icin ekle / listele / guncelle / sil (CRUD)
    [YoneticiGerekli]                                                     // musteri modunda acilmaz
    public class SektorController : Controller
    {
        private readonly Veritabani _db;                                  // sql calistirma yardimcisi
        public SektorController(Veritabani db) => _db = db;               // program.cs'den geliyor

        // LISTELE: her sektorun kac hissesi oldugunu LEFT JOIN + GROUP BY ile sayiyorum
        public IActionResult Index()
        {
            var liste = _db.Listele(@"
                SELECT s.SektorId, s.SektorAdi, COUNT(h.HisseId) AS HisseSayisi   -- COUNT(h.HisseId): hissesi yoksa 0
                FROM Sektor s
                LEFT JOIN Hisse h ON h.SektorId = s.SektorId                      -- LEFT: hissesiz sektor de listelensin
                GROUP BY s.SektorId, s.SektorAdi                                  -- her sektor tek satir
                ORDER BY s.SektorAdi",
                r => new Sektor                                                   // her satiri nesneye ceviriyorum
                {
                    SektorId = (int)r["SektorId"],
                    SektorAdi = (string)r["SektorAdi"],
                    HisseSayisi = (int)r["HisseSayisi"],
                });
            return View(liste);
        }

        // EKLE: bos formu goster
        public IActionResult Ekle() => View("Form", new Sektor());

        // EKLE: formdan gelen veriyi kaydet
        [HttpPost, ValidateAntiForgeryToken]                              // sadece POST, CSRF korumali
        public IActionResult Ekle(Sektor model)
        {
            if (!ModelState.IsValid) return View("Form", model);          // [Required] vb. bozulduysa formu hatayla geri goster
            try
            {
                _db.Calistir("INSERT INTO Sektor (SektorAdi) VALUES (@SektorAdi)",   // parametreli sorgu: SQL injection olmaz
                    P("@SektorAdi", model.SektorAdi.Trim()));                         // bastaki/sondaki bosluklari at
                TempData["Basari"] = $"'{model.SektorAdi}' sektörü eklendi.";        // bir sonraki sayfada gosterilecek mesaj
                return RedirectToAction(nameof(Index));                               // listeye don
            }
            catch (SqlException ex)                                       // or. UQ_Sektor_SektorAdi (ayni isim)
            {
                ModelState.AddModelError("", HataMesaji(ex));
                return View("Form", model);
            }
        }

        // GUNCELLE: mevcut kaydi forma doldur
        public IActionResult Duzenle(int id)
        {
            var model = _db.Getir("SELECT SektorId, SektorAdi FROM Sektor WHERE SektorId = @Id",
                r => new Sektor { SektorId = (int)r["SektorId"], SektorAdi = (string)r["SektorAdi"] },
                P("@Id", id));
            return model is null ? NotFound() : View("Form", model);      // yoksa 404
        }

        // GUNCELLE: degisikligi kaydet
        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Duzenle(Sektor model)
        {
            if (!ModelState.IsValid) return View("Form", model);
            try
            {
                _db.Calistir("UPDATE Sektor SET SektorAdi = @SektorAdi WHERE SektorId = @Id",   // WHERE olmasa tum satirlar degisirdi
                    P("@SektorAdi", model.SektorAdi.Trim()), P("@Id", model.SektorId));
                TempData["Basari"] = "Sektör güncellendi.";
                return RedirectToAction(nameof(Index));
            }
            catch (SqlException ex)
            {
                ModelState.AddModelError("", HataMesaji(ex));
                return View("Form", model);
            }
        }

        // SIL
        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Sil(int id)
        {
            try
            {
                _db.Calistir("DELETE FROM Sektor WHERE SektorId = @Id", P("@Id", id));
                TempData["Basari"] = "Sektör silindi.";
            }
            catch (SqlException ex) when (ex.Number == 547)               // 547 = FK ihlali: FK_Hisse_Sektor
            {
                TempData["Hata"] = "Bu sektöre bağlı hisseler var, önce onları silin ya da başka sektöre taşıyın.";
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
