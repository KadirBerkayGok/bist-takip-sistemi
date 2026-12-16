<div align="center">

# BIST Takip

### Borsa İstanbul için analiz, sinyal ve sanal işlem platformu

[![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet)](https://dotnet.microsoft.com/)
[![ASP.NET Core](https://img.shields.io/badge/ASP.NET_Core-MVC-512BD4)](https://learn.microsoft.com/aspnet/core/mvc/)
[![SQL Server](https://img.shields.io/badge/SQL_Server-2022-CC2927?logo=microsoftsqlserver)](https://www.microsoft.com/sql-server/)
[![Python](https://img.shields.io/badge/Python-veri_aktarımı-3776AB?logo=python&logoColor=white)](https://www.python.org/)

Gerçek OHLC verilerini, teknik analizi ve sanal portföy deneyimini tek bir çalışma alanında birleştirir.

</div>

![BIST Takip grafik terminali](docs/images/grafik-terminali.jpg)

## Neyi farklı yapıyor?

- **Gerçek mum grafiği:** Açılış, yüksek, düşük ve kapanış değerleriyle OHLC mumları
- **Teknik analiz:** Hacim, SMA20, SMA50, Bollinger bantları ve geçmiş AL/SAT işaretleri
- **Etkileşimli sanal işlem:** Hisse, işlem yönü ve lot seçimi; işlem öncesi tutar ve bakiye tahmini
- **Kişisel çalışma alanı:** İzleme listesi, fiyat alarmı, bildirimler ve portföy takibi
- **Canlı piyasa görünümü:** Saniyelik ekran yenileme, fiyat şeridi, mini grafikler ve hızlı AL/SAT geçişleri
- **İki ayrı rol:** Yönetici raporları ile müşteriye özel yatırım simülasyonu

> [!IMPORTANT]
> Bu proje Veritabanı Yönetim Sistemleri dersi kapsamında geliştirilmiştir. Veriler ve sinyaller eğitim amaçlıdır; yatırım tavsiyesi değildir.

## Platformu keşfedin

### Teknik analiz terminali

Bir hisse seçildiğinde fiyat hareketi, hacim ve göstergeler aynı grafik üzerinde incelenebilir. Dönem seçimiyle görünüm değişir; AL/SAT noktaları geçmiş fiyatların üzerinde gösterilir.

### Her saniye yenilenen piyasa ekranı

Piyasa tablosu fiyat, önceki kapanış, günlük değişim, sinyal ve son 30 günlük hareketi birlikte gösterir. Kullanıcı buradan hisseyi izlemeye alabilir veya doğrudan sanal işleme geçebilir.

![Canlı piyasa tablosu ve mini grafikler](docs/images/canli-piyasa.jpg)

<table>
  <tr>
    <td width="50%">
      <h3>Sanal alış ve satış</h3>
      <p>Hisse, işlem yönü ve lot miktarı kullanıcı tarafından belirlenir. Tahmini işlem tutarı, işlem sonrası nakit ve yeni pozisyon gönderimden önce hesaplanır.</p>
      <img src="docs/images/sanal-islem.jpg" alt="Etkileşimli sanal alış ve satış ekranı">
    </td>
    <td width="50%">
      <h3>Kişisel izleme listesi</h3>
      <p>Kullanıcı ilgilendiği hisseleri tek alanda toplar; güncel fiyatı, değişimi ve sinyali izler. Grafik, alarm ve işlem ekranlarına tek tıkla geçer.</p>
      <img src="docs/images/izleme-listesi.png" alt="Kişisel hisse izleme listesi">
    </td>
  </tr>
</table>

### Fiyat alarmı ve bildirim

Kullanıcı seçtiği hisse için “altına inerse” veya “üstüne çıkarsa” kuralı oluşturabilir. Aktif kurallar canlı fiyatlarla kontrol edilir ve hedefe ulaşıldığında bildirim üretilir.

![Etkileşimli fiyat alarmı ekranı](docs/images/fiyat-alarmi.jpg)

## Kısa özellik listesi

- Portföy değeri ve gerçekleşen/gerçekleşmemiş kâr-zarar
- Piyasa ısı haritası ve sektör görünümü
- Yönetici ve müşteri için ayrı yetki ve ekranlar
- CSV dışa aktarma ve yönetici raporları
- SQL Server üzerinde view, procedure, trigger, function, transaction ve window function örnekleri
- Tuzlu SHA-256 parola özeti ve cookie tabanlı oturum
- Sağlayıcı yanıt vermediğinde son başarılı veriyi koruyan fiyat akışı

## Teknoloji

**ASP.NET Core MVC · Razor · .NET 10 · SQL Server 2022 · JavaScript/SVG · Python · yfinance · pyodbc**

Entity Framework kullanılmaz. Veri erişimi parametreli SQL komutlarıyla; analiz ve iş kuralları SQL Server nesneleriyle yönetilir.

## Hızlı başlangıç

~~~bash
git clone -b feature/pro-finance-platform https://github.com/KadirBerkayGok/bist-takip-sistemi.git
cd bist-takip-sistemi/web/BistWeb/BistWeb
dotnet restore
dotnet run
~~~

Uygulama: [http://localhost:5229/Giris](http://localhost:5229/Giris)

| Rol | Kullanıcı adı | Şifre |
|---|---|---|
| Yönetici | <code>yonetici</code> | <code>yonetici123</code> |
| Müşteri | <code>ahmet_kaya</code> | <code>1234</code> |

Veritabanını ilk kez hazırlıyorsanız güvenli SQL sırasını ve bağlantı ayarlarını [kurulum rehberinden](docs/KURULUM.md) uygulayın. Proje yalnızca <code>BistDB_Arkadas</code> geliştirme veritabanını hedefler.

## Daha fazla bilgi

- [Kurulum ve sorun çözme](docs/KURULUM.md)
- [Mimari ve veri akışı](docs/MIMARI.md)
- [Rapor hazırlama rehberi](docs/RAPOR_REHBERI.md)
- [Güvenli SQL kurulum sırası](sql-test/README.md)
- [Katkı rehberi](CONTRIBUTING.md)

Kaynak fiyatların kendisi sağlayıcı nedeniyle yaklaşık 15 dakika gecikmeli olabilir; uygulama ekranı ve alarm kontrolleri saniyelik olarak yenilenir.
