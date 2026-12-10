using BistWeb.Models;
using Microsoft.AspNetCore.Mvc;
using static BistWeb.Veri.Veritabani;

namespace BistWeb.Veri
{
    // ---------------------------------------------------------------------
    // view component'ler: her sayfanin ustunde (layout'ta) gorunen kucuk parcalar.
    // kendi verilerini kendileri okuyorlar, boylece her controller'da tekrar yazmiyorum.
    // ---------------------------------------------------------------------

    // sag ustteki "Yonetici / Musteri" anahtari ve musteri secimi
    public class ModSeciciViewComponent : ViewComponent
    {
        private readonly Veritabani _db;
        public ModSeciciViewComponent(Veritabani db) => _db = db;

        public IViewComponentResult Invoke()
        {
            if (!Oturum.YoneticiMi(HttpContext)) return Content("");          // anahtar sadece yoneticiye gorunur
            var musteriler = new List<Kullanici>();
            try
            {
                musteriler = _db.Listele(
                    "SELECT KullaniciId, KullaniciAdi, Bakiye FROM Kullanici WHERE Rol = N'MUSTERI' ORDER BY KullaniciAdi",   // musteri acilir listesi
                    r => new Kullanici
                    {
                        KullaniciId = (int)r["KullaniciId"],
                        KullaniciAdi = (string)r["KullaniciAdi"],
                        Bakiye = (decimal)r["Bakiye"],
                    });
            }
            catch (Microsoft.Data.SqlClient.SqlException) { }                 // veritabani kapaliysa menu bos kalsin, sayfa cokmesin

            ViewBag.MusteriModu = Oturum.MusteriModu(HttpContext);
            ViewBag.MusteriId = Oturum.MusteriId(HttpContext);
            return View(musteriler);                                          // Views/Shared/Components/ModSecici/Default.cshtml
        }
    }

    // navbar'in altinda sagdan sola kayan fiyat seridi
    public class KayanSeritViewComponent : ViewComponent
    {
        private readonly PiyasaSorgulari _piyasa;
        public KayanSeritViewComponent(PiyasaSorgulari piyasa) => _piyasa = piyasa;

        public IViewComponentResult Invoke()
        {
            try { return View(_piyasa.CanliFiyatlar()); }                     // Views/Shared/Components/KayanSerit/Default.cshtml
            catch (Microsoft.Data.SqlClient.SqlException) { return Content(""); }
        }
    }

    // musteri gorunumunde sag ustteki zil: okunmamis bildirim sayisi (12_alarm.sql -> Bildirim tablosu)
    public class BildirimZiliViewComponent : ViewComponent
    {
        private readonly Veritabani _db;
        public BildirimZiliViewComponent(Veritabani db) => _db = db;

        public IViewComponentResult Invoke()
        {
            if (Oturum.MusteriId(HttpContext) is not int id) return Content("");
            int sayi = 0;
            try
            {
                sayi = Convert.ToInt32(_db.Deger(
                    "SELECT COUNT(*) FROM Bildirim WHERE KullaniciId = @K AND Okundu = 0",   // IX_Bildirim_Kullanici indeksi
                    P("@K", id)));
            }
            catch (Microsoft.Data.SqlClient.SqlException) { }
            return View(sayi);                                                // Views/Shared/Components/BildirimZili/Default.cshtml
        }
    }
}
