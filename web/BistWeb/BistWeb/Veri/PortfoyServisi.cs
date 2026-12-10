using BistWeb.Models;
using Microsoft.Data.SqlClient;
using static BistWeb.Veri.Veritabani;

namespace BistWeb.Veri
{
    // ---------------------------------------------------------------------
    // sanal alim / satim islemleri.
    // hem yonetici (PortfoyIslemController) hem musteri (MusteriController) bunu kullaniyor.
    // her ekleme / duzenleme / silme TEK TRANSACTION icinde:
    //   1. islem kaydi yazilir (veya silinir)
    //   2. kullanicinin bakiyesi guncellenir (ALIS dusurur, SATIS arttirir)
    //   3. elde eksi hisse kalmadigi kontrol edilir
    // herhangi bir adim hata verirse ROLLBACK ile hepsi geri aliniyor.
    // ---------------------------------------------------------------------
    public class PortfoyServisi
    {
        private readonly Veritabani _db;                                     // baglanti yardimcisi
        public PortfoyServisi(Veritabani db) => _db = db;                    // program.cs'den veriliyor (dependency injection)

        // kendi kontrolumuzden cikan hatalar icin (or. elde yeterli hisse yok)
        private class IslemHatasi(string mesaj) : Exception(mesaj);

        // ---------------------------------------------------------------
        // okuma sorgulari
        // ---------------------------------------------------------------

        // islem gecmisi; kullaniciId verilirse sadece o kullanicinin islemleri
        public List<PortfoyIslem> Islemler(int? kullaniciId, int adet = 500) => _db.Listele(@"
            SELECT TOP (@Adet) p.IslemId, p.KullaniciId, p.HisseId, p.IslemTuru, p.Adet, p.Fiyat, p.IslemZamani,
                   k.KullaniciAdi, h.Sembol
            FROM PortfoyIslem p
            JOIN Kullanici k ON k.KullaniciId = p.KullaniciId          -- kullanici adini gostermek icin
            JOIN Hisse h     ON h.HisseId = p.HisseId                  -- hisse sembolunu gostermek icin
            WHERE (@K IS NULL OR p.KullaniciId = @K)                   -- @K bos ise hepsi, doluysa filtre
            ORDER BY p.IslemZamani DESC, p.IslemId DESC",              // en yeni islem en ustte
            IslemOku, P("@K", kullaniciId), P("@Adet", adet));

        // tek islem (duzenleme ve silme icin)
        public PortfoyIslem? Oku(int id) => _db.Getir(@"
            SELECT p.IslemId, p.KullaniciId, p.HisseId, p.IslemTuru, p.Adet, p.Fiyat, p.IslemZamani,
                   k.KullaniciAdi, h.Sembol
            FROM PortfoyIslem p
            JOIN Kullanici k ON k.KullaniciId = p.KullaniciId
            JOIN Hisse h     ON h.HisseId = p.HisseId
            WHERE p.IslemId = @Id",
            IslemOku, P("@Id", id));

        // portfoy ozeti: GROUP BY + HAVING ile elde kalan (net adet > 0) hisseler
        public List<PortfoyOzet> Ozet(int? kullaniciId) => _db.Listele(@"
            SELECT k.KullaniciAdi, h.HisseId, h.Sembol,
                   SUM(CASE WHEN p.IslemTuru = N'ALIS' THEN p.Adet ELSE -p.Adet END) AS NetAdet,   -- alislar +, satislar -
                   SUM(CASE WHEN p.IslemTuru = N'ALIS' THEN p.Adet * p.Fiyat END)
                     / NULLIF(SUM(CASE WHEN p.IslemTuru = N'ALIS' THEN p.Adet END), 0) AS OrtalamaMaliyet, -- agirlikli ortalama alis fiyati
                   COALESCE(MAX(a.SonFiyat), MAX(d.SonKapanis)) AS GuncelFiyat                 -- canli fiyat yoksa son kapanis
            FROM PortfoyIslem p
            JOIN Kullanici k ON k.KullaniciId = p.KullaniciId
            JOIN Hisse h     ON h.HisseId = p.HisseId
            LEFT JOIN AnlikFiyat a    ON a.HisseId = p.HisseId        -- canli fiyati olmayan hisse de gelsin diye LEFT
            LEFT JOIN vw_HisseDurum d ON d.HisseId = p.HisseId        -- son kapanis view'dan
            WHERE (@K IS NULL OR p.KullaniciId = @K)
            GROUP BY k.KullaniciAdi, h.HisseId, h.Sembol              -- kullanici + hisse basina tek satir
            HAVING SUM(CASE WHEN p.IslemTuru = N'ALIS' THEN p.Adet ELSE -p.Adet END) > 0   -- tamamen satilanlar gorunmesin
            ORDER BY k.KullaniciAdi, h.Sembol",
            r => new PortfoyOzet
            {
                KullaniciAdi = (string)r["KullaniciAdi"],
                HisseId = (int)r["HisseId"],
                Sembol = (string)r["Sembol"],
                NetAdet = (int)r["NetAdet"],
                OrtalamaMaliyet = r.DecimalYaDaNull("OrtalamaMaliyet"),
                GuncelFiyat = r.DecimalYaDaNull("GuncelFiyat"),
            },
            P("@K", kullaniciId));

