using BistWeb.Models;
using BistWeb.Veri;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using static BistWeb.Veri.Veritabani;

namespace BistWeb.Controllers
{
    // =====================================================================
    // musteri gorunumu: uygulamayi kullanan bir yatirimcinin gordugu sayfalar.
    // musteri sadece KENDI verisini gorur: bakiyesi, portfoyu, izleme listesi.
    // hangi musteri oldugumuz sag ustteki secimden (cerez) geliyor.
    // =====================================================================
    public class MusteriController : Controller
    {
        private readonly Veritabani _db;
        private readonly PortfoyServisi _portfoy;
        private readonly PiyasaSorgulari _piyasa;

        public MusteriController(Veritabani db, PortfoyServisi portfoy, PiyasaSorgulari piyasa)
        {
            _db = db;
            _portfoy = portfoy;
            _piyasa = piyasa;
        }

        // ---------------------------------------------------------------
        // panel: bakiye, varliklar, izleme listesi, sinyaller
        // ---------------------------------------------------------------
        public IActionResult Index()
        {
            var kullanici = AktifMusteri();                                   // cerezdeki musteriyi oku
            if (kullanici is null) return MusteriYok();

            var panel = new MusteriPanel
            {
                Kullanici = kullanici,
                Varliklar = _portfoy.Ozet(kullanici.KullaniciId),             // GROUP BY + HAVING ile eldeki hisseler
                SonIslemler = _portfoy.Islemler(kullanici.KullaniciId, 5),    // son 5 islem
            };

            // izleme listesi: canli fiyat, gunluk degisim, trend ve son sinyal ile
            panel.Izlenenler = _db.Listele(@"
                SELECT i.HisseId, i.EklenmeTarihi, h.Sembol, h.SirketAdi,
                       COALESCE(a.SonFiyat, d.SonKapanis) AS SonFiyat,            -- canli fiyat yoksa son kapanis
                       CAST((a.SonFiyat - a.OncekiKapanis) * 100.0
                            / NULLIF(a.OncekiKapanis, 0) AS DECIMAL(8,2)) AS DegisimYuzde,
                       d.Trend, d.SonSinyal, d.SonSinyalTarihi
                FROM IzlemeListesi i
                JOIN Hisse h ON h.HisseId = i.HisseId
                LEFT JOIN AnlikFiyat a    ON a.HisseId = i.HisseId
                LEFT JOIN vw_HisseDurum d ON d.HisseId = i.HisseId
                WHERE i.KullaniciId = @K                                          -- sadece bu musterinin listesi
                ORDER BY h.Sembol",
                r => new IzlemeKaydi
                {
                    HisseId = (int)r["HisseId"],
                    EklenmeTarihi = (DateTime)r["EklenmeTarihi"],
                    Sembol = (string)r["Sembol"],
                    SirketAdi = (string)r["SirketAdi"],
                    SonFiyat = r.DecimalYaDaNull("SonFiyat"),
                    DegisimYuzde = r.DecimalYaDaNull("DegisimYuzde"),
                    Trend = r.MetinYaDaNull("Trend"),
                    SonSinyal = r.MetinYaDaNull("SonSinyal"),
                    SonSinyalTarihi = r.TarihYaDaNull("SonSinyalTarihi"),
                },
                P("@K", kullanici.KullaniciId));

            // izledigi veya elinde olan hisselerin son sinyalleri (IN + UNION alt sorgusu)
            panel.IzlenenSinyaller = _db.Listele(@"
                SELECT TOP 8 s.HisseId, h.Sembol, s.Tarih, s.SinyalTuru, f.Kapanis
                FROM Sinyal s
                JOIN Hisse h ON h.HisseId = s.HisseId
                LEFT JOIN FiyatGecmisi f ON f.HisseId = s.HisseId AND f.Tarih = s.Tarih
                WHERE s.HisseId IN (SELECT HisseId FROM IzlemeListesi WHERE KullaniciId = @K   -- izledikleri
                                    UNION
                                    SELECT HisseId FROM PortfoyIslem WHERE KullaniciId = @K)   -- islem yaptiklari
                ORDER BY s.Tarih DESC",
                SinyalController.SinyalOku, P("@K", kullanici.KullaniciId));

            return View(panel);
        }

