using BistWeb.Models;
using BistWeb.Veri;
using Microsoft.AspNetCore.Mvc;

namespace BistWeb.Controllers
{
    // AnlikFiyat tablosunu gosteren sayfa (yonetici ve musteri ikisi de gorur).
    // tablo veri/canli_fiyat.py ile doluyor; sayfa her 30 saniyede tabloyu (Tablo action'i) yeniden cekiyor.
    public class CanliFiyatController : Controller
    {
        private readonly PiyasaSorgulari _piyasa;
        public CanliFiyatController(PiyasaSorgulari piyasa) => _piyasa = piyasa;

        public IActionResult Index() => View(SayfaHazirla());                 // ilk acilista tum sayfa

        public IActionResult Tablo() => PartialView("_Tablo", SayfaHazirla()); // 30 sn'de bir sadece tablo

        // sektor isi haritasi: hisseler sektorlere gore kutu kutu, gunluk degisime gore renkli
        public IActionResult IsiHaritasi() => View(SayfaHazirla());

        private CanliFiyatSayfa SayfaHazirla()
        {
            var sayfa = new CanliFiyatSayfa
            {
                Satirlar = _piyasa.CanliFiyatlar(sparklineIle: true),         // son 30 gunluk mini grafikle
                MusteriModu = Oturum.MusteriModu(HttpContext),
            };
            if (sayfa.MusteriModu && Oturum.MusteriId(HttpContext) is int id)
                sayfa.Izlenenler = _piyasa.Izlenenler(id);                    // yildizlar dolu / bos gorunsun
            return sayfa;
        }
    }
}
