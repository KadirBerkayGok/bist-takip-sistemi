<div align="center">

# BIST Takip

### Borsa İstanbul için SQL Server tabanlı analiz ve sanal işlem terminali

[![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet)](https://dotnet.microsoft.com/)
[![ASP.NET Core](https://img.shields.io/badge/ASP.NET_Core-MVC-512BD4)](https://learn.microsoft.com/aspnet/core/mvc/)
[![SQL Server](https://img.shields.io/badge/SQL_Server-2022-CC2927?logo=microsoftsqlserver)](https://www.microsoft.com/sql-server/)
[![Python](https://img.shields.io/badge/Python-veri_aktarımı-3776AB?logo=python&logoColor=white)](https://www.python.org/)

Gerçek OHLC verileri, teknik göstergeler, AL/SAT sinyalleri, fiyat alarmları ve sanal portföy yönetimi tek çalışma alanında.

</div>

![BIST Takip izleme listesi](docs/images/izleme-listesi.png)

> [!IMPORTANT]
> Bu proje Veritabanı Yönetim Sistemleri dersi kapsamında geliştirilmiştir. Ekrandaki veriler ve sinyaller eğitim amaçlıdır; yatırım tavsiyesi değildir.

## Proje özeti

BIST Takip, Borsa İstanbul'daki 30 hisseyi izleyen iki rollü bir web uygulamasıdır. Günlük fiyat geçmişi SQL Server'da saklanır; SMA20, SMA50, Bollinger bantları, RSI ve AL/SAT sinyalleri veritabanı nesneleriyle hesaplanır. Yönetici sistem verilerini ve raporları yönetirken müşteri sanal bakiyesiyle işlem yapabilir, portföyünü izleyebilir ve fiyat alarmı kurabilir.

### Öne çıkan özellikler

- Gerçek `Açılış / Yüksek / Düşük / Kapanış` değerleriyle mum grafik
- Mum grafiğiyle senkron hacim çubukları
- SMA20, SMA50 ve Bollinger bantları
- Grafik üzerinde geçmiş AL/SAT işaretleri
- BIST fiyat şeridi, piyasa tablosu ve ısı haritası
- Sanal alış/satış, bakiye kontrolü ve portföy kâr/zarar hesabı
- Kişisel izleme listesi, fiyat alarmı ve bildirim merkezi
- Yönetici ve müşteri için ayrı yetki/görünüm
- Tuzlu SHA-256 parola özetiyle giriş
- CSV dışa aktarma ve yönetici raporları
- Saniyelik arayüz yenilemesi ve arka planda toplu fiyat güncelleme

## Teknoloji yığını

| Katman | Teknoloji |
|---|---|
| Web | ASP.NET Core MVC, Razor, .NET 10 |
| Arayüz | HTML, CSS, JavaScript, SVG tabanlı grafik |
| Veri erişimi | `Microsoft.Data.SqlClient`, parametreli SQL komutları |
| Veritabanı | Microsoft SQL Server 2022 |
| Veri hazırlama | Python, `yfinance`, `pyodbc`, CSV |
| Kimlik doğrulama | ASP.NET Core Cookie Authentication |

Entity Framework kullanılmaz. Sorgular, transaction'lar ve iş kuralları SQL Server nesneleriyle açık biçimde yönetilir.

## Sistem akışı

```mermaid
flowchart LR
    YF[Yahoo Finance] --> PY[Python veri araçları]
    PY --> STG[(StagingFiyat)]
    STG --> PROC[sp_GunlukYukleme]
    PROC --> HIST[(FiyatGecmisi)]
    HIST --> IND[SQL view ve göstergeler]
    IND --> SIG[(Sinyal)]

    YF --> FLOW[PiyasaVeriAkisi]
    FLOW --> LIVE[(AnlikFiyat)]

    WEB[ASP.NET Core MVC] --> LIVE
    WEB --> SIG
    WEB --> PORT[(PortfoyIslem)]
    WEB --> WATCH[(IzlemeListesi)]
    WEB --> ALERT[(FiyatAlarm / Bildirim)]
```

Ayrıntılı açıklama: [Mimari ve veri akışı](docs/MIMARI.md)

## Hızlı başlangıç

### Gereksinimler

- .NET SDK 10
- SQL Server 2022
- Git
- Geçmiş veriyi yeniden çekmek için isteğe bağlı Python 3 ve ODBC Driver 17/18

### 1. Depoyu alın

```bash
git clone -b feature/pro-finance-platform https://github.com/KadirBerkayGok/bist-takip-sistemi.git
cd bist-takip-sistemi
```

### 2. Güvenli geliştirme veritabanını kurun

Yeni kurulumlarda `sql-test/` klasörünü kullanın. Bu dosyalar yalnızca `BistDB_Arkadas` veritabanını hedefler.

Temel çalıştırma sırası:

```text
01 → 02 → 04 → 05 → 06 → 07 → 09 → 10 → 11 → 12 → 13 → 14 → 15
```

`03_sorgular.sql` ve `08_indeks.sql` gösterim/test dosyalarıdır. Fiyat geçmişi yükleme adımı `02b_fiyat_yukleme.sql` ve Python araçlarıyla ayrıca yapılır.

### 3. Bağlantıyı ayarlayın

Windows + SQL Express için varsayılan bağlantı `BistDB_Arkadas` olarak hazırdır. Kullanıcı adı/parola kullanan yerel SQL Server için sırrı repoya yazmadan User Secrets kullanın:

```bash
cd web/BistWeb/BistWeb
dotnet user-secrets set "ConnectionStrings:Bist" "Server=localhost,1433;Database=BistDB_Arkadas;User Id=sa;Password=<SA_PASSWORD>;TrustServerCertificate=True;"
```

### 4. Uygulamayı çalıştırın

```bash
dotnet restore
dotnet run
```

Tarayıcı: `http://localhost:5229/Giris`

| Rol | Kullanıcı adı | Şifre |
|---|---|---|
| Yönetici | `yonetici` | `yonetici123` |
| Müşteri | `ahmet_kaya` | `1234` |

Platforma göre ayrıntılı adımlar ve sorun çözümleri: [Kurulum rehberi](docs/KURULUM.md)

## Veri güncelliği

- Günlük OHLC ve hacim geçmişi `veri/fiyat_cek.py` ile hazırlanır.
- Uygulamadaki piyasa servisi fiyat sağlayıcısını toplu olarak kontrol eder.
- Arayüz saniyede bir yenilenir; kaynak verinin kendisi yaklaşık 15 dakika gecikmeli olabilir.
- Sağlayıcı geçici olarak yanıt vermezse uygulama son başarılı veriyi korur ve sonraki turda yeniden dener.

## Depo yapısı

```text
.
├── .github/                 # Pull request ve hata bildirim şablonları
├── docs/                    # Kurulum, mimari ve rapor rehberleri
├── rapor/                   # ER diyagramları ve rapor görselleri
├── sql/                     # Projenin özgün SQL çalışma dosyaları
├── sql-test/                # BistDB_Arkadas için güvenli ve tekrar çalıştırılabilir SQL seti
├── veri/                    # Yahoo/CSV/SQL veri aktarım araçları
└── web/BistWeb/             # ASP.NET Core MVC çözümü
```

## Veritabanı kapsamı

Projede tablo, view, stored procedure, trigger, kullanıcı tanımlı function, indeks, transaction, rol/yetki, audit kaydı ve window function örnekleri bulunur.

ER diyagramı:

![BIST Takip ER diyagramı](rapor/image.png)

## Dokümantasyon

- [Kurulum ve sorun çözme](docs/KURULUM.md)
- [Mimari ve veri akışı](docs/MIMARI.md)
- [Rapor hazırlama rehberi](docs/RAPOR_REHBERI.md)
- [Güvenli SQL kurulum sırası](sql-test/README.md)
- [Katkı rehberi](CONTRIBUTING.md)

## Ekip çalışması

Değişiklikleri doğrudan ortak dala yazmak yerine kısa ömürlü bir dal açın, kontrolleri çalıştırın ve pull request gönderin. Pull request açıklamasında değişikliğin amacı, doğrulama adımları ve varsa ekran görüntüsü bulunmalıdır.
