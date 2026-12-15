using System.Globalization;
using BistWeb.Veri;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc.Authorization;

// formdan gelen ondalik sayilar tarayicidan "305.5" seklinde geliyor;
// windows turkce oldugunda nokta binlik ayraci sayilip 3055 okunmasin diye
// sunucu tarafinda invariant kultur kullaniyorum (ekranda gosterim Bicim sinifiyla turkce)
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.AddFilter("System.Net.Http.HttpClient.PiyasaAkisi", LogLevel.Warning);

// tum sayfalar varsayilan olarak giris ister (AuthorizeFilter); sadece [AllowAnonymous] olanlar acik
builder.Services.AddControllersWithViews(o => o.Filters.Add(new AuthorizeFilter()));

// cerez tabanli oturum: giris yapinca tarayiciya sifreli bir cerez yaziliyor
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.LoginPath = "/Giris";                     // giris yapmamis kullanici buraya yonlendirilir
        o.LogoutPath = "/Giris/Cikis";
        o.AccessDeniedPath = "/Giris/Yetkisiz";     // rolu yetmeyen kullanici buraya
        o.ExpireTimeSpan = TimeSpan.FromHours(8);   // 8 saat sonra tekrar giris
        o.SlidingExpiration = true;                 // aktif kullaniyorsa sure uzasin
        o.Cookie.Name = "bist_oturum";
        o.Cookie.HttpOnly = true;                   // javascript okuyamasin
    });

builder.Services.AddHttpContextAccessor();            // Veritabani sinifi "kim giris yapti" bilgisini buradan aliyor
builder.Services.AddSingleton<Veritabani>();        // baglanti yardimcisi (EF yok)
builder.Services.AddSingleton<PortfoyServisi>();    // alim / satim islemleri (yonetici + musteri ortak)
builder.Services.AddSingleton<PiyasaSorgulari>();   // canli fiyat ve izleme sorgulari (birden fazla sayfa kullaniyor)
builder.Services.AddHttpClient("PiyasaAkisi", istemci =>
{
    istemci.Timeout = TimeSpan.FromSeconds(8);
    istemci.DefaultRequestHeaders.UserAgent.ParseAdd("BistTakip/1.0");
});
builder.Services.AddHostedService<PiyasaVeriAkisi>(); // toplu fiyat akisini saniyede bir guvenli veritabanina yazar

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();                             // cerezden kullaniciyi oku (UseAuthorization'dan ONCE olmali)
app.UseAuthorization();                              // [Authorize] / rol kontrolu

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
