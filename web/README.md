# Web uygulaması

Web klasöründe iki ayrı ASP.NET Core MVC (.NET 10) çalışma alanı bulunur:

- `BistWeb/`: README'de gösterilen, müşteri/yönetici rolleri ve işlem terminali tamamlanmış ana uygulama
- `BistAnalytics/`: uzak `main` dalından gelen veri servisi ve REST API odaklı çalışma alanı

- Kurulum: [../docs/KURULUM.md](../docs/KURULUM.md)
- Mimari: [../docs/MIMARI.md](../docs/MIMARI.md)
- Proje özeti: [../README.md](../README.md)

Ana uygulamayı çalıştırma:

```bash
cd BistWeb/BistWeb
dotnet restore
dotnet build
dotnet run
```

Veri erişimi Entity Framework kullanmadan `Microsoft.Data.SqlClient` ve parametreli komutlarla yapılır.