        // bir kullanicinin elindeki adet (satis formunda "en fazla su kadar satabilirsin" icin)
        public int EldekiAdet(int kullaniciId, int hisseId) => Convert.ToInt32(_db.Deger(@"
            SELECT ISNULL(SUM(CASE WHEN IslemTuru = N'ALIS' THEN Adet ELSE -Adet END), 0)
            FROM PortfoyIslem WHERE KullaniciId = @K AND HisseId = @H",
            P("@K", kullaniciId), P("@H", hisseId)));

        // hissenin guncel fiyati: once AnlikFiyat, yoksa FiyatGecmisi'ndeki son kapanis
        public decimal? SonFiyat(int hisseId)
        {
            var sonuc = _db.Deger(@"
                SELECT COALESCE(
                    (SELECT SonFiyat FROM AnlikFiyat WHERE HisseId = @H),                               -- 1. tercih
                    (SELECT TOP 1 Kapanis FROM FiyatGecmisi WHERE HisseId = @H ORDER BY Tarih DESC))",  // 2. tercih
                P("@H", hisseId));
            return sonuc is null ? null : Convert.ToDecimal(sonuc);
        }

        // ---------------------------------------------------------------
        // yazma islemleri (hepsi transaction icinde); hata yoksa null, varsa mesaj donuyor
        // ---------------------------------------------------------------

        public string? Ekle(PortfoyIslem yeni) => Transactionla((b, t) =>
        {
            Calistir(b, t, @"INSERT INTO PortfoyIslem (KullaniciId, HisseId, IslemTuru, Adet, Fiyat)
                             VALUES (@K, @H, @Tur, @Adet, @Fiyat)",                        // IslemZamani DEFAULT GETDATE()
                P("@K", yeni.KullaniciId), P("@H", yeni.HisseId), P("@Tur", yeni.IslemTuru),
                P("@Adet", yeni.Adet), P("@Fiyat", yeni.Fiyat));
            BakiyeEtkisi(b, t, yeni, +1);                                                  // parayi dus / ekle
            EldekiAdetKontrol(b, t, yeni.KullaniciId, yeni.HisseId);                       // eksiye dustu mu?
        });

        public string? Guncelle(PortfoyIslem eski, PortfoyIslem yeni) => Transactionla((b, t) =>
        {
            BakiyeEtkisi(b, t, eski, -1);                                                  // once eski islemin etkisini geri al
            Calistir(b, t, @"UPDATE PortfoyIslem
                             SET KullaniciId = @K, HisseId = @H, IslemTuru = @Tur, Adet = @Adet, Fiyat = @Fiyat
                             WHERE IslemId = @Id",
                P("@K", yeni.KullaniciId), P("@H", yeni.HisseId), P("@Tur", yeni.IslemTuru),
                P("@Adet", yeni.Adet), P("@Fiyat", yeni.Fiyat), P("@Id", eski.IslemId));
            BakiyeEtkisi(b, t, yeni, +1);                                                  // sonra yeni halini uygula
            EldekiAdetKontrol(b, t, eski.KullaniciId, eski.HisseId);                       // eski hisse/kullanici eksiye dustu mu
            EldekiAdetKontrol(b, t, yeni.KullaniciId, yeni.HisseId);                       // yeni hisse/kullanici eksiye dustu mu
        });

