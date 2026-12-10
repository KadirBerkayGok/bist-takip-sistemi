using BistWeb.Models;
using BistWeb.Veri;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using static BistWeb.Veri.Veritabani;

namespace BistWeb.Controllers
{
    // IzlemeListesi'nin anahtari birlesik: (KullaniciId, HisseId)
    public class IzlemeListesiController : Controller
    {
        private readonly Veritabani _db;
        public IzlemeListesiController(Veritabani db) => _db = db;

        // listede son fiyati (once canli, yoksa son kapanis) ve son sinyali de gosteriyorum
        public IActionResult Index(int? kullaniciId)
        {
            var liste = _db.Listele(@"
                SELECT i.KullaniciId, i.HisseId, i.EklenmeTarihi, k.KullaniciAdi, h.Sembol, h.SirketAdi,
                       COALESCE(a.SonFiyat, d.SonKapanis) AS SonFiyat,
                       d.SonSinyal
                FROM IzlemeListesi i
                JOIN Kullanici k ON k.KullaniciId = i.KullaniciId
                JOIN Hisse h     ON h.HisseId = i.HisseId
                LEFT JOIN AnlikFiyat a   ON a.HisseId = i.HisseId
                LEFT JOIN vw_HisseDurum d ON d.HisseId = i.HisseId
                WHERE (@KullaniciId IS NULL OR i.KullaniciId = @KullaniciId)
                ORDER BY k.KullaniciAdi, h.Sembol",
                r => new IzlemeKaydi
                {
                    KullaniciId = (int)r["KullaniciId"],
                    HisseId = (int)r["HisseId"],
                    EklenmeTarihi = (DateTime)r["EklenmeTarihi"],
                    KullaniciAdi = (string)r["KullaniciAdi"],
                    Sembol = (string)r["Sembol"],
                    SirketAdi = (string)r["SirketAdi"],
                    SonFiyat = r.DecimalYaDaNull("SonFiyat"),
                    SonSinyal = r.MetinYaDaNull("SonSinyal"),
                },
                P("@KullaniciId", kullaniciId));

            ViewBag.Kullanicilar = Secimler.Kullanicilar(_db);
            ViewBag.KullaniciId = kullaniciId;
            return View(liste);
        }

        public IActionResult Ekle(int? kullaniciId)
        {
            ListeleriDoldur();
            return View("Form", new IzlemeKaydi { KullaniciId = kullaniciId ?? 0 });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Ekle(IzlemeKaydi model)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    _db.Calistir("INSERT INTO IzlemeListesi (KullaniciId, HisseId) VALUES (@K, @H)",
                        P("@K", model.KullaniciId), P("@H", model.HisseId));
                    TempData["Basari"] = "Hisse izleme listesine eklendi.";
                    return RedirectToAction(nameof(Index), new { kullaniciId = model.KullaniciId });
                }
                catch (SqlException ex) when (ex.Number is 2627 or 2601)
                {
                    ModelState.AddModelError("", "Bu hisse zaten bu kullanıcının izleme listesinde.");
                }
                catch (SqlException ex) { ModelState.AddModelError("", HataMesaji(ex)); }
            }
            ListeleriDoldur();
            return View("Form", model);
        }

        // duzenleme = listedeki hisseyi baska bir hisseyle degistirmek
        public IActionResult Duzenle(int kullaniciId, int hisseId)
        {
            var model = _db.Getir(
                "SELECT KullaniciId, HisseId, EklenmeTarihi FROM IzlemeListesi WHERE KullaniciId = @K AND HisseId = @H",
                r => new IzlemeKaydi
                {
                    KullaniciId = (int)r["KullaniciId"],
                    HisseId = (int)r["HisseId"],
                    EskiHisseId = (int)r["HisseId"],
                    EklenmeTarihi = (DateTime)r["EklenmeTarihi"],
                },
                P("@K", kullaniciId), P("@H", hisseId));
            if (model is null) return NotFound();
            ListeleriDoldur();
            return View("Form", model);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Duzenle(IzlemeKaydi model)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    _db.Calistir(@"UPDATE IzlemeListesi SET HisseId = @YeniH, EklenmeTarihi = GETDATE()
                                   WHERE KullaniciId = @K AND HisseId = @EskiH",
                        P("@YeniH", model.HisseId), P("@K", model.KullaniciId), P("@EskiH", model.EskiHisseId));
                    TempData["Basari"] = "İzleme kaydı güncellendi.";
                    return RedirectToAction(nameof(Index), new { kullaniciId = model.KullaniciId });
                }
                catch (SqlException ex) when (ex.Number is 2627 or 2601)
                {
                    ModelState.AddModelError("", "Bu hisse zaten bu kullanıcının izleme listesinde.");
                }
                catch (SqlException ex) { ModelState.AddModelError("", HataMesaji(ex)); }
            }
            ListeleriDoldur();
            return View("Form", model);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Sil(int kullaniciId, int hisseId)
        {
            _db.Calistir("DELETE FROM IzlemeListesi WHERE KullaniciId = @K AND HisseId = @H",
                P("@K", kullaniciId), P("@H", hisseId));
            TempData["Basari"] = "Hisse izleme listesinden çıkarıldı.";
            return RedirectToAction(nameof(Index), new { kullaniciId });
        }

        private void ListeleriDoldur()
        {
            ViewBag.Kullanicilar = Secimler.Kullanicilar(_db);
            ViewBag.Hisseler = Secimler.Hisseler(_db);
        }
    }
}
