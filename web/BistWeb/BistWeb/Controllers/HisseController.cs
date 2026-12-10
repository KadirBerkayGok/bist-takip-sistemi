using BistWeb.Models;
using BistWeb.Veri;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using static BistWeb.Veri.Veritabani;

namespace BistWeb.Controllers
{
    // Hisse tablosu icin CRUD
    [YoneticiGerekli]
    public class HisseController : Controller
    {
        private readonly Veritabani _db;
        public HisseController(Veritabani db) => _db = db;

        // LISTELE: sektore gore filtre + arama (sembol veya sirket adi)
        public IActionResult Index(int? sektorId, string? ara)
        {
            var liste = _db.Listele(@"
                SELECT h.HisseId, h.Sembol, h.SirketAdi, h.SektorId, s.SektorAdi,
                       (SELECT COUNT(*) FROM FiyatGecmisi f WHERE f.HisseId = h.HisseId) AS FiyatSayisi   -- alt sorgu: kac gunluk fiyat var
                FROM Hisse h
                JOIN Sektor s ON s.SektorId = h.SektorId                                           -- sektor adini al
                WHERE (@SektorId IS NULL OR h.SektorId = @SektorId)                                -- filtre secilmediyse hepsi
                  AND (@Ara IS NULL OR h.Sembol LIKE '%' + @Ara + '%' OR h.SirketAdi LIKE '%' + @Ara + '%')   -- arama kutusu
                ORDER BY h.Sembol",
                r => new Hisse
                {
                    HisseId = (int)r["HisseId"],
                    Sembol = (string)r["Sembol"],
                    SirketAdi = (string)r["SirketAdi"],
                    SektorId = (int)r["SektorId"],
                    SektorAdi = (string)r["SektorAdi"],
                    FiyatSayisi = (int)r["FiyatSayisi"],
                },
                P("@SektorId", sektorId),                                                          // null ise DBNull gider
                P("@Ara", string.IsNullOrWhiteSpace(ara) ? null : ara.Trim()));

            ViewBag.Sektorler = Secimler.Sektorler(_db);                  // filtre acilir listesi
            ViewBag.SektorId = sektorId;                                  // secili filtreyi hatirla
            ViewBag.Ara = ara;
            return View(liste);
        }

        public IActionResult Ekle()
        {
            ViewBag.Sektorler = Secimler.Sektorler(_db);
            return View("Form", new Hisse());
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Ekle(Hisse model)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    _db.Calistir("INSERT INTO Hisse (Sembol, SirketAdi, SektorId) VALUES (@Sembol, @SirketAdi, @SektorId)",
                        P("@Sembol", model.Sembol.Trim().ToUpperInvariant()),     // semboller hep buyuk harf
                        P("@SirketAdi", model.SirketAdi.Trim()),
                        P("@SektorId", model.SektorId));
                    TempData["Basari"] = $"{model.Sembol.ToUpperInvariant()} eklendi.";
                    return RedirectToAction(nameof(Index));
                }
                catch (SqlException ex) { ModelState.AddModelError("", HataMesaji(ex)); }   // or. UQ_Hisse_Sembol
            }
            ViewBag.Sektorler = Secimler.Sektorler(_db);
            return View("Form", model);
        }

        public IActionResult Duzenle(int id)
        {
            var model = _db.Getir("SELECT HisseId, Sembol, SirketAdi, SektorId FROM Hisse WHERE HisseId = @Id",
                r => new Hisse
                {
                    HisseId = (int)r["HisseId"],
                    Sembol = (string)r["Sembol"],
                    SirketAdi = (string)r["SirketAdi"],
                    SektorId = (int)r["SektorId"],
                },
                P("@Id", id));
            if (model is null) return NotFound();
            ViewBag.Sektorler = Secimler.Sektorler(_db);
            return View("Form", model);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Duzenle(Hisse model)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    _db.Calistir(@"UPDATE Hisse SET Sembol = @Sembol, SirketAdi = @SirketAdi, SektorId = @SektorId
                                   WHERE HisseId = @Id",
                        P("@Sembol", model.Sembol.Trim().ToUpperInvariant()),
                        P("@SirketAdi", model.SirketAdi.Trim()),
                        P("@SektorId", model.SektorId),
                        P("@Id", model.HisseId));
                    TempData["Basari"] = "Hisse güncellendi.";
                    return RedirectToAction(nameof(Index));
                }
                catch (SqlException ex) { ModelState.AddModelError("", HataMesaji(ex)); }
            }
            ViewBag.Sektorler = Secimler.Sektorler(_db);
            return View("Form", model);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Sil(int id)
        {
            try
            {
                _db.Calistir("DELETE FROM Hisse WHERE HisseId = @Id", P("@Id", id));
                TempData["Basari"] = "Hisse silindi.";
            }
            catch (SqlException ex) when (ex.Number == 547)               // fiyat / sinyal / portfoy kaydi baglanmis
            {
                TempData["Hata"] = "Bu hisseye bağlı fiyat, sinyal, izleme ya da portföy kaydı var; önce onlar silinmeli.";
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