        public string? Sil(PortfoyIslem eski) => Transactionla((b, t) =>
        {
            BakiyeEtkisi(b, t, eski, -1);                                                  // bakiyeyi islemden onceki haline dondur
            Calistir(b, t, "DELETE FROM PortfoyIslem WHERE IslemId = @Id", P("@Id", eski.IslemId));
            EldekiAdetKontrol(b, t, eski.KullaniciId, eski.HisseId);                       // bir alisi silmek eldekini eksiye dusurebilir
        });

        // ---------------------------------------------------------------
        // yardimcilar
        // ---------------------------------------------------------------

        // verilen islemleri tek transaction'da calistiriyor; hata olursa ROLLBACK edip mesaj donduruyor
        private string? Transactionla(Action<SqlConnection, SqlTransaction> islemler)
        {
            using var baglanti = _db.BaglantiAc();                    // baglantiyi ac
            using var transaction = baglanti.BeginTransaction();      // BEGIN TRANSACTION
            try
            {
                islemler(baglanti, transaction);                      // tum adimlari calistir
                transaction.Commit();                                 // hepsi basariliysa COMMIT
                return null;                                          // null = hata yok
            }
            catch (IslemHatasi ex)                                    // bizim kontrolumuz (eksi adet)
            {
                transaction.Rollback();                               // ROLLBACK: hicbir degisiklik kalmasin
                return ex.Message;
            }
            catch (SqlException ex)                                   // veritabani kisiti hatalari
            {
                transaction.Rollback();
                return ex.Message.Contains("CK_Kullanici_Bakiye")     // bakiye kisiti mi patladi?
                    ? "Bakiye yetersiz: bu alım için yeterli para yok."
                    : HataMesaji(ex);
            }
        }

        // transaction icinde tek komut calistiran kisa yol
        private static int Calistir(SqlConnection b, SqlTransaction t, string sql, params SqlParameter[] p)
        {
            using var komut = new SqlCommand(sql, b, t);              // komutu ayni transaction'a bagliyorum
            komut.Parameters.AddRange(p);
            return komut.ExecuteNonQuery();
        }

        // ALIS bakiyeden duser, SATIS bakiyeye eklenir. yon = -1 ise etkiyi geri aliyorum
        private static void BakiyeEtkisi(SqlConnection b, SqlTransaction t, PortfoyIslem i, int yon)
        {
            decimal etki = (i.IslemTuru == "ALIS" ? -1 : 1) * i.Adet * i.Fiyat * yon;     // or. 100 lot x 300 TL alis = -30.000
            Calistir(b, t, "UPDATE Kullanici SET Bakiye = Bakiye + @Etki WHERE KullaniciId = @K",
                P("@Etki", etki), P("@K", i.KullaniciId));             // bakiye eksiye duserse CHECK kisiti hata verir
        }

        // kullanicinin elindekinden fazla hisse satilmasin
        private static void EldekiAdetKontrol(SqlConnection b, SqlTransaction t, int kullaniciId, int hisseId)
        {
            using var komut = new SqlCommand(@"
                SELECT ISNULL(SUM(CASE WHEN IslemTuru = N'ALIS' THEN Adet ELSE -Adet END), 0)
                FROM PortfoyIslem WHERE KullaniciId = @K AND HisseId = @H", b, t);
            komut.Parameters.AddRange([P("@K", kullaniciId), P("@H", hisseId)]);
            int net = Convert.ToInt32(komut.ExecuteScalar());          // alislar - satislar
            if (net < 0)                                               // elde olandan fazla satilmis
                throw new IslemHatasi($"Elde yeterli hisse yok: bu işlemle net adet {net} oluyor.");
        }

        // SqlDataReader satirini PortfoyIslem nesnesine ceviriyor
        private static PortfoyIslem IslemOku(SqlDataReader r) => new()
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
        };
    }
}
