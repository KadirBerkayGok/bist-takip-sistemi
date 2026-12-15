# Kurulum rehberi

Bu rehber yeni bir geliştiricinin projeyi kendi bilgisayarında güvenli `BistDB_Arkadas` veritabanıyla çalıştırması içindir. Özgün `BistDB` veritabanı üzerinde kurulum yapmayın.

## 1. Gereksinimler

- Git
- .NET SDK 10
- SQL Server 2022
- SSMS, Azure Data Studio veya `sqlcmd`
- Geçmiş veriyi yeniden oluşturacaksanız Python 3, `pip` ve Microsoft ODBC Driver 17/18

Kurulu sürümleri kontrol edin:

```bash
git --version
dotnet --version
python3 --version
```

## 2. Depoyu alın

```bash
git clone -b feature/pro-finance-platform https://github.com/KadirBerkayGok/bist-takip-sistemi.git
cd bist-takip-sistemi
```

## 3. Veritabanını hazırlayın

`sql-test/` dosyaları `BistDB_Arkadas` üzerinde çalışır. SQL aracınızda dosyaları UTF-8 olarak ve aşağıdaki sırayla çalıştırın:

| Sıra | Dosya | Amaç |
|---:|---|---|
| 1 | `01_tablolar.sql` | Veritabanı, tablolar ve ilişkiler |
| 2 | `02_ornek_veri.sql` | 13 sektör ve 30 hisse |
| 3 | `04_sinyal.sql` | SMA20/SMA50 ve temel sinyal view'ları |
| 4 | `05_procedure.sql` | Günlük yükleme prosedürü |
| 5 | `06_trigger.sql` | Fiyat yükleme log trigger'ı |
| 6 | `07_yetki.sql` | SQL rol ve yetkileri |
| 7 | `09_fonksiyon.sql` | Fiyat, portföy ve getiri function'ları |
| 8 | `10_bakiye_trigger.sql` | Bakiye ve audit akışı |
| 9 | `11_islem_procedure.sql` | Güvenli alış/satış prosedürleri |
| 10 | `12_alarm.sql` | Alarm ve bildirim yapısı |
| 11 | `13_gostergeler.sql` | RSI, Bollinger ve sıralama view'ları |
| 12 | `14_giris.sql` | Roller ve parola doğrulama |
| 13 | `15_demo_musteri.sql` | Demo müşteri ve izleme listesi |

`03_sorgular.sql` ile `08_indeks.sql` ders gösterimi ve performans testi içindir; uygulamanın açılması için zorunlu değildir.

> `13_gostergeler.sql` SQL Server 2022 özelliklerini kullanır.

## 4. Fiyat geçmişini yükleyin

Repodaki mevcut CSV'yi yüklemek için:

```bash
python3 -m venv .venv
source .venv/bin/activate
pip install -r veri/requirements.txt
```

Bağlantıyı ortam değişkeninde tanımlayın. Parolayı dosyaya veya Git'e yazmayın:

```bash
export BIST_DB='DRIVER={ODBC Driver 18 for SQL Server};SERVER=localhost,1433;DATABASE=BistDB_Arkadas;UID=sa;PWD=<SA_PASSWORD>;TrustServerCertificate=yes;'
python veri/staging_yukle.py
```

Windows PowerShell için `export` yerine:

```powershell
$env:BIST_DB='DRIVER={ODBC Driver 18 for SQL Server};SERVER=localhost,1433;DATABASE=BistDB_Arkadas;UID=sa;PWD=<SA_PASSWORD>;TrustServerCertificate=yes;'
python veri/staging_yukle.py
```

Ardından SQL Server'da çalıştırın:

```sql
USE BistDB_Arkadas;
EXEC sp_GunlukYukleme;
```

Güncel CSV'yi yeniden üretmek isterseniz önce `python veri/fiyat_cek.py` çalıştırın.

## 5. Web bağlantısını yapılandırın

Windows + SQL Express varsayılanı:

```text
Server=localhost\SQLEXPRESS;Database=BistDB_Arkadas;Trusted_Connection=True;TrustServerCertificate=True;
```

SQL kullanıcı adı/parolası kullanıyorsanız User Secrets tercih edin:

```bash
cd web/BistWeb/BistWeb
dotnet user-secrets set "ConnectionStrings:Bist" "Server=localhost,1433;Database=BistDB_Arkadas;User Id=sa;Password=<SA_PASSWORD>;TrustServerCertificate=True;"
```

## 6. Uygulamayı başlatın

```bash
cd web/BistWeb/BistWeb
dotnet restore
dotnet run
```

Uygulama: `http://localhost:5229/Giris`

| Rol | Kullanıcı adı | Şifre |
|---|---|---|
| Yönetici | `yonetici` | `yonetici123` |
| Müşteri | `ahmet_kaya` | `1234` |

## Sorun çözme

### Müşteri girişi reddediliyor

`14_giris.sql` ve ardından `15_demo_musteri.sql` dosyasını çalıştırın. İkinci dosya tekrar çalıştırılabilir; mevcut müşteri işlemlerini veya bakiyesini sıfırlamaz.

### Grafik boş görünüyor

`FiyatGecmisi` tablosunda veri bulunduğunu kontrol edin ve `EXEC sp_GunlukYukleme;` çalıştırın.

### SQL bağlantısı açılamıyor

- SQL Server'ın çalıştığını ve port/instance adını kontrol edin.
- Uygulamanın `BistDB_Arkadas` veritabanına bağlandığını doğrulayın.
- macOS/Linux üzerinde sertifika için `TrustServerCertificate=True` kullanın.
- Parolayı `appsettings.json` içine yazmak yerine User Secrets kullanın.

### Canlı fiyat zamanı eski görünüyor

Arayüz saniyede bir yenilenir fakat dış veri sağlayıcısı gecikmeli veri sunabilir. Ağ hatasında son başarılı veri korunur ve servis tekrar dener.
