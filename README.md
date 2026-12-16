<div align="center">

# BIST Takip

### Borsa İstanbul için analiz, sinyal ve sanal işlem platformu

[![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet)](https://dotnet.microsoft.com/)
[![ASP.NET Core](https://img.shields.io/badge/ASP.NET_Core-MVC-512BD4)](https://learn.microsoft.com/aspnet/core/mvc/)
[![SQL Server](https://img.shields.io/badge/SQL_Server-2022-CC2927?logo=microsoftsqlserver)](https://www.microsoft.com/sql-server/)
[![Python](https://img.shields.io/badge/Python-veri_aktarımı-3776AB?logo=python&logoColor=white)](https://www.python.org/)

Gerçek OHLC verilerini, teknik analizi ve sanal portföy deneyimini tek bir çalışma alanında birleştirir.

<p>
  <a href="#-platformu-keşfedin"><strong>Ürün turu</strong></a>
  ·
  <a href="#-hızlı-başlangıç"><strong>Hızlı başlangıç</strong></a>
  ·
  <a href="docs/KURULUM.md"><strong>Kurulum</strong></a>
  ·
  <a href="docs/MIMARI.md"><strong>Mimari</strong></a>
</p>

<img src="docs/images/platform-tanitim.gif" width="960" alt="BIST Takip platformunun hareketli ürün tanıtımı">

<sub>Mum grafik · canlı piyasa · sanal işlem · fiyat alarmı</sub>

</div>

## ✨ Neyi farklı yapıyor?

<table>
  <tr>
    <td width="33%" align="center"><strong>📈 Gerçek mum grafiği</strong><br><sub>OHLC, hacim, SMA20/50, Bollinger ve AL/SAT noktaları</sub></td>
    <td width="33%" align="center"><strong>⚡ Canlı çalışma alanı</strong><br><sub>Saniyelik ekran yenileme, fiyat şeridi ve mini grafikler</sub></td>
    <td width="33%" align="center"><strong>🧪 Sanal yatırım</strong><br><sub>İşlem öncesi tutar, bakiye ve yeni pozisyon tahmini</sub></td>
  </tr>
  <tr>
    <td align="center"><strong>⭐ Kişisel liste</strong><br><sub>Takip edilen hisseler ve tek tıkla işlem geçişleri</sub></td>
    <td align="center"><strong>🔔 Akıllı alarm</strong><br><sub>Fiyat eşiği, canlı kontrol ve bildirim merkezi</sub></td>
    <td align="center"><strong>👥 İki ayrı rol</strong><br><sub>Yönetici raporları ve müşteriye özel portföy</sub></td>
  </tr>
</table>

> **Piyasayı keşfet → Grafiği analiz et → Sanal işlem yap → Alarm kur → Portföyü izle**

> [!IMPORTANT]
> Bu proje Veritabanı Yönetim Sistemleri dersi kapsamında geliştirilmiştir. Veriler ve sinyaller eğitim amaçlıdır; yatırım tavsiyesi değildir.

## 🎬 Platformu keşfedin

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

<details>
<summary><strong>🧩 Teknik kapsamı görüntüle</strong></summary>

### Kısa özellik listesi

- Portföy değeri ve gerçekleşen/gerçekleşmemiş kâr-zarar
- Piyasa ısı haritası ve sektör görünümü
- Yönetici ve müşteri için ayrı yetki ve ekranlar
- CSV dışa aktarma ve yönetici raporları
- SQL Server üzerinde view, procedure, trigger, function, transaction ve window function örnekleri
- Tuzlu SHA-256 parola özeti ve cookie tabanlı oturum
- Sağlayıcı yanıt vermediğinde son başarılı veriyi koruyan fiyat akışı

### Teknoloji

**ASP.NET Core MVC · Razor · .NET 10 · SQL Server 2022 · JavaScript/SVG · Python · yfinance · pyodbc**

Entity Framework kullanılmaz. Veri erişimi parametreli SQL komutlarıyla; analiz ve iş kuralları SQL Server nesneleriyle yönetilir.

### Depo bileşenleri

- <code>web/BistWeb</code>: bu README'de gösterilen ana işlem ve analiz platformu
- <code>data-service</code>: piyasa verisi indirme ve zamanlanmış aktarım araçları
- <code>web/BistAnalytics</code>: veri servisi ve REST API odaklı ayrı MVC çalışma alanı
- <code>sql-test</code>: güvenli geliştirme veritabanı kurulum seti
- <code>docs</code> ve <code>rapor</code>: ekip dokümantasyonu, kanıtlar ve ER diyagramı

</details>

## 🚀 Hızlı başlangıç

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

## 📚 Daha fazla bilgi

- [Kurulum ve sorun çözme](docs/KURULUM.md)
- [Mimari ve veri akışı](docs/MIMARI.md)
- [Rapor hazırlama rehberi](docs/RAPOR_REHBERI.md)
- [Güvenli SQL kurulum sırası](sql-test/README.md)
- [Katkı rehberi](CONTRIBUTING.md)

Kaynak fiyatların kendisi sağlayıcı nedeniyle yaklaşık 15 dakika gecikmeli olabilir; uygulama ekranı ve alarm kontrolleri saniyelik olarak yenilenir.
