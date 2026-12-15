using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace BistWeb.Models
{
    // =====================================================================
    // veritabanindaki tablolarin c# karsiliklari (EF yok, sadece duz siniflar).
    // [Required], [Range] gibi etiketler formdan gelen veriyi kontrol ediyor;
    // kural bozulursa sayfada kirmizi hata mesaji cikiyor, veritabanina gidilmiyor.
    // =====================================================================

    // Sektor tablosu
    public class Sektor
    {
        public int SektorId { get; set; }                                   // PK, IDENTITY

        [Required(ErrorMessage = "Sektör adı zorunlu.")]                     // bos birakilamaz (NOT NULL)
        [StringLength(50, ErrorMessage = "En fazla 50 karakter.")]          // NVARCHAR(50)
        [Display(Name = "Sektör adı")]                                      // formdaki etiket
        public string SektorAdi { get; set; } = "";

        public int HisseSayisi { get; set; }                                // listede gostermek icin (tabloda yok, COUNT ile geliyor)
    }

    // Hisse tablosu
    public class Hisse
    {
        public int HisseId { get; set; }                                    // PK

        [Required(ErrorMessage = "Sembol zorunlu.")]
        [StringLength(10, ErrorMessage = "En fazla 10 karakter.")]          // NVARCHAR(10)
        [RegularExpression(@"^[A-Za-z0-9]+$", ErrorMessage = "Sadece harf ve rakam (örn. THYAO).")]   // bosluk / ozel karakter yok
        public string Sembol { get; set; } = "";

        [Required(ErrorMessage = "Şirket adı zorunlu.")]
        [StringLength(100, ErrorMessage = "En fazla 100 karakter.")]
        [Display(Name = "Şirket adı")]
        public string SirketAdi { get; set; } = "";

        [Range(1, int.MaxValue, ErrorMessage = "Sektör seçin.")]            // 0 = "Seçin…" secenegi
        [Display(Name = "Sektör")]
        public int SektorId { get; set; }                                   // FK -> Sektor

        public string? SektorAdi { get; set; }                              // JOIN ile gelen bilgi
        public int FiyatSayisi { get; set; }                                // alt sorgu ile gelen fiyat kaydi sayisi
    }

    // Kullanici tablosu
    public class Kullanici
    {
        public int KullaniciId { get; set; }

        [Required(ErrorMessage = "Kullanıcı adı zorunlu.")]
        [StringLength(50, ErrorMessage = "En fazla 50 karakter.")]
        [Display(Name = "Kullanıcı adı")]
        public string KullaniciAdi { get; set; } = "";

        [Required(ErrorMessage = "E-posta zorunlu.")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta girin.")]         // @ ve alan adi kontrolu
        [StringLength(100)]
        [Display(Name = "E-posta")]
        public string Eposta { get; set; } = "";

        [Range(typeof(decimal), "0", "999999999999", ErrorMessage = "Bakiye 0 veya daha büyük olmalı.")]   // CHECK (Bakiye >= 0) ile ayni kural
        public decimal Bakiye { get; set; } = 100000;                       // DEFAULT 100000 ile ayni

        [Display(Name = "Kayıt tarihi")]
        public DateTime KayitTarihi { get; set; }

        [RegularExpression("YONETICI|MUSTERI", ErrorMessage = "Rol YONETICI veya MUSTERI olmalı.")]   // CK_Kullanici_Rol ile ayni
        public string Rol { get; set; } = "MUSTERI";

        // tabloda YOK: sadece formdan gelir, sp_SifreBelirle ile hash'lenip kaydedilir
        [StringLength(100, MinimumLength = 4, ErrorMessage = "Şifre en az 4 karakter olmalı.")]
        [DataType(DataType.Password)]
        [Display(Name = "Şifre")]
        public string? Sifre { get; set; }
    }

    // IzlemeListesi tablosu (kullanici <-> hisse, birlesik anahtar)
    public class IzlemeKaydi
    {
        [Range(1, int.MaxValue, ErrorMessage = "Kullanıcı seçin.")]
        [Display(Name = "Kullanıcı")]
        public int KullaniciId { get; set; }                                // birlesik PK'nin 1. parcasi

        [Range(1, int.MaxValue, ErrorMessage = "Hisse seçin.")]
        [Display(Name = "Hisse")]
        public int HisseId { get; set; }                                    // birlesik PK'nin 2. parcasi

        public int EskiHisseId { get; set; }                                // duzenlemede hangi satiri degistirecegimizi bilmek icin

        public DateTime EklenmeTarihi { get; set; }
        public string? KullaniciAdi { get; set; }
        public string? Sembol { get; set; }
        public string? SirketAdi { get; set; }
        public decimal? SonFiyat { get; set; }
        public decimal? DegisimYuzde { get; set; }
        public string? SonSinyal { get; set; }
        public DateTime? SonSinyalTarihi { get; set; }
        public string? Trend { get; set; }
    }

    // PortfoyIslem tablosu
    public class PortfoyIslem
    {
        public int IslemId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Kullanıcı seçin.")]
        [Display(Name = "Kullanıcı")]
        public int KullaniciId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Hisse seçin.")]
        [Display(Name = "Hisse")]
        public int HisseId { get; set; }

        [Required]
        [RegularExpression("^(ALIS|SATIS)$", ErrorMessage = "ALIS veya SATIS olmalı.")]   // CHECK (IslemTuru IN ('ALIS','SATIS'))
        [Display(Name = "İşlem türü")]
        public string IslemTuru { get; set; } = "ALIS";

        [Range(1, int.MaxValue, ErrorMessage = "Adet en az 1 olmalı.")]     // CHECK (Adet > 0)
        public int Adet { get; set; } = 1;

        [Range(typeof(decimal), "0.0001", "99999999", ErrorMessage = "Fiyat 0'dan büyük olmalı.")]   // CHECK (Fiyat > 0)
        public decimal Fiyat { get; set; }

        [Display(Name = "İşlem zamanı")]
        public DateTime IslemZamani { get; set; }

        public string? KullaniciAdi { get; set; }
        public string? Sembol { get; set; }
        public decimal Tutar => Adet * Fiyat;                               // hesaplanan alan (tabloda yok)
    }

    // portfoy ozeti satiri (GROUP BY sonucu)
    public class PortfoyOzet
    {
        public string KullaniciAdi { get; set; } = "";
        public int HisseId { get; set; }
        public string Sembol { get; set; } = "";
        public int NetAdet { get; set; }                                    // alislar - satislar
        public decimal? OrtalamaMaliyet { get; set; }                       // ortalama alis fiyati
        public decimal? GuncelFiyat { get; set; }
        public decimal? Maliyet => OrtalamaMaliyet * NetAdet;               // eldeki hisselerin maliyeti
        public decimal? GuncelDeger => GuncelFiyat * NetAdet;               // bugun satsa eline gececek
        public decimal? KarZarar => GuncelDeger - Maliyet;                  // fark
        public decimal? KarZararYuzde => Maliyet is null or 0 ? null : KarZarar * 100 / Maliyet;
    }

    // canli fiyat satiri (AnlikFiyat + Hisse + Sektor)
    public class AnlikFiyatSatiri
    {
        public int HisseId { get; set; }
        public string Sembol { get; set; } = "";
        public string SirketAdi { get; set; } = "";
        public string SektorAdi { get; set; } = "";
        public decimal SonFiyat { get; set; }
        public decimal? OncekiKapanis { get; set; }
        public decimal? DegisimYuzde { get; set; }                          // sorguda hesaplaniyor
        public DateTime GuncellemeZamani { get; set; }
        public string? SonSinyal { get; set; }
        public List<decimal> SonKapanislar { get; set; } = new();           // kucuk grafik (sparkline) icin son 30 kapanis
    }

    // canli fiyat sayfasinin tamami
    public class CanliFiyatSayfa
    {
        public List<AnlikFiyatSatiri> Satirlar { get; set; } = new();
        public HashSet<int> Izlenenler { get; set; } = new();               // musterinin izledigi hisseler (yildiz dolu gorunsun)
        public bool MusteriModu { get; set; }
        public DateTime? SonVeriZamani => Satirlar.Count == 0 ? null : Satirlar.Max(s => s.GuncellemeZamani);
        public int Yukselen => Satirlar.Count(s => s.DegisimYuzde > 0);
        public int Dusen => Satirlar.Count(s => s.DegisimYuzde < 0);
        public int Sabit => Satirlar.Count - Yukselen - Dusen;
    }

    // vw_HisseDurum view'inin satiri
    public class HisseDurum
    {
        public int HisseId { get; set; }
        public string Sembol { get; set; } = "";
        public string SirketAdi { get; set; } = "";
        public string SektorAdi { get; set; } = "";
        public DateTime? SonTarih { get; set; }
        public decimal? SonKapanis { get; set; }
        public decimal? SMA20 { get; set; }
        public decimal? SMA50 { get; set; }
        public string Trend { get; set; } = "";                             // YUKARI / ASAGI / VERI AZ
        public string? SonSinyal { get; set; }
        public DateTime? SonSinyalTarihi { get; set; }
    }

    public class SinyalSatiri
    {
        public int HisseId { get; set; }
        public string Sembol { get; set; } = "";
        public DateTime Tarih { get; set; }
        public string SinyalTuru { get; set; } = "";
        public decimal? Kapanis { get; set; }
    }

    // grafik noktasi (FiyatGecmisi + teknik gostergeler + Sinyal)
    public class GrafikNoktasi
    {
        public DateTime Tarih { get; set; }
        public decimal? Acilis { get; set; }
        public decimal? Yuksek { get; set; }
        public decimal? Dusuk { get; set; }
        public decimal Kapanis { get; set; }
        public long? Hacim { get; set; }
        public decimal? SMA20 { get; set; }
        public decimal? SMA50 { get; set; }
        public string? Sinyal { get; set; }
        public decimal? BollingerUst { get; set; }                          // vw_GelismisGosterge
        public decimal? BollingerAlt { get; set; }
    }

    // sinyal detay sayfasi
    public class HisseDetay
    {
        public HisseDurum Durum { get; set; } = new();
        public List<GrafikNoktasi> Noktalar { get; set; } = new();
        public List<SinyalSatiri> Sinyaller { get; set; } = new();
        public List<HisseDurum> PiyasaListesi { get; set; } = new();         // sag terminal panelindeki hisseler
        public List<AnlikFiyatSatiri> CanliPiyasa { get; set; } = new();     // varsa son fiyat ve gunluk degisim
        public AnlikFiyatSatiri? Canli { get; set; }                        // canli fiyat (varsa)
        public bool Izleniyor { get; set; }                                 // musteri bu hisseyi izliyor mu
        public int EldekiAdet { get; set; }                                 // musterinin elindeki adet
        public GelismisGosterge? Gosterge { get; set; }                     // RSI, Bollinger, getiriler, sektor sirasi
    }

    // detay sayfasindaki gelismis gostergeler (13_gostergeler.sql + 09_fonksiyon.sql)
    public class GelismisGosterge
    {
        public decimal? RSI14 { get; set; }
        public decimal? BollingerUst { get; set; }
        public decimal? BollingerOrta { get; set; }
        public decimal? BollingerAlt { get; set; }
        public decimal? Yuksek52H { get; set; }
        public decimal? Dusuk52H { get; set; }
        public decimal? Getiri1Ay { get; set; }                             // fn_HisseGetiri(@Id, 21)
        public decimal? Getiri3Ay { get; set; }
        public decimal? Getiri1Yil { get; set; }
        public int? SektorIciSira { get; set; }                             // vw_SektorSiralama
        public int? SektordekiHisse { get; set; }
        public int SinyalSayisi { get; set; }                               // vw_SinyalBasari
        public int BasariliSinyal { get; set; }
        public decimal? OrtSinyalGetiri { get; set; }
        public string RsiDurum => RSI14 is null ? "-" : RSI14 >= 70 ? "Aşırı alım" : RSI14 <= 30 ? "Aşırı satım" : "Normal";
    }

    // FiyatAlarm tablosu (12_alarm.sql)
    public class FiyatAlarm
    {
        public int AlarmId { get; set; }
        public int KullaniciId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Hisse seçin.")]
        [Display(Name = "Hisse")]
        public int HisseId { get; set; }

        [RegularExpression("ALTINDA|USTUNDE", ErrorMessage = "Koşul seçin.")]   // CK_FiyatAlarm_Kosul
        public string Kosul { get; set; } = "ALTINDA";

        [Range(typeof(decimal), "0.0001", "99999999", ErrorMessage = "Hedef fiyat 0'dan büyük olmalı.")]   // CK_FiyatAlarm_Hedef
        [Display(Name = "Hedef fiyat")]
        public decimal HedefFiyat { get; set; }

        public bool Aktif { get; set; } = true;
        public DateTime OlusturmaZamani { get; set; }
        public DateTime? TetiklenmeZamani { get; set; }
        public decimal? TetiklenenFiyat { get; set; }
        public string Sembol { get; set; } = "";                            // JOIN Hisse
        public decimal? GuncelFiyat { get; set; }                           // dbo.fn_GuncelFiyat
    }

    // Bildirim tablosu (12_alarm.sql)
    public class Bildirim
    {
        public int BildirimId { get; set; }
        public string Mesaj { get; set; } = "";
        public DateTime Zaman { get; set; }
        public bool Okundu { get; set; }
    }

    // raporlar sayfasi: rapor tanimi + sonucu
    public class RaporTanimi
    {
        public string Anahtar { get; set; } = "";                           // adres: /Rapor?r=anahtar
        public string Baslik { get; set; } = "";
        public string Aciklama { get; set; } = "";
        public string Kavramlar { get; set; } = "";                         // "GROUP BY, HAVING" gibi etiketler
        public string Sql { get; set; } = "";                               // ekranda gosterilen VE calistirilan sorgu
    }

    public class RaporSayfa
    {
        public List<RaporTanimi> Raporlar { get; set; } = new();
        public RaporTanimi Secili { get; set; } = new();
        public List<string> Kolonlar { get; set; } = new();
        public List<object?[]> Satirlar { get; set; } = new();
        public double SureMs { get; set; }                                  // sorgu kac ms surdu
        public string? Hata { get; set; }
    }

    // IslemLog satiri
    public class LogKaydi
    {
        public int LogId { get; set; }
        public DateTime Zaman { get; set; }
        public string Mesaj { get; set; } = "";
        public string? Hata { get; set; }                                   // NULL degilse bu bir hata kaydi
        public bool HataMi => Hata is not null;
    }

    // log sayfasi
    public class LogSayfa
    {
        public List<LogKaydi> Kayitlar { get; set; } = new();
        public string Tur { get; set; } = "hepsi";                          // hepsi / islem / hata
        public int ToplamSayi { get; set; }
        public int HataSayisi { get; set; }
    }

    // yonetici ana sayfasi
    public class AnaSayfaOzet
    {
        public int HisseSayisi { get; set; }
        public int FiyatSayisi { get; set; }
        public int SinyalSayisi { get; set; }
        public int KullaniciSayisi { get; set; }
        public int HataSayisi { get; set; }
        public DateTime? SonFiyatTarihi { get; set; }
        public DateTime? SonCanliGuncelleme { get; set; }
        public int Yukselen { get; set; }
        public int Dusen { get; set; }
        public decimal? OrtalamaDegisim { get; set; }
        public List<AnlikFiyatSatiri> EnCokYukselen { get; set; } = new();
        public List<AnlikFiyatSatiri> EnCokDusen { get; set; } = new();
        public List<SinyalSatiri> SonSinyaller { get; set; } = new();
        public List<LogKaydi> SonIslemler { get; set; } = new();            // hatasiz loglar
        public List<LogKaydi> SonHatalar { get; set; } = new();             // hatali loglar (ayri kutuda)
    }

    // musteri paneli
    public class MusteriPanel
    {
        public Kullanici Kullanici { get; set; } = new();
        public List<PortfoyOzet> Varliklar { get; set; } = new();
        public List<IzlemeKaydi> Izlenenler { get; set; } = new();
        public List<SinyalSatiri> IzlenenSinyaller { get; set; } = new();
        public List<PortfoyIslem> SonIslemler { get; set; } = new();
        public decimal PortfoyDegeri { get; set; }                         // dbo.fn_PortfoyDegeri ile SQL'de hesaplaniyor
        public List<Bildirim> OkunmamisBildirimler { get; set; } = new();
        public decimal ToplamKarZarar => Varliklar.Sum(v => v.KarZarar ?? 0);
        public decimal ToplamMaliyet => Varliklar.Sum(v => v.Maliyet ?? 0);
        public decimal? ToplamKarZararYuzde => ToplamMaliyet == 0 ? null : ToplamKarZarar * 100 / ToplamMaliyet;
        public int PozisyonSayisi => Varliklar.Count;
        public decimal ToplamVarlik => Kullanici.Bakiye + PortfoyDegeri;   // nakit + hisseler
    }

    // musteri alim / satim formu
    public class MusteriIslemFormu
    {
        public PortfoyIslem Islem { get; set; } = new();
        public decimal Bakiye { get; set; }
        public int EldekiAdet { get; set; }
        public string? Sembol { get; set; }
    }

    // form sayfalarindaki acilir listeler
    public class SecimListeleri
    {
        public List<SelectListItem> Kullanicilar { get; set; } = new();
        public List<SelectListItem> Hisseler { get; set; } = new();
        public List<SelectListItem> Sektorler { get; set; } = new();
    }
}
