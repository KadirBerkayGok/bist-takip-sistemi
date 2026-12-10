using System.Globalization;
using BistWeb.Veri;

// formdan gelen ondalik sayilar tarayicidan "305.5" seklinde geliyor;
// windows turkce oldugunda nokta binlik ayraci sayilip 3055 okunmasin diye
// sunucu tarafinda invariant kultur kullaniyorum (ekranda gosterim Bicim sinifiyla turkce)
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddSingleton<Veritabani>();        // baglanti yardimcisi (EF yok)
builder.Services.AddSingleton<PortfoyServisi>();    // alim / satim transaction'lari (yonetici + musteri ortak)
builder.Services.AddSingleton<PiyasaSorgulari>();   // canli fiyat ve izleme sorgulari (birden fazla sayfa kullaniyor)

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
