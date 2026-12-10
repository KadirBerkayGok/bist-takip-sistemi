using BistWeb.Models;
using BistWeb.Veri;
using Microsoft.AspNetCore.Mvc;

namespace BistWeb.Controllers
{
    // yonetici: tum kullanicilarin alim / satim islemleri (CRUD).
    // asil is PortfoyServisi'nde (transaction + bakiye + adet kontrolu).
    [YoneticiGerekli]
    public class PortfoyIslemController : Controller
    {
        private readonly Veritabani _db;
        private readonly PortfoyServisi _portfoy;

        public PortfoyIslemController(Veritabani db, PortfoyServisi portfoy)
        {
            _db = db;
            _portfoy = portfoy;
        }

        // listele: islem gecmisi + eldeki hisseler ozeti (kullaniciya gore filtrelenebilir)
        // islem gecmisini CSV (Excel) olarak indir; kullanici filtresi varsa ona gore
        public IActionResult Csv(int? kullaniciId)
        {
            var islemler = _portfoy.Islemler(kullaniciId, 100000);
            return Veri.Csv.Dosya("portfoy_islemleri",
                ["Zaman", "Kullanıcı", "Hisse", "Tür", "Adet", "Fiyat", "Tutar"],
                islemler.Select(p => new object?[] { p.IslemZamani, p.KullaniciAdi, p.Sembol, p.IslemTuru, p.Adet, p.Fiyat, p.Tutar }));
        }

        public IActionResult Index(int? kullaniciId)
        {
            ViewBag.Ozet = _portfoy.Ozet(kullaniciId);                        // GROUP BY + HAVING
            ViewBag.Kullanicilar = Secimler.Kullanicilar(_db);                // filtre acilir listesi
            ViewBag.KullaniciId = kullaniciId;
            return View(_portfoy.Islemler(kullaniciId));
        }

        public IActionResult Ekle(int? kullaniciId)
        {
            ListeleriDoldur();
            return View("Form", new PortfoyIslem { KullaniciId = kullaniciId ?? 0 });
        }

        [HttpPost, ValidateAntiForgeryToken]                                  // CSRF korumasi
        public IActionResult Ekle(PortfoyIslem model)
        {
            if (ModelState.IsValid)                                           // [Range] vb. kurallar gecti mi
            {
                var hata = _portfoy.Ekle(model);                              // null = basarili
                if (hata is null)
                {
                    TempData["Basari"] = $"{model.IslemTuru} işlemi kaydedildi, bakiye güncellendi.";
                    return RedirectToAction(nameof(Index), new { kullaniciId = model.KullaniciId });
                }
                ModelState.AddModelError("", hata);                           // formun ustunde goster
            }
            ListeleriDoldur();
            return View("Form", model);
        }

        public IActionResult Duzenle(int id)
        {
            var model = _portfoy.Oku(id);
            if (model is null) return NotFound();                             // boyle bir islem yok -> 404
            ListeleriDoldur();
            return View("Form", model);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Duzenle(PortfoyIslem model)
        {
            var eski = _portfoy.Oku(model.IslemId);                           // bakiye etkisini geri almak icin eski hali
            if (eski is null) return NotFound();

            if (ModelState.IsValid)
            {
                var hata = _portfoy.Guncelle(eski, model);
                if (hata is null)
                {
                    TempData["Basari"] = "İşlem güncellendi, bakiye yeniden hesaplandı.";
                    return RedirectToAction(nameof(Index), new { kullaniciId = model.KullaniciId });
                }
                ModelState.AddModelError("", hata);
            }
            ListeleriDoldur();
            return View("Form", model);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Sil(int id)
        {
            var eski = _portfoy.Oku(id);
            if (eski is null) return NotFound();

            var hata = _portfoy.Sil(eski);                                    // silme + bakiyeyi geri alma tek transaction
            if (hata is null) TempData["Basari"] = "İşlem silindi, bakiye geri alındı.";
            else TempData["Hata"] = hata;
            return RedirectToAction(nameof(Index));
        }

        // formda hisse secilince fiyat kutusunu doldurmak icin (javascript cagiriyor)
        public IActionResult SonFiyat(int hisseId) => Json(new { fiyat = _portfoy.SonFiyat(hisseId) });

        private void ListeleriDoldur()
        {
            ViewBag.Kullanicilar = Secimler.Kullanicilar(_db);
            ViewBag.Hisseler = Secimler.Hisseler(_db);
        }
    }
}
