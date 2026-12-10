using Microsoft.AspNetCore.Mvc.Rendering;

namespace BistWeb.Veri
{
    // formlardaki acilir listeleri (dropdown) dolduran sorgular
    public static class Secimler
    {
        // SelectListItem(gorunen yazi, gonderilen deger)
        public static List<SelectListItem> Sektorler(Veritabani db) =>
            db.Listele("SELECT SektorId, SektorAdi FROM Sektor ORDER BY SektorAdi",
                r => new SelectListItem(r.GetString(1), r.GetInt32(0).ToString()));   // kolon 1 = ad, kolon 0 = id

        public static List<SelectListItem> Hisseler(Veritabani db) =>
            db.Listele("SELECT HisseId, Sembol, SirketAdi FROM Hisse ORDER BY Sembol",
                r => new SelectListItem(r.GetString(1) + " - " + r.GetString(2), r.GetInt32(0).ToString()));   // "THYAO - Turk Hava Yollari"

        public static List<SelectListItem> Kullanicilar(Veritabani db) =>
            db.Listele("SELECT KullaniciId, KullaniciAdi FROM Kullanici WHERE Rol = N'MUSTERI' ORDER BY KullaniciAdi",   // yonetici hesabi portfoy/izleme listesine girmesin
                r => new SelectListItem(r.GetString(1), r.GetInt32(0).ToString()));
    }
}
