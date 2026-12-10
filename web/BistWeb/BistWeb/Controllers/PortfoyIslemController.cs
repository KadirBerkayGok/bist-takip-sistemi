using BistWeb.Models;
using BistWeb.Veri;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using static BistWeb.Veri.Veritabani;

namespace BistWeb.Controllers
{
    // sanal alim / satim islemleri.
    // her ekleme / duzenleme / silme TEK TRANSACTION icinde:
    //   1. islem kaydi yazilir (veya silinir)
    //   2. kullanicinin bakiyesi guncellenir (ALIS dusurur, SATIS arttirir)
    //   3. elde eksi hisse kalmadigi kontrol edilir
    // bakiye yetmezse CK_Kullanici_Bakiye kisiti hata verir, her sey ROLLBACK olur.
    public class PortfoyIslemController : Controller
    {
        private readonly Veritabani _db;
        public PortfoyIslemController(Veritabani db) => _db = db;

        private class IslemHatasi(string mesaj) : Exception(mesaj);

        public IActionResult Index(int? kullaniciId)
        {
            var islemler = _db.Listele(@"
                SELECT p.IslemId, p.KullaniciId, p.HisseId, p.IslemTuru, p.Adet, p.Fiyat, p.IslemZamani,
                       k.KullaniciAdi, h.Sembol
                FROM PortfoyIslem p
                JOIN Kullanici k ON k.KullaniciId = p.KullaniciId
                JOIN Hisse h     ON h.HisseId = p.HisseId
                WHERE (@K IS NULL OR p.KullaniciId = @K)
                ORDER BY p.IslemZamani DESC, p.IslemId DESC",
                r => new PortfoyIslem
                {
                    IslemId = (int)r["IslemId"],
                    KullaniciId = (int)r["KullaniciId"],
                    HisseId = (int)r["HisseId"],
                    IslemTuru = (string)r["IslemTuru"],
                    Adet = (int)r["Adet"],
                    Fiyat = (decimal)r["Fiyat"],
                    IslemZamani = (DateTime)r["IslemZamani"],
                    KullaniciAdi = (string)r["KullaniciAdi"],
                    Sembol = (string)r["Sembol"],
                },
                P("@K", kullaniciId));

            // portfoy ozeti: GROUP BY + HAVING ile elde kalan (net adet > 0) hisseler
            var ozet = _db.Listele(@"
                SELECT k.KullaniciAdi, h.Sembol,
                       SUM(CASE WHEN p.IslemTuru = N'ALIS' THEN p.Adet ELSE -p.Adet END) AS NetAdet,
                       SUM(CASE WHEN p.IslemTuru = N'ALIS' THEN p.Adet * p.Fiyat END)
                         / NULLIF(SUM(CASE WHEN p.IslemTuru = N'ALIS' THEN p.Adet END), 0) AS OrtalamaMaliyet,
                       COALESCE(MAX(a.SonFiyat), MAX(d.SonKapanis)) AS GuncelFiyat
                FROM PortfoyIslem p
                JOIN Kullanici k ON k.KullaniciId = p.KullaniciId
                JOIN Hisse h     ON h.HisseId = p.HisseId
                LEFT JOIN AnlikFiyat a    ON a.HisseId = p.HisseId
                LEFT JOIN vw_HisseDurum d ON d.HisseId = p.HisseId
                WHERE (@K IS NULL OR p.KullaniciId = @K)
                GROUP BY k.KullaniciAdi, h.Sembol
                HAVING SUM(CASE WHEN p.IslemTuru = N'ALIS' THEN p.Adet ELSE -p.Adet END) > 0
                ORDER BY k.KullaniciAdi, h.Sembol",
                r => new PortfoyOzet
                {
                    KullaniciAdi = (string)r["KullaniciAdi"],
                    Sembol = (string)r["Sembol"],
                    NetAdet = (int)r["NetAdet"],
                    OrtalamaMaliyet = r.DecimalYaDaNull("OrtalamaMaliyet"),
                    GuncelFiyat = r.DecimalYaDaNull("GuncelFiyat"),
                },
                P("@K", kullaniciId));

            ViewBag.Ozet = ozet;
            ViewBag.Kullanicilar = Secimler.Kullanicilar(_db);
            ViewBag.KullaniciId = kullaniciId;
            return View(islemler);
        }

