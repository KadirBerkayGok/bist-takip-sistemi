Web dosyaları

ASP.NET Core MVC (.NET 10). Veritabanı erişimi sadece `Microsoft.Data.SqlClient` ile, Entity Framework yok.
Tüm SQL'ler controller'larda elle yazılmış, parametreli `SqlCommand` ile çalışıyor.

## çalıştırma

1. `sql` klasöründeki dosyalar sırayla çalıştırılmış olmalı (bkz. `sql/README.md`).
2. Bağlantı cümlesi: `BistWeb/appsettings.json` → `ConnectionStrings:Bist`
   (varsayılan `localhost\SQLEXPRESS`, Windows kimlik doğrulaması).
3. Visual Studio'da `BistWeb/BistWeb.slnx` açılıp F5, ya da:

```
cd web/BistWeb/BistWeb
dotnet run
```

Tarayıcıda http://localhost:5229

Canlı fiyat sayfasının dolması için ayrı bir terminalde: `python veri/canli_fiyat.py`

## sayfalar

| sayfa | ne yapıyor |
|---|---|
| Ana sayfa | özet sayılar, son sinyaller, `IslemLog` |
| Canlı Fiyatlar | `AnlikFiyat` tablosu, 30 sn'de bir kendini yeniliyor |
| Sinyaller | `vw_HisseDurum`; "Veriyi Güncelle" butonu `sp_GunlukYukleme`'yi çalıştırıyor |
| Sinyal detay | kapanış + SMA20 + SMA50 grafiği (SVG, internetsiz çalışır), sinyal geçmişi |
| Portföy | alım/satım CRUD; bakiye ve eldeki adet kontrolü tek transaction içinde |
| İzleme Listesi, Hisseler, Sektörler, Kullanıcılar | ekle / listele / güncelle / sil |

## dosya yapısı

- `Veri/Veritabani.cs`: bağlantı açma ve `SqlCommand` çalıştırma yardımcısı
- `Controllers/`: her tablo için bir controller, SQL'ler burada
- `Models/Tablolar.cs`: tabloların C# karşılıkları ve form doğrulama kuralları
- `Views/`: Razor sayfaları