        // ---------------------------------------------------------------
        // alim / satim formu
        // ---------------------------------------------------------------
        public IActionResult Islem(int? hisseId, string tur = "ALIS")
        {
            var kullanici = AktifMusteri();
            if (kullanici is null) return MusteriYok();

            var islem = new PortfoyIslem
            {
                KullaniciId = kullanici.KullaniciId,                          // musteri sadece kendi adina islem yapar
                HisseId = hisseId ?? 0,
                IslemTuru = tur == "SATIS" ? "SATIS" : "ALIS",
            };
            if (hisseId is not null)
                islem.Fiyat = _portfoy.SonFiyat(hisseId.Value) ?? 0;          // fiyati guncel fiyatla doldur

            return View(FormuHazirla(islem, kullanici));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Islem([Bind(Prefix = "Islem")] PortfoyIslem islem)
        {
            var kullanici = AktifMusteri();
            if (kullanici is null) return MusteriYok();

            islem.KullaniciId = kullanici.KullaniciId;                        // formdan gelen degere guvenmiyorum, cerezdeki musteri
            ModelState.Remove("Islem.KullaniciId");

            // musteri fiyati kendisi belirleyemez: islem guncel piyasa fiyatindan yapilir
            var guncel = islem.HisseId > 0 ? _portfoy.SonFiyat(islem.HisseId) : null;
            if (guncel is null) ModelState.AddModelError("", "Bu hisse için güncel fiyat bulunamadı.");
            else islem.Fiyat = guncel.Value;
            ModelState.Remove("Islem.Fiyat");

            if (ModelState.IsValid)
            {
                var hata = _portfoy.Ekle(islem);                              // transaction: kayit + bakiye + adet kontrolu
                if (hata is null)
                {
                    TempData["Basari"] = $"{(islem.IslemTuru == "ALIS" ? "Alış" : "Satış")} gerçekleşti: " +
                                         $"{islem.Adet} lot × {Bicim.Fiyat(islem.Fiyat)} ₺ = {Bicim.Para(islem.Tutar)}";
                    return RedirectToAction(nameof(Index));
                }
                ModelState.AddModelError("", hata);                           // or. "Bakiye yetersiz"
            }
            return View(FormuHazirla(islem, kullanici));
        }

        // form ekranindaki son fiyat / elde adet bilgisi icin (hisse degisince javascript cagiriyor)
        public IActionResult HisseBilgi(int hisseId)
        {
            var kullanici = AktifMusteri();
            if (kullanici is null) return Unauthorized();
            return Json(new
            {
                fiyat = _portfoy.SonFiyat(hisseId),
                eldeki = _portfoy.EldekiAdet(kullanici.KullaniciId, hisseId),
            });
        }

        // ---------------------------------------------------------------
        // islem gecmisi
        // ---------------------------------------------------------------
        public IActionResult Islemlerim()
        {
            var kullanici = AktifMusteri();
            if (kullanici is null) return MusteriYok();
            ViewBag.Kullanici = kullanici;
            return View(_portfoy.Islemler(kullanici.KullaniciId));            // sadece kendi islemleri
        }

        // ---------------------------------------------------------------
        // izleme listesine ekle / cikar (yildiz butonu)
        // ---------------------------------------------------------------
        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult IzlemeDegistir(int hisseId, string? donus)
        {
            var kullanici = AktifMusteri();
            if (kullanici is null) return MusteriYok();

            // varsa siliyorum, yoksa ekliyorum (tek sorguda IF EXISTS)
            var sonuc = _db.Deger(@"
                IF EXISTS (SELECT 1 FROM IzlemeListesi WHERE KullaniciId = @K AND HisseId = @H)
                BEGIN
                    DELETE FROM IzlemeListesi WHERE KullaniciId = @K AND HisseId = @H;   -- zaten izliyorsa cikar
                    SELECT N'cikarildi';
                END
                ELSE
                BEGIN
                    INSERT INTO IzlemeListesi (KullaniciId, HisseId) VALUES (@K, @H);    -- izlemiyorsa ekle
                    SELECT N'eklendi';
                END",
                P("@K", kullanici.KullaniciId), P("@H", hisseId));

            var sembol = _db.Deger("SELECT Sembol FROM Hisse WHERE HisseId = @H", P("@H", hisseId));
            TempData["Basari"] = (string?)sonuc == "eklendi"
                ? $"{sembol} izleme listenize eklendi."
                : $"{sembol} izleme listenizden çıkarıldı.";

            // geldigi sayfaya geri don (sadece site ici adresler)
            return Url.IsLocalUrl(donus) ? Redirect(donus!) : RedirectToAction(nameof(Index));
        }

        // ---------------------------------------------------------------
        // yardimcilar
        // ---------------------------------------------------------------

        // cerezdeki musteriyi veritabanindan okuyor; musteri modunda degilsek null
        private Kullanici? AktifMusteri()
        {
            if (!Oturum.MusteriModu(HttpContext)) return null;
            var id = Oturum.MusteriId(HttpContext);
            if (id is null) return null;
            return _db.Getir(
                "SELECT KullaniciId, KullaniciAdi, Eposta, Bakiye, KayitTarihi FROM Kullanici WHERE KullaniciId = @Id",
                r => new Kullanici
                {
                    KullaniciId = (int)r["KullaniciId"],
                    KullaniciAdi = (string)r["KullaniciAdi"],
                    Eposta = (string)r["Eposta"],
                    Bakiye = (decimal)r["Bakiye"],
                    KayitTarihi = (DateTime)r["KayitTarihi"],
                },
                P("@Id", id));
        }

        // musteri modunda degilsek ya da secili musteri silinmisse
        private IActionResult MusteriYok()
        {
            TempData["Hata"] = Oturum.MusteriModu(HttpContext)
                ? "Seçili müşteri bulunamadı. Sağ üstten başka bir müşteri seçin."
                : "Müşteri sayfaları için sağ üstten müşteri moduna geçin.";
            return RedirectToAction("Index", "Home");
        }

        private MusteriIslemFormu FormuHazirla(PortfoyIslem islem, Kullanici kullanici)
        {
            ViewBag.Hisseler = Secimler.Hisseler(_db);                        // hisse acilir listesi
            return new MusteriIslemFormu
            {
                Islem = islem,
                Bakiye = kullanici.Bakiye,
                EldekiAdet = islem.HisseId > 0 ? _portfoy.EldekiAdet(kullanici.KullaniciId, islem.HisseId) : 0,
            };
        }
    }
}
