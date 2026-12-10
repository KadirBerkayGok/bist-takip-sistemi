using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace BistWeb.Veri
{
    // ---------------------------------------------------------------------
    // oturum bilgileri
    //   - herkes kullanici adi + sifre ile giris yapiyor (GirisController, sp_KullaniciGiris)
    //   - MUSTERI rolundeki kullanici her zaman musteri gorunumundedir, sadece kendini gorur
    //   - YONETICI test icin sag ustten "musteri gibi gez" moduna gecebilir;
    //     bu secim cerezde (bist_mod / bist_musteri) tutuluyor
    // ---------------------------------------------------------------------
    public static class Oturum
    {
        public const string Yonetici = "YONETICI";              // Kullanici.Rol degerleri
        public const string Musteri = "MUSTERI";

        public const string ModCerezi = "bist_mod";             // yonetici icin: "yonetici" veya "musteri"
        public const string MusteriCerezi = "bist_musteri";     // yonetici musteri gibi gezerken hangi musteri

        public static bool YoneticiMi(HttpContext c) => c.User.IsInRole(Yonetici);

        // giris yapan kullanicinin kendi id'si (claim'den)
        public static int? KullaniciId(HttpContext c) =>
            int.TryParse(c.User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

        // musteri gorunumunde miyiz: musteri her zaman, yonetici ise cerezde "musteri" seciliyse
        public static bool MusteriModu(HttpContext c) =>
            c.User.IsInRole(Musteri) || (YoneticiMi(c) && c.Request.Cookies[ModCerezi] == "musteri");

        // musteri gorunumunde hangi kullanicinin verisi gosterilecek
        public static int? MusteriId(HttpContext c)
        {
            if (c.User.IsInRole(Musteri)) return KullaniciId(c);                    // musteri: SADECE kendisi (cereze bakilmaz)
            if (YoneticiMi(c) && int.TryParse(c.Request.Cookies[MusteriCerezi], out var id)) return id;   // yonetici: secilen
            return null;
        }
    }

    // ---------------------------------------------------------------------
    // [YoneticiGerekli] yazilan controller / action'lara musteri gorunumunde girilemez
    // (musteri rolu de, musteri gibi gezen yonetici de kendi paneline yonlendiriliyor)
    // ---------------------------------------------------------------------
    public class YoneticiGerekliAttribute : ActionFilterAttribute
    {
        public override void OnActionExecuting(ActionExecutingContext context)
        {
            if (!Oturum.MusteriModu(context.HttpContext)) return;          // yonetici gorunumu: sayfa acilsin

            if (context.Controller is Controller controller)
                controller.TempData["Hata"] = Oturum.YoneticiMi(context.HttpContext)
                    ? "Bu sayfa yönetici görünümünde açılır. Sağ üstten yönetici görünümüne dönebilirsiniz."
                    : "Bu sayfaya erişim yetkiniz yok.";

            context.Result = new RedirectToActionResult("Index", "Musteri", null);   // action'i calistirmadan musteri paneline gonder
        }
    }
}
