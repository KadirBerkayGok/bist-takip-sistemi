using System.Security.Claims;
using BistWeb.Veri;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using static BistWeb.Veri.Veritabani;

namespace BistWeb.Controllers
{
    // giris / cikis. sifre kontrolu SQL'de yapiliyor (sp_KullaniciGiris, 14_giris.sql):
    // c# sifreyi hash'lemiyor, karsilastirmiyor; sadece prosedurun bir satir donup donmedigine bakiyor.
    [AllowAnonymous]                                                         // giris sayfasi icin giris gerekmez
    public class GirisController : Controller
    {
        private readonly Veritabani _db;
        public GirisController(Veritabani db) => _db = db;

        public IActionResult Index(string? returnUrl)
        {
            if (User.Identity?.IsAuthenticated == true) return AnaSayfa();   // zaten giris yaptiysa
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(string kullaniciAdi, string sifre, string? returnUrl)
        {
            ViewBag.ReturnUrl = returnUrl;
            ViewBag.KullaniciAdi = kullaniciAdi;
            if (string.IsNullOrWhiteSpace(kullaniciAdi) || string.IsNullOrEmpty(sifre))
            {
                ViewBag.Hata = "Kullanıcı adı ve şifre girin.";
                return View();
            }

            // EXEC sp_KullaniciGiris @KullaniciAdi, @Sifre  -> dogruysa 1 satir
            (int Id, string Ad, string Rol)? kullanici = null;
            using (var baglanti = _db.BaglantiAc())
            using (var komut = new SqlCommand("sp_KullaniciGiris", baglanti) { CommandType = System.Data.CommandType.StoredProcedure })
            {
                komut.Parameters.Add(P("@KullaniciAdi", kullaniciAdi.Trim()));
                komut.Parameters.Add(P("@Sifre", sifre));
                using var r = komut.ExecuteReader();
                if (r.Read())
                    kullanici = ((int)r["KullaniciId"], (string)r["KullaniciAdi"], (string)r["Rol"]);
            }

            if (kullanici is null)
            {
                ViewBag.Hata = "Kullanıcı adı veya şifre hatalı.";             // hangisinin yanlis oldugunu soylemiyorum
                return View();
            }

            // oturum bilgileri (claim): id, ad, rol. cerezin icinde sifreli tasiniyor
            var kimlik = new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, kullanici.Value.Id.ToString()),
                new Claim(ClaimTypes.Name, kullanici.Value.Ad),
                new Claim(ClaimTypes.Role, kullanici.Value.Rol),             // [Authorize(Roles = "YONETICI")] buna bakiyor
            ], CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(kimlik));

            Response.Cookies.Delete(Oturum.ModCerezi);                         // onceki yonetici test secimi kalmasin
            Response.Cookies.Delete(Oturum.MusteriCerezi);

            if (Url.IsLocalUrl(returnUrl)) return Redirect(returnUrl!);         // giristen once gitmek istedigi sayfa
            return kullanici.Value.Rol == Oturum.Yonetici
                ? RedirectToAction("Index", "Home")
                : RedirectToAction("Index", "Musteri");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Cikis()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);   // oturum cerezini sil
            Response.Cookies.Delete(Oturum.ModCerezi);
            Response.Cookies.Delete(Oturum.MusteriCerezi);
            return RedirectToAction(nameof(Index));
        }

        public IActionResult Yetkisiz() => View();

        private IActionResult AnaSayfa() => User.IsInRole(Oturum.Yonetici)
            ? RedirectToAction("Index", "Home")
            : RedirectToAction("Index", "Musteri");
    }
}
