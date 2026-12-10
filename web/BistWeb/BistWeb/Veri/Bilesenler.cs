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
            var musteriler = new List<Kullanici>();
            try
            {
                musteriler = _db.Listele(
                    "SELECT KullaniciId, KullaniciAdi, Bakiye FROM Kullanici ORDER BY KullaniciAdi",   // musteri acilir listesi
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
}
