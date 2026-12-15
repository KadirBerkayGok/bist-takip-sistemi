# Mimari ve veri akışı

## Genel yaklaşım

BIST Takip katmanlı ama bilinçli olarak sade bir ASP.NET Core MVC uygulamasıdır. Entity Framework yerine `Microsoft.Data.SqlClient` kullanılır. Böylece ders kapsamında yazılan view, stored procedure, trigger, function, transaction ve indekslerin uygulamadaki karşılığı doğrudan görülebilir.

```mermaid
flowchart TB
    UI[Razor Views + CSS + JavaScript]
    MVC[Controllers]
    SVC[Veri yardımcıları ve servisler]
    DB[(SQL Server 2022)]
    EXT[Yahoo Finance]

    UI <--> MVC
    MVC --> SVC
    SVC <--> DB
    EXT --> SVC
```

## Web katmanı

| Bölüm | Sorumluluk |
|---|---|
| `Controllers/` | İstekler, yetkilendirme ve sayfa modellerinin hazırlanması |
| `Models/Tablolar.cs` | Tablo, form ve ekran modelleri |
| `Views/` | Yönetici ve müşteri Razor ekranları |
| `Veri/Veritabani.cs` | Bağlantı ve parametreli SQL yardımcıları |
| `Veri/PortfoyServisi.cs` | Alış/satış ve portföy sorguları |
| `Veri/PiyasaSorgulari.cs` | Piyasa, izleme listesi ve fiyat sorguları |
| `Veri/PiyasaVeriAkisi.cs` | Toplu dış fiyat kontrolü ve `AnlikFiyat` güncellemesi |
| `wwwroot/css/platform.css` | Ortak terminal tasarım sistemi |
| `wwwroot/js/trade-terminal.js` | Mum, hacim ve teknik gösterge grafiği |

## Veritabanı grupları

### Piyasa verisi

- `Sektor`
- `Hisse`
- `StagingFiyat`
- `FiyatGecmisi`
- `AnlikFiyat`

### Analiz

- `TeknikGosterge`
- `Sinyal`
- `vw_TeknikGosterge`
- `vw_HisseDurum`
- `vw_GelismisGosterge`
- `vw_SektorSiralama`
- `vw_SinyalBasari`

### Kullanıcı işlemleri

- `Kullanici`
- `IzlemeListesi`
- `PortfoyIslem`
- `FiyatAlarm`
- `Bildirim`
- `BakiyeGecmisi`
- `IslemLog`

## Tarihsel veri akışı

```mermaid
sequenceDiagram
    participant Y as Yahoo Finance
    participant P as Python
    participant S as StagingFiyat
    participant G as sp_GunlukYukleme
    participant F as FiyatGecmisi
    participant V as SQL view'ları

    Y->>P: Günlük OHLC + hacim
    P->>S: Parametreli toplu INSERT
    S->>G: Temizlenmiş staging verisi
    G->>F: Transaction içinde MERGE
    G->>V: Gösterge ve sinyal üretimi
```

## Canlı fiyat akışı

`PiyasaVeriAkisi` uygulama içinde çalışan bir background service'tir. Hisseleri sağlayıcının sınırına uygun paketlere böler, gelen son işlem zamanı ve fiyatı `AnlikFiyat` tablosuna yazar. Hata oluşursa uygulama kapanmaz; son başarılı değer korunur.

Arayüzün saniyelik yenilenmesi verinin borsadan gerçek zamanlı geldiği anlamına gelmez. Kaynak gecikmeli olabilir.

## İşlem güvenliği

- Alış ve satış `sp_HisseAl` / `sp_HisseSat` üzerinden yapılır.
- Bakiye ve adet kontrolleri SQL transaction'ı içinde uygulanır.
- Kritik okumalarda kilitleme kullanılır.
- Bakiye değişimleri audit tablosuna yazılır.
- Parametreli komutlar SQL injection riskini azaltır.
- Parolalar açık metin tutulmaz; kullanıcıya özel tuz ile SHA-256 özeti saklanır.
- Müşteri yalnızca kendi kullanıcı kimliğine bağlı verileri görür.

## Grafik

Sinyal detay ekranı `FiyatGecmisi` tablosundaki gerçek OHLC ve hacim verisini kullanır. Sunucu SMA20, SMA50, Bollinger ve sinyal noktalarını hazırlar; tarayıcı tarafı bunları SVG üzerinde mum ve hacim katmanları olarak çizer.

## Dağıtım sınırı

Proje yerel geliştirme ve ders gösterimi için tasarlanmıştır. Üretim ortamı için HTTPS sonlandırma, merkezi secret yönetimi, rate limiting, kalıcı log altyapısı, yedekleme ve gerçek zamanlı lisanslı piyasa verisi ayrıca planlanmalıdır.
