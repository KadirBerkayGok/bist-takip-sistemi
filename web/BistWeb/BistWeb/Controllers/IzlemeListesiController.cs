using BistWeb.Models;
using BistWeb.Veri;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using static BistWeb.Veri.Veritabani;

namespace BistWeb.Controllers
{
    // IzlemeListesi (kullanici <-> hisse N-N iliski) icin CRUD.
    // anahtar birlesik: (KullaniciId, HisseId) -> silme ve guncellemede iki deger de lazim
    [YoneticiGerekli]
    public class IzlemeListesiController : Controller
    {
        private readonly Veritabani _db;
        public IzlemeListesiController(Veritabani db) => _db = db;

        // listede son fiyati (once canli, yoksa son kapanis) ve son sinyali de gosteriyorum
        public IActionResult Index(int? kullaniciId)
        {
            var liste = _db.Listele(@"
                SELECT i.KullaniciId, i.HisseId, i.EklenmeTarihi, k.KullaniciAdi, h.Sembol, h.SirketAdi,
                       COALESCE(a.SonFiyat, d.SonKapanis) AS SonFiyat,         -- COALESCE: ilk NULL olmayan deger
                       d.SonSinyal
                FROM IzlemeListesi i
                JOIN Kullanici k ON k.KullaniciId = i.KullaniciId              -- n-n iliskinin bir tarafi
                JOIN Hisse h     ON h.HisseId = i.HisseId                      -- diger tarafi
                LEFT JOIN AnlikFiyat a    ON a.HisseId = i.HisseId             -- canli fiyat olmayabilir
                LEFT JOIN vw_HisseDurum d ON d.HisseId = i.HisseId             -- son kapanis ve sinyal (view)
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
                    // EklenmeTarihi DEFAULT GETDATE() ile doluyor
                    _db.Calistir("INSERT INTO IzlemeListesi (KullaniciId, HisseId) VALUES (@K, @H)",
                        P("@K", model.KullaniciId), P("@H", model.HisseId));
                    TempData["Basari"] = "Hisse izleme listesine eklendi.";
                    return RedirectToAction(nameof(Index), new { kullaniciId = model.KullaniciId });
                }
                catch (SqlException ex) when (ex.Number is 2627 or 2601)          // PK ihlali: ayni ikili zaten var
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
                    EskiHisseId = (int)r["HisseId"],                       // hangi satiri guncelleyecegimizi hatirla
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
                                   WHERE KullaniciId = @K AND HisseId = @EskiH",   // birlesik anahtarin iki parcasiyla buluyorum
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
