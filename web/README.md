# Web uygulaması

ASP.NET Core MVC (.NET 10) uygulaması `BistWeb/BistWeb.slnx` çözümündedir.

- Kurulum: [../docs/KURULUM.md](../docs/KURULUM.md)
- Mimari: [../docs/MIMARI.md](../docs/MIMARI.md)
- Proje özeti: [../README.md](../README.md)

Hızlı derleme:

```bash
cd BistWeb/BistWeb
dotnet restore
dotnet build
dotnet run
```

Veri erişimi Entity Framework kullanmadan `Microsoft.Data.SqlClient` ve parametreli komutlarla yapılır.
