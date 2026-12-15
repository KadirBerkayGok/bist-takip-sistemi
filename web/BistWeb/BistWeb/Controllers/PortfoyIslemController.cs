using BistWeb.Models;
using BistWeb.Veri;
using Microsoft.AspNetCore.Mvc;
using static BistWeb.Veri.Veritabani;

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
            int ilkHisse = Convert.ToInt32(_db.Deger("SELECT TOP 1 HisseId FROM Hisse ORDER BY Sembol") ?? 0);
            return View("Form", new PortfoyIslem
            {
                KullaniciId = kullaniciId ?? 0,
                HisseId = ilkHisse,
                IslemTuru = "ALIS",
                Adet = 1,
                Fiyat = ilkHisse > 0 ? _portfoy.SonFiyat(ilkHisse) ?? 0 : 0,
            });
        }

        [HttpPost, ValidateAntiForgeryToken]                                  // CSRF korumasi
        public IActionResult Ekle(PortfoyIslem model)
        {
            // Tarayicidan gonderilen fiyata guvenmiyorum. Sanal emir her zaman
            // sunucudaki son piyasa fiyatindan gerceklesir.
            ModelState.Remove(nameof(PortfoyIslem.Fiyat));
            model.Fiyat = model.HisseId > 0 ? _portfoy.SonFiyat(model.HisseId) ?? 0 : 0;
            if (model.HisseId > 0 && model.Fiyat <= 0)
                ModelState.AddModelError(nameof(PortfoyIslem.Fiyat), "Bu hisse için güncel fiyat bulunamadı.");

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

        // Sanal terminal: secilen hissenin OHLC serisi, teknik ozeti ve hesap bilgisi.
        // Tamamen salt okunur; asil alim/satim yukaridaki Ekle POST akisini kullanir.
        public IActionResult TerminalVeri(int hisseId, int? kullaniciId)
        {
            var hisse = _db.Getir(@"
                SELECT h.HisseId, h.Sembol, h.SirketAdi, se.SektorAdi,
                       COALESCE(a.SonFiyat, d.SonKapanis) AS SonFiyat,
                       a.OncekiKapanis, d.SMA20, d.SMA50, d.Trend, d.SonSinyal
                FROM Hisse h
                JOIN Sektor se ON se.SektorId = h.SektorId
                LEFT JOIN AnlikFiyat a ON a.HisseId = h.HisseId
                LEFT JOIN vw_HisseDurum d ON d.HisseId = h.HisseId
                WHERE h.HisseId = @H",
                r => new
                {
                    HisseId = (int)r["HisseId"],
                    Sembol = (string)r["Sembol"],
                    SirketAdi = (string)r["SirketAdi"],
                    SektorAdi = (string)r["SektorAdi"],
                    SonFiyat = r.DecimalYaDaNull("SonFiyat"),
                    OncekiKapanis = r.DecimalYaDaNull("OncekiKapanis"),
                    SMA20 = r.DecimalYaDaNull("SMA20"),
                    SMA50 = r.DecimalYaDaNull("SMA50"),
                    Trend = r.MetinYaDaNull("Trend"),
                    SonSinyal = r.MetinYaDaNull("SonSinyal"),
                }, P("@H", hisseId));

            if (hisse is null) return NotFound();

            var seri = _db.Listele(@"
                WITH SonFiyat AS (
                    SELECT TOP (126) HisseId, Tarih, Acilis, Yuksek, Dusuk, Kapanis, Hacim
                    FROM FiyatGecmisi WHERE HisseId = @H ORDER BY Tarih DESC
                )
                SELECT f.Tarih, f.Acilis, f.Yuksek, f.Dusuk, f.Kapanis, f.Hacim,
                       g.SMA20, g.SMA50, b.BollingerUst, b.BollingerAlt
                FROM SonFiyat f
                LEFT JOIN vw_TeknikGosterge g ON g.HisseId = f.HisseId AND g.Tarih = f.Tarih
                LEFT JOIN vw_GelismisGosterge b ON b.HisseId = f.HisseId AND b.Tarih = f.Tarih
                ORDER BY f.Tarih",
                r => new GrafikNoktasi
                {
                    Tarih = (DateTime)r["Tarih"],
                    Acilis = r.DecimalYaDaNull("Acilis"),
                    Yuksek = r.DecimalYaDaNull("Yuksek"),
                    Dusuk = r.DecimalYaDaNull("Dusuk"),
                    Kapanis = (decimal)r["Kapanis"],
                    Hacim = r["Hacim"] is DBNull ? null : Convert.ToInt64(r["Hacim"]),
                    SMA20 = r.DecimalYaDaNull("SMA20"),
                    SMA50 = r.DecimalYaDaNull("SMA50"),
                    BollingerUst = r.DecimalYaDaNull("BollingerUst"),
                    BollingerAlt = r.DecimalYaDaNull("BollingerAlt"),
                }, P("@H", hisseId));

            decimal? rsi = _db.Getir(@"
                SELECT TOP 1 RSI14 FROM vw_GelismisGosterge
                WHERE HisseId = @H ORDER BY Tarih DESC",
                r => r.DecimalYaDaNull("RSI14"), P("@H", hisseId));

            var sonNokta = seri.LastOrDefault();
            decimal? sma20 = hisse.SMA20 ?? sonNokta?.SMA20;
            decimal? sma50 = hisse.SMA50 ?? sonNokta?.SMA50;
            string trend = sma20 is decimal kisaTrend && sma50 is decimal uzunTrend
                ? kisaTrend > uzunTrend ? "YUKARI" : kisaTrend < uzunTrend ? "AŞAĞI" : "YATAY"
                : hisse.Trend ?? "VERİ BEKLENİYOR";

            decimal? bakiye = null;
            int eldeki = 0;
            if (kullaniciId is > 0)
            {
                var b = _db.Deger("SELECT Bakiye FROM Kullanici WHERE KullaniciId = @K AND Rol = N'MUSTERI'", P("@K", kullaniciId));
                if (b is not null)
                {
                    bakiye = Convert.ToDecimal(b);
                    eldeki = _portfoy.EldekiAdet(kullaniciId.Value, hisseId);
                }
            }

            int puan = 50;
            var nedenler = new List<string>();
            if (sma20 is decimal kisa && sma50 is decimal uzun)
            {
                if (kisa > uzun) { puan += 20; nedenler.Add("SMA20, SMA50 üzerinde"); }
                else { puan -= 20; nedenler.Add("SMA20, SMA50 altında"); }
            }
            if (rsi is decimal rsiDeger)
            {
                if (rsiDeger is >= 45 and <= 65) { puan += 10; nedenler.Add("RSI dengeli"); }
                else if (rsiDeger >= 70) { puan -= 15; nedenler.Add("RSI aşırı alım bölgesinde"); }
                else if (rsiDeger <= 30) { puan += 5; nedenler.Add("RSI aşırı satım bölgesinde"); }
            }
            if (hisse.SonSinyal == "AL") { puan += 15; nedenler.Add("son sinyal AL"); }
            if (hisse.SonSinyal == "SAT") { puan -= 15; nedenler.Add("son sinyal SAT"); }
            puan = Math.Clamp(puan, 0, 100);
            string karar = puan >= 65 ? "AL için olumlu" : puan <= 35 ? "Temkinli / SAT" : "Nötr / İzle";

            decimal? degisim = hisse.SonFiyat is decimal son && hisse.OncekiKapanis is decimal once && once != 0
                ? Math.Round((son - once) * 100 / once, 2)
                : null;

            return Json(new
            {
                hisse.HisseId,
                hisse.Sembol,
                hisse.SirketAdi,
                hisse.SektorAdi,
                hisse.SonFiyat,
                DegisimYuzde = degisim,
                SMA20 = sma20,
                SMA50 = sma50,
                RSI14 = rsi,
                Trend = trend,
                hisse.SonSinyal,
                Puan = puan,
                Karar = karar,
                Aciklama = nedenler.Count == 0 ? "Teknik gösterge oluşması bekleniyor." : string.Join(" · ", nedenler),
                Bakiye = bakiye,
                Eldeki = eldeki,
                Seri = seri.Select(x => new
                {
                    Tarih = x.Tarih.ToString("yyyy-MM-dd"),
                    x.Acilis, x.Yuksek, x.Dusuk, x.Kapanis, x.Hacim,
                    x.SMA20, x.SMA50, x.BollingerUst, x.BollingerAlt,
                }),
                SonGunler = seri.TakeLast(8).Reverse().Select(x => new
                {
                    Tarih = x.Tarih.ToString("dd.MM.yyyy"),
                    x.Acilis, x.Yuksek, x.Dusuk, x.Kapanis, x.Hacim,
                }),
            });
        }

        private void ListeleriDoldur()
        {
            ViewBag.Kullanicilar = Secimler.Kullanicilar(_db);
            ViewBag.Hisseler = Secimler.Hisseler(_db);
        }
    }
}
