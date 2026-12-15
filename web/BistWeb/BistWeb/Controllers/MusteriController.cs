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
    // MUSTERI rolu: giris yapan kullanicinin kendisi.
    // YONETICI "musteri gibi gez" dediyse: sag ustte secilen musteri (cerez).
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
                // hisselerin toplam degeri: kullanici tanimli fonksiyon (09_fonksiyon.sql)
                PortfoyDegeri = Convert.ToDecimal(_db.Deger("SELECT dbo.fn_PortfoyDegeri(@K)", P("@K", kullanici.KullaniciId))),
            };

            // okunmamis fiyat alarmi bildirimleri (panelin ustunde gosteriliyor)
            panel.OkunmamisBildirimler = _db.Listele(
                "SELECT TOP 3 BildirimId, Mesaj, Zaman, Okundu FROM Bildirim WHERE KullaniciId = @K AND Okundu = 0 ORDER BY Zaman DESC",
                BildirimOku, P("@K", kullanici.KullaniciId));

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

        // Portfoy ve izleme listesi panelden bagimsiz, odakli ekranlar.
        public IActionResult Portfoy()
        {
            var kullanici = AktifMusteri();
            if (kullanici is null) return MusteriYok();

            return View(new MusteriPanel
            {
                Kullanici = kullanici,
                Varliklar = _portfoy.Ozet(kullanici.KullaniciId),
                PortfoyDegeri = Convert.ToDecimal(_db.Deger("SELECT dbo.fn_PortfoyDegeri(@K)", P("@K", kullanici.KullaniciId))),
            });
        }

        public IActionResult IzlemeListem()
        {
            var kullanici = AktifMusteri();
            if (kullanici is null) return MusteriYok();
            ViewBag.Kullanici = kullanici;
            return View(IzlenenleriOku(kullanici.KullaniciId));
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

            islem.KullaniciId = kullanici.KullaniciId;                        // formdan gelen degere guvenmiyorum, oturumdaki musteri
            ModelState.Remove("Islem.KullaniciId");
            ModelState.Remove("Islem.Fiyat");                                 // fiyati prosedur belirliyor (fn_GuncelFiyat)

            if (ModelState.IsValid)
            {
                // EXEC sp_HisseAl / sp_HisseSat: kilitleme, kontrol, kayit, bakiye (trigger), log -> hepsi SQL'de
                var (basarili, mesaj) = _portfoy.MusteriIslemi(kullanici.KullaniciId, islem.HisseId, islem.IslemTuru, islem.Adet);
                if (basarili)
                {
                    TempData["Basari"] = mesaj;
                    return RedirectToAction(nameof(Index));
                }
                ModelState.AddModelError("", mesaj);                          // or. "Bakiye yetersiz: alım tutarı ..."
            }
            islem.Fiyat = islem.HisseId > 0 ? _portfoy.SonFiyat(islem.HisseId) ?? 0 : 0;   // formu tekrar gosterirken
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

        // islem gecmisi ve portfoy CSV (Excel) olarak indir
        public IActionResult IslemlerimCsv()
        {
            var kullanici = AktifMusteri();
            if (kullanici is null) return MusteriYok();
            var islemler = _portfoy.Islemler(kullanici.KullaniciId, 100000);
            return Csv.Dosya("islemlerim",
                ["Zaman", "Hisse", "Tür", "Adet", "Fiyat", "Tutar"],
                islemler.Select(p => new object?[] { p.IslemZamani, p.Sembol, p.IslemTuru, p.Adet, p.Fiyat, p.Tutar }));
        }

        public IActionResult PortfoyCsv()
        {
            var kullanici = AktifMusteri();
            if (kullanici is null) return MusteriYok();
            var ozet = _portfoy.Ozet(kullanici.KullaniciId);
            return Csv.Dosya("portfoyum",
                ["Hisse", "Adet", "Ortalama maliyet", "Güncel fiyat", "Güncel değer", "Kâr/zarar", "Kâr/zarar %"],
                ozet.Select(o => new object?[] { o.Sembol, o.NetAdet, o.OrtalamaMaliyet, o.GuncelFiyat, o.GuncelDeger, o.KarZarar, o.KarZararYuzde }));
        }

        // ---------------------------------------------------------------
        // fiyat alarmlari (12_alarm.sql): listele / kur / sil
        // alarmi "calistiran" web degil, AnlikFiyat tablosundaki trigger
        // ---------------------------------------------------------------
        public IActionResult Alarmlar(int? hisseId)
        {
            var kullanici = AktifMusteri();
            if (kullanici is null) return MusteriYok();
            ViewBag.Alarmlar = AlarmlariOku(kullanici.KullaniciId);
            ViewBag.Hisseler = Secimler.Hisseler(_db);
            var yeni = new FiyatAlarm { HisseId = hisseId ?? 0 };
            if (hisseId is int h)
                yeni.HedefFiyat = Math.Round(_portfoy.SonFiyat(h) ?? 0, 2);     // hedefi guncel fiyatla baslat
            return View(yeni);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult AlarmEkle(FiyatAlarm alarm)
        {
            var kullanici = AktifMusteri();
            if (kullanici is null) return MusteriYok();
            ModelState.Remove(nameof(FiyatAlarm.Sembol));
            if (!ModelState.IsValid)
            {
                ViewBag.Alarmlar = AlarmlariOku(kullanici.KullaniciId);
                ViewBag.Hisseler = Secimler.Hisseler(_db);
                return View("Alarmlar", alarm);
            }
            try
            {
                _db.Calistir(@"INSERT INTO FiyatAlarm (KullaniciId, HisseId, Kosul, HedefFiyat)
                               VALUES (@K, @H, @Kosul, @Hedef)",               // Aktif DEFAULT 1
                    P("@K", kullanici.KullaniciId), P("@H", alarm.HisseId), P("@Kosul", alarm.Kosul), P("@Hedef", alarm.HedefFiyat));
                var sembol = _db.Deger("SELECT Sembol FROM Hisse WHERE HisseId = @H", P("@H", alarm.HisseId));
                TempData["Basari"] = $"Alarm kuruldu: {sembol} {Bicim.Fiyat(alarm.HedefFiyat)} ₺ " +
                                     $"{(alarm.Kosul == "ALTINDA" ? "altına inerse" : "üstüne çıkarsa")} haber verilecek.";
            }
            catch (SqlException ex) { TempData["Hata"] = HataMesaji(ex); }    // or. CHECK kisiti
            return RedirectToAction(nameof(Alarmlar));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult AlarmSil(int alarmId)
        {
            var kullanici = AktifMusteri();
            if (kullanici is null) return MusteriYok();
            // once bildirimlerdeki baglantiyi kopar (FK_Bildirim_Alarm), sonra alarmi sil.
            // WHERE'de KullaniciId de var: musteri baskasinin alarmini silemesin
            _db.Calistir(@"UPDATE Bildirim SET AlarmId = NULL
                           WHERE AlarmId = @A AND KullaniciId = @K;
                           DELETE FROM FiyatAlarm WHERE AlarmId = @A AND KullaniciId = @K;",
                P("@A", alarmId), P("@K", kullanici.KullaniciId));
            TempData["Basari"] = "Alarm silindi.";
            return RedirectToAction(nameof(Alarmlar));
        }

        // bildirimler: listeyi gosterip hepsini okundu yapiyorum
        public IActionResult Bildirimler()
        {
            var kullanici = AktifMusteri();
            if (kullanici is null) return MusteriYok();
            var liste = _db.Listele(
                "SELECT TOP 100 BildirimId, Mesaj, Zaman, Okundu FROM Bildirim WHERE KullaniciId = @K ORDER BY Zaman DESC",
                BildirimOku, P("@K", kullanici.KullaniciId));
            _db.Calistir("UPDATE Bildirim SET Okundu = 1 WHERE KullaniciId = @K AND Okundu = 0", P("@K", kullanici.KullaniciId));
            return View(liste);                                               // Okundu degerleri guncellemeden ONCEKI hali (yeni olanlar vurgulu)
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

        private List<FiyatAlarm> AlarmlariOku(int kullaniciId) => _db.Listele(@"
            SELECT a.AlarmId, a.HisseId, a.Kosul, a.HedefFiyat, a.Aktif, a.OlusturmaZamani,
                   a.TetiklenmeZamani, a.TetiklenenFiyat, h.Sembol,
                   dbo.fn_GuncelFiyat(a.HisseId) AS GuncelFiyat                -- scalar fonksiyon
            FROM FiyatAlarm a
            JOIN Hisse h ON h.HisseId = a.HisseId
            WHERE a.KullaniciId = @K
            ORDER BY a.Aktif DESC, a.OlusturmaZamani DESC",                    // aktifler ustte
            r => new FiyatAlarm
            {
                AlarmId = (int)r["AlarmId"],
                HisseId = (int)r["HisseId"],
                Kosul = (string)r["Kosul"],
                HedefFiyat = (decimal)r["HedefFiyat"],
                Aktif = (bool)r["Aktif"],
                OlusturmaZamani = (DateTime)r["OlusturmaZamani"],
                TetiklenmeZamani = r.TarihYaDaNull("TetiklenmeZamani"),
                TetiklenenFiyat = r.DecimalYaDaNull("TetiklenenFiyat"),
                Sembol = (string)r["Sembol"],
                GuncelFiyat = r.DecimalYaDaNull("GuncelFiyat"),
            },
            P("@K", kullaniciId));

        private List<IzlemeKaydi> IzlenenleriOku(int kullaniciId) => _db.Listele(@"
            SELECT i.HisseId, i.EklenmeTarihi, h.Sembol, h.SirketAdi,
                   COALESCE(a.SonFiyat, d.SonKapanis) AS SonFiyat,
                   CAST((a.SonFiyat - a.OncekiKapanis) * 100.0
                        / NULLIF(a.OncekiKapanis, 0) AS DECIMAL(8,2)) AS DegisimYuzde,
                   d.Trend, d.SonSinyal, d.SonSinyalTarihi
            FROM IzlemeListesi i
            JOIN Hisse h ON h.HisseId = i.HisseId
            LEFT JOIN AnlikFiyat a    ON a.HisseId = i.HisseId
            LEFT JOIN vw_HisseDurum d ON d.HisseId = i.HisseId
            WHERE i.KullaniciId = @K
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
            P("@K", kullaniciId));

        private static Bildirim BildirimOku(SqlDataReader r) => new()
        {
            BildirimId = (int)r["BildirimId"],
            Mesaj = (string)r["Mesaj"],
            Zaman = (DateTime)r["Zaman"],
            Okundu = (bool)r["Okundu"],
        };

        // oturumdaki musteriyi veritabanindan okuyor; musteri gorunumunde degilsek null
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
                : "Müşteri sayfaları için sağ üstten müşteri görünümüne geçin.";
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
