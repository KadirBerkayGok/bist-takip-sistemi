# bist-takip-sistemi

BIST hisse takip ve al/sat sinyal üretimi web uygulaması (SQL Server + ASP.NET Core MVC).
Veritabanı Yönetim Sistemleri dersi dönem projesi.

## Projenin amacı

Borsa İstanbul'daki 30+ hissenin günlük fiyatları Yahoo Finance'ten çekilip SQL Server'a aktarılır.
Veritabanı içinde, window function'larla 20 ve 50 günlük hareketli ortalamalar (SMA20 / SMA50) hesaplanır.
Bu iki ortalamanın kesiştiği günlerde **AL** ya da **SAT** sinyali üretilir.
Web arayüzünde canlı fiyatlar, sinyaller ve grafikler izlenir; kullanıcılar sanal bakiyeyle alım satım yapıp portföy ve izleme listesi tutar.
Uygulamanın yönetici ve müşteri olmak üzere iki görünümü vardır.

## Tablolar (11)

| tablo | açıklama |
|---|---|
| `Sektor` | sektör adları |
| `Hisse` | hisse sembolü, şirket adı, sektörü (FK) |
| `FiyatGecmisi` | günlük açılış / yüksek / düşük / kapanış / hacim; `UNIQUE (HisseId, Tarih)` |
| `TeknikGosterge` | hesaplanan SMA20 / SMA50 değerleri |
| `Sinyal` | üretilen AL / SAT sinyalleri |
| `Kullanici` | kullanıcılar ve sanal bakiye (`CHECK Bakiye >= 0`) |
| `IzlemeListesi` | kullanıcı ↔ hisse N-N ilişkisi, birleşik PK |
| `PortfoyIslem` | sanal alım / satım kayıtları |
| `IslemLog` | sistem ve hata logları (trigger ve prosedür yazar) |
| `StagingFiyat` | Yahoo'dan gelen ham verinin geçici alanı (kısıtsız) |
| `AnlikFiyat` | her hissenin son fiyatı; Hisse ile 1-1 |

ER diyagramı: `rapor/Bist_Proje.drawio.png`

## Klasörler

- `sql/`: tablolar, örnek veri, sorgular, view, stored procedure, trigger, rol, indeks testi (çalıştırma sırası `sql/README.md`'de)
- `veri/`: Python scriptleri (geçmiş fiyat, staging yükleme, canlı fiyat) ve `fiyatlar.csv`
- `web/`: ASP.NET Core MVC uygulaması (Entity Framework yok, sadece `Microsoft.Data.SqlClient`)
- `rapor/`: ER diyagramı ve rapor ekran görüntüleri

## Nasıl çalıştırılır

1. SSMS'te `sql` klasöründeki dosyaları sırayla çalıştır: `01`, `02`, `04`, `05`, `06`, `07` (`03` ve `08` sorgu / test dosyaları).
2. Fiyat verisini yükle (internet gerekmez, CSV repoda):
   ```
   pip install -r veri/requirements.txt
   python veri/staging_yukle.py
   ```
   Sonra SSMS'te: `EXEC sp_GunlukYukleme;`
3. `web/BistWeb/BistWeb.slnx` dosyasını Visual Studio'da açıp F5'e bas (http://localhost:5229).
4. İsteğe bağlı, canlı fiyatlar için: `python veri/canli_fiyat.py`

Bağlantı varsayılanı `localhost\SQLEXPRESS` ve Windows kimlik doğrulaması. SQL Server örneğinin adı farklıysa `web/BistWeb/BistWeb/appsettings.json` dosyasını değiştir. Python scriptleri için aynı ayar `BIST_DB` ortam değişkeniyle yapılır.
