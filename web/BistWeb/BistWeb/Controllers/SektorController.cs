using BistWeb.Models;
using BistWeb.Veri;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using static BistWeb.Veri.Veritabani;

namespace BistWeb.Controllers
{
    public class SektorController : Controller
    {
        private readonly Veritabani _db;
        public SektorController(Veritabani db) => _db = db;

        // listele: her sektorun kac hissesi oldugunu LEFT JOIN + GROUP BY ile sayiyorum
        public IActionResult Index()
        {
            var liste = _db.Listele(@"
                SELECT s.SektorId, s.SektorAdi, COUNT(h.HisseId) AS HisseSayisi
                FROM Sektor s
                LEFT JOIN Hisse h ON h.SektorId = s.SektorId
                GROUP BY s.SektorId, s.SektorAdi
                ORDER BY s.SektorAdi",
                r => new Sektor
                {
                    SektorId = (int)r["SektorId"],
                    SektorAdi = (string)r["SektorAdi"],
                    HisseSayisi = (int)r["HisseSayisi"],
                });
            return View(liste);
        }

        public IActionResult Ekle() => View("Form", new Sektor());

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Ekle(Sektor model)
        {
            if (!ModelState.IsValid) return View("Form", model);
            try
            {
                _db.Calistir("INSERT INTO Sektor (SektorAdi) VALUES (@SektorAdi)",
                    P("@SektorAdi", model.SektorAdi.Trim()));
                TempData["Basari"] = $"'{model.SektorAdi}' sektörü eklendi.";
                return RedirectToAction(nameof(Index));
            }
            catch (SqlException ex)
            {
                ModelState.AddModelError("", HataMesaji(ex));
                return View("Form", model);
            }
        }

        public IActionResult Duzenle(int id)
        {
            var model = _db.Getir("SELECT SektorId, SektorAdi FROM Sektor WHERE SektorId = @Id",
                r => new Sektor { SektorId = (int)r["SektorId"], SektorAdi = (string)r["SektorAdi"] },
                P("@Id", id));
            return model is null ? NotFound() : View("Form", model);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Duzenle(Sektor model)
        {
            if (!ModelState.IsValid) return View("Form", model);
            try
            {
                _db.Calistir("UPDATE Sektor SET SektorAdi = @SektorAdi WHERE SektorId = @Id",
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

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Sil(int id)
        {
            try
            {
                _db.Calistir("DELETE FROM Sektor WHERE SektorId = @Id", P("@Id", id));
                TempData["Basari"] = "Sektör silindi.";
            }
            catch (SqlException ex) when (ex.Number == 547)
            {
                // FK_Hisse_Sektor: sektore bagli hisse varken silinemez
                TempData["Hata"] = "Bu sektöre bağlı hisseler var, önce onları silin ya da başka sektöre taşıyın.";
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
