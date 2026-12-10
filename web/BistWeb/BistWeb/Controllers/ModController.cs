using BistWeb.Veri;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BistWeb.Controllers
{
    // sag ustteki "Yonetici / Musteri gorunumu" anahtari buraya POST ediyor.
    // sadece YONETICI rolu kullanabilir: musteriler baska musterinin hesabina gecemesin
    [Authorize(Roles = Oturum.Yonetici)]
    public class ModController : Controller
    {
        private readonly Veritabani _db;
        public ModController(Veritabani db) => _db = db;

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Degistir(string mod, int? kullaniciId)
        {
            var secenek = new CookieOptions
            {
                Expires = DateTimeOffset.Now.AddDays(30),                     // 30 gun hatirlansin
                HttpOnly = true,                                              // javascript cerezi okuyamasin
                SameSite = SameSiteMode.Lax,
                IsEssential = true,
            };

            if (mod == "musteri")
            {
                // musteri secilmediyse (ilk gecis) ilk kullaniciyi aliyorum
                kullaniciId ??= _db.Deger("SELECT TOP 1 KullaniciId FROM Kullanici WHERE Rol = N'MUSTERI' ORDER BY KullaniciAdi") as int?;
                if (kullaniciId is null)                                      // hic kullanici yoksa musteri modu anlamsiz
                {
                    TempData["Hata"] = "Müşteri modu için önce en az bir kullanıcı ekleyin.";
                    return RedirectToAction("Index", "Kullanici");
                }

                Response.Cookies.Append(Oturum.ModCerezi, "musteri", secenek);                    // modu kaydet
                Response.Cookies.Append(Oturum.MusteriCerezi, kullaniciId.Value.ToString(), secenek);   // hangi musteri
                return RedirectToAction("Index", "Musteri");                                       // musteri paneline git
            }

            Response.Cookies.Append(Oturum.ModCerezi, "yonetici", secenek);   // yonetici moduna don
            return RedirectToAction("Index", "Home");
        }
    }
}
