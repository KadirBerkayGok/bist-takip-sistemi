using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace BistWeb.Veri
{
    // ---------------------------------------------------------------------
    // yonetici / musteri modu
    // gercek bir giris (login) sistemi yok; test icin sag ustten mod seciliyor.
    // secilen mod ve musteri, tarayicida cerez (cookie) olarak tutuluyor.
    // ---------------------------------------------------------------------
    public static class Oturum
    {
        public const string ModCerezi = "bist_mod";            // "yonetici" veya "musteri" yaziyor
        public const string MusteriCerezi = "bist_musteri";    // musteri modunda hangi kullanici oldugumuz (KullaniciId)

        // cerezde "musteri" yaziyorsa musteri modundayiz, yoksa varsayilan yonetici
        public static bool MusteriModu(HttpContext c) => c.Request.Cookies[ModCerezi] == "musteri";

        // musteri modunda secili kullanicinin id'si; cerez yoksa ya da bozuksa null
        public static int? MusteriId(HttpContext c) =>
            int.TryParse(c.Request.Cookies[MusteriCerezi], out var id) ? id : null;
    }

    // ---------------------------------------------------------------------
    // [YoneticiGerekli] yazilan controller / action'lara musteri modunda girilemez
    // musteri bu sayfalara gelirse kendi paneline yonlendiriliyor
    // ---------------------------------------------------------------------
    public class YoneticiGerekliAttribute : ActionFilterAttribute
    {
        public override void OnActionExecuting(ActionExecutingContext context)
        {
            if (!Oturum.MusteriModu(context.HttpContext)) return;          // yoneticiyse hicbir sey yapma, sayfa acilsin

            if (context.Controller is Controller controller)                // mesaji bir sonraki sayfada gostermek icin TempData
                controller.TempData["Hata"] = "Bu sayfa sadece yönetici modunda açılır. Sağ üstten yönetici moduna geçebilirsiniz.";

            context.Result = new RedirectToActionResult("Index", "Musteri", null);   // action'i calistirmadan musteri paneline gonder
        }
    }
}