        public IActionResult Ekle(int? kullaniciId)
        {
            ListeleriDoldur();
            return View("Form", new PortfoyIslem { KullaniciId = kullaniciId ?? 0 });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Ekle(PortfoyIslem model)
        {
            if (ModelState.IsValid)
            {
                var hata = Transactionla((b, t) =>
                {
                    Calistir(b, t, @"INSERT INTO PortfoyIslem (KullaniciId, HisseId, IslemTuru, Adet, Fiyat)
                                     VALUES (@K, @H, @Tur, @Adet, @Fiyat)",
                        P("@K", model.KullaniciId), P("@H", model.HisseId), P("@Tur", model.IslemTuru),
                        P("@Adet", model.Adet), P("@Fiyat", model.Fiyat));
                    BakiyeEtkisi(b, t, model, +1);
                    EldekiAdetKontrol(b, t, model.KullaniciId, model.HisseId);
                });
                if (hata is null)
                {
                    TempData["Basari"] = $"{model.IslemTuru} işlemi kaydedildi, bakiye güncellendi.";
                    return RedirectToAction(nameof(Index), new { kullaniciId = model.KullaniciId });
                }
                ModelState.AddModelError("", hata);
            }
            ListeleriDoldur();
            return View("Form", model);
        }

        public IActionResult Duzenle(int id)
        {
            var model = Oku(id);
            if (model is null) return NotFound();
            ListeleriDoldur();
            return View("Form", model);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Duzenle(PortfoyIslem model)
        {
            var eski = Oku(model.IslemId);
            if (eski is null) return NotFound();

            if (ModelState.IsValid)
            {
                var hata = Transactionla((b, t) =>
                {
                    BakiyeEtkisi(b, t, eski, -1);   // eski islemin bakiyeye etkisini geri aliyorum
                    Calistir(b, t, @"UPDATE PortfoyIslem
                                     SET KullaniciId = @K, HisseId = @H, IslemTuru = @Tur, Adet = @Adet, Fiyat = @Fiyat
                                     WHERE IslemId = @Id",
                        P("@K", model.KullaniciId), P("@H", model.HisseId), P("@Tur", model.IslemTuru),
                        P("@Adet", model.Adet), P("@Fiyat", model.Fiyat), P("@Id", model.IslemId));
                    BakiyeEtkisi(b, t, model, +1);  // yeni halini uyguluyorum
                    EldekiAdetKontrol(b, t, eski.KullaniciId, eski.HisseId);
                    EldekiAdetKontrol(b, t, model.KullaniciId, model.HisseId);
                });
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
            var eski = Oku(id);
            if (eski is null) return NotFound();

            var hata = Transactionla((b, t) =>
            {
                BakiyeEtkisi(b, t, eski, -1);
                Calistir(b, t, "DELETE FROM PortfoyIslem WHERE IslemId = @Id", P("@Id", id));
                EldekiAdetKontrol(b, t, eski.KullaniciId, eski.HisseId);
            });
            if (hata is null) TempData["Basari"] = "İşlem silindi, bakiye geri alındı.";
            else TempData["Hata"] = hata;
            return RedirectToAction(nameof(Index));
        }

        // form'da hisse secilince fiyat kutusunu doldurmak icin (canli fiyat yoksa son kapanis)
        public IActionResult SonFiyat(int hisseId)
        {
            var fiyat = _db.Deger(@"
                SELECT COALESCE(
                    (SELECT SonFiyat FROM AnlikFiyat WHERE HisseId = @H),
                    (SELECT TOP 1 Kapanis FROM FiyatGecmisi WHERE HisseId = @H ORDER BY Tarih DESC))",
                P("@H", hisseId));
            return Json(new { fiyat });
        }

        // ---------------------------------------------------------------
        // yardimcilar
        // ---------------------------------------------------------------

        private PortfoyIslem? Oku(int id) => _db.Getir(
            "SELECT IslemId, KullaniciId, HisseId, IslemTuru, Adet, Fiyat, IslemZamani FROM PortfoyIslem WHERE IslemId = @Id",
            r => new PortfoyIslem
            {
                IslemId = (int)r["IslemId"],
                KullaniciId = (int)r["KullaniciId"],
                HisseId = (int)r["HisseId"],
                IslemTuru = (string)r["IslemTuru"],
                Adet = (int)r["Adet"],
                Fiyat = (decimal)r["Fiyat"],
                IslemZamani = (DateTime)r["IslemZamani"],
            },
            P("@Id", id));

        // verilen islemleri tek transaction'da calistiriyor; hata olursa ROLLBACK edip mesaj donduruyor
        private string? Transactionla(Action<SqlConnection, SqlTransaction> islemler)
        {
            using var baglanti = _db.BaglantiAc();
            using var transaction = baglanti.BeginTransaction();
            try
            {
                islemler(baglanti, transaction);
                transaction.Commit();
                return null;
            }
            catch (IslemHatasi ex)
            {
                transaction.Rollback();
                return ex.Message;
            }
            catch (SqlException ex)
            {
                transaction.Rollback();
                return ex.Message.Contains("CK_Kullanici_Bakiye")
                    ? "Bakiye yetersiz: bu alım için kullanıcının yeterli parası yok."
                    : HataMesaji(ex);
            }
        }

        private static int Calistir(SqlConnection b, SqlTransaction t, string sql, params SqlParameter[] p)
        {
            using var komut = new SqlCommand(sql, b, t);
            komut.Parameters.AddRange(p);
            return komut.ExecuteNonQuery();
        }

        // ALIS bakiyeden duser, SATIS bakiyeye eklenir. yon = -1 ise etkiyi geri aliyorum
        private static void BakiyeEtkisi(SqlConnection b, SqlTransaction t, PortfoyIslem i, int yon)
        {
            decimal etki = (i.IslemTuru == "ALIS" ? -1 : 1) * i.Adet * i.Fiyat * yon;
            Calistir(b, t, "UPDATE Kullanici SET Bakiye = Bakiye + @Etki WHERE KullaniciId = @K",
                P("@Etki", etki), P("@K", i.KullaniciId));
        }

        // kullanicinin elindekinden fazla hisse satilmasin
        private static void EldekiAdetKontrol(SqlConnection b, SqlTransaction t, int kullaniciId, int hisseId)
        {
            using var komut = new SqlCommand(@"
                SELECT ISNULL(SUM(CASE WHEN IslemTuru = N'ALIS' THEN Adet ELSE -Adet END), 0)
                FROM PortfoyIslem WHERE KullaniciId = @K AND HisseId = @H", b, t);
            komut.Parameters.AddRange([P("@K", kullaniciId), P("@H", hisseId)]);
            int net = Convert.ToInt32(komut.ExecuteScalar());
            if (net < 0)
                throw new IslemHatasi($"Elde yeterli hisse yok: bu işlemle net adet {net} oluyor.");
        }

        private void ListeleriDoldur()
        {
            ViewBag.Kullanicilar = Secimler.Kullanicilar(_db);
            ViewBag.Hisseler = Secimler.Hisseler(_db);
        }
    }
}
