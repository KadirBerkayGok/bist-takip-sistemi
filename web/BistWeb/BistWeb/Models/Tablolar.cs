using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace BistWeb.Models
{
    // veritabanindaki tablolarin c# karsiliklari (EF yok, sadece duz siniflar)

    public class Sektor
    {
        public int SektorId { get; set; }

        [Required(ErrorMessage = "Sektör adı zorunlu.")]
        [StringLength(50, ErrorMessage = "En fazla 50 karakter.")]
        [Display(Name = "Sektör adı")]
        public string SektorAdi { get; set; } = "";

        public int HisseSayisi { get; set; }   // listede gostermek icin (tabloda yok)
    }

    public class Hisse
    {
        public int HisseId { get; set; }

        [Required(ErrorMessage = "Sembol zorunlu.")]
        [StringLength(10, ErrorMessage = "En fazla 10 karakter.")]
        [RegularExpression(@"^[A-Za-z0-9]+$", ErrorMessage = "Sadece harf ve rakam (örn. THYAO).")]
        public string Sembol { get; set; } = "";

        [Required(ErrorMessage = "Şirket adı zorunlu.")]
        [StringLength(100, ErrorMessage = "En fazla 100 karakter.")]
        [Display(Name = "Şirket adı")]
        public string SirketAdi { get; set; } = "";

        [Range(1, int.MaxValue, ErrorMessage = "Sektör seçin.")]
        [Display(Name = "Sektör")]
        public int SektorId { get; set; }

        public string? SektorAdi { get; set; }
        public int FiyatSayisi { get; set; }
    }

    public class Kullanici
    {
        public int KullaniciId { get; set; }

        [Required(ErrorMessage = "Kullanıcı adı zorunlu.")]
        [StringLength(50, ErrorMessage = "En fazla 50 karakter.")]
        [Display(Name = "Kullanıcı adı")]
        public string KullaniciAdi { get; set; } = "";

        [Required(ErrorMessage = "E-posta zorunlu.")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta girin.")]
        [StringLength(100)]
        [Display(Name = "E-posta")]
        public string Eposta { get; set; } = "";

        [Range(typeof(decimal), "0", "999999999999", ErrorMessage = "Bakiye 0 veya daha büyük olmalı.")]
        public decimal Bakiye { get; set; } = 100000;

        [Display(Name = "Kayıt tarihi")]
        public DateTime KayitTarihi { get; set; }
    }

    public class IzlemeKaydi
    {
        [Range(1, int.MaxValue, ErrorMessage = "Kullanıcı seçin.")]
        [Display(Name = "Kullanıcı")]
        public int KullaniciId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Hisse seçin.")]
        [Display(Name = "Hisse")]
        public int HisseId { get; set; }

        // duzenlemede eski hisseyi tutuyorum (birlesik anahtarin bir parcasi degisiyor)
        public int EskiHisseId { get; set; }

        public DateTime EklenmeTarihi { get; set; }
        public string? KullaniciAdi { get; set; }
        public string? Sembol { get; set; }
        public string? SirketAdi { get; set; }
        public decimal? SonFiyat { get; set; }
        public string? SonSinyal { get; set; }
    }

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
        [RegularExpression("^(ALIS|SATIS)$", ErrorMessage = "ALIS veya SATIS olmalı.")]
        [Display(Name = "İşlem türü")]
        public string IslemTuru { get; set; } = "ALIS";

        [Range(1, int.MaxValue, ErrorMessage = "Adet en az 1 olmalı.")]
        public int Adet { get; set; } = 1;

        [Range(typeof(decimal), "0.0001", "99999999", ErrorMessage = "Fiyat 0'dan büyük olmalı.")]
        public decimal Fiyat { get; set; }

        [Display(Name = "İşlem zamanı")]
        public DateTime IslemZamani { get; set; }

        public string? KullaniciAdi { get; set; }
        public string? Sembol { get; set; }
        public decimal Tutar => Adet * Fiyat;
    }

    public class PortfoyOzet
    {
        public string KullaniciAdi { get; set; } = "";
        public string Sembol { get; set; } = "";
        public int NetAdet { get; set; }
        public decimal? OrtalamaMaliyet { get; set; }
        public decimal? GuncelFiyat { get; set; }
        public decimal? GuncelDeger => GuncelFiyat * NetAdet;
        public decimal? KarZarar => OrtalamaMaliyet is null || GuncelFiyat is null ? null : (GuncelFiyat - OrtalamaMaliyet) * NetAdet;
    }

    public class AnlikFiyatSatiri
    {
        public int HisseId { get; set; }
        public string Sembol { get; set; } = "";
        public string SirketAdi { get; set; } = "";
        public string SektorAdi { get; set; } = "";
        public decimal SonFiyat { get; set; }
        public decimal? OncekiKapanis { get; set; }
        public decimal? DegisimYuzde { get; set; }
        public DateTime GuncellemeZamani { get; set; }
    }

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
        public string Trend { get; set; } = "";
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

    public class GrafikNoktasi
    {
        public DateTime Tarih { get; set; }
        public decimal Kapanis { get; set; }
        public decimal? SMA20 { get; set; }
        public decimal? SMA50 { get; set; }
        public string? Sinyal { get; set; }
    }

    public class HisseDetay
    {
        public HisseDurum Durum { get; set; } = new();
        public List<GrafikNoktasi> Noktalar { get; set; } = new();
        public List<SinyalSatiri> Sinyaller { get; set; } = new();
    }

    public class AnaSayfaOzet
    {
        public int HisseSayisi { get; set; }
        public int FiyatSayisi { get; set; }
        public int SinyalSayisi { get; set; }
        public int KullaniciSayisi { get; set; }
        public DateTime? SonFiyatTarihi { get; set; }
        public DateTime? SonCanliGuncelleme { get; set; }
        public List<SinyalSatiri> SonSinyaller { get; set; } = new();
        public List<(DateTime Zaman, string Mesaj, string? Hata)> SonLoglar { get; set; } = new();
    }

    // form sayfalarindaki acilir listeler
    public class SecimListeleri
    {
        public List<SelectListItem> Kullanicilar { get; set; } = new();
        public List<SelectListItem> Hisseler { get; set; } = new();
        public List<SelectListItem> Sektorler { get; set; } = new();
    }
}
