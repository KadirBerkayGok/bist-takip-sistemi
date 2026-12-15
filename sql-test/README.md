# Güvenli SQL kurulum seti

Bu klasör geliştirme ve ekip paylaşımı için hazırlanmış `BistDB_Arkadas` veritabanını hedefler. Özgün `BistDB` veritabanını değiştirmez.

## Zorunlu çalıştırma sırası

| Sıra | Dosya | İçerik |
|---:|---|---|
| 1 | `01_tablolar.sql` | Veritabanı, tablolar, PK/FK/CHECK/UNIQUE kısıtları |
| 2 | `02_ornek_veri.sql` | 13 sektör ve 30 BIST hissesi |
| 3 | `04_sinyal.sql` | SMA20/SMA50 ve sinyal view'ları |
| 4 | `05_procedure.sql` | Transaction tabanlı günlük yükleme |
| 5 | `06_trigger.sql` | Fiyat yükleme log trigger'ı |
| 6 | `07_yetki.sql` | Veritabanı rol ve yetkileri |
| 7 | `09_fonksiyon.sql` | Scalar ve table-valued function'lar |
| 8 | `10_bakiye_trigger.sql` | Bakiye trigger'ı ve audit tablosu |
| 9 | `11_islem_procedure.sql` | Güvenli alış/satış prosedürleri |
| 10 | `12_alarm.sql` | Alarm ve bildirim yapısı |
| 11 | `13_gostergeler.sql` | RSI, Bollinger, sıralama ve başarı view'ları |
| 12 | `14_giris.sql` | Rol, tuzlu parola özeti ve giriş prosedürü |
| 13 | `15_demo_musteri.sql` | Demo müşteri ve örnek izleme listesi |

## Ayrı çalıştırılan dosyalar

- `02b_fiyat_yukleme.sql`: Python/CSV ile staging'e gelen fiyatları geçmiş tabloya birleştirir.
- `03_sorgular.sql`: Ders kapsamında SELECT/JOIN/GROUP BY ve kontrollü DML örnekleri.
- `08_indeks.sql`: Büyük test verisi üzerinde indeks karşılaştırması.

## Tekrar çalıştırma

Kurulum dosyalarının çoğu `IF NOT EXISTS`, `CREATE OR ALTER` veya kontrollü `MERGE` kullanır. Yine de:

- `03_sorgular.sql` ve `08_indeks.sql` dosyalarını yalnızca ilgili deneyi yaparken çalıştırın.
- Kurulumdan önce hedef veritabanının `BistDB_Arkadas` olduğunu kontrol edin.
- Canlı veya özgün `BistDB` üzerinde test çalıştırmayın.
- Veritabanını silen komutlar bu akışın parçası değildir.

## Demo hesapları

| Rol | Kullanıcı | Şifre |
|---|---|---|
| Yönetici | `yonetici` | `yonetici123` |
| Müşteri | `ahmet_kaya` | `1234` |

`15_demo_musteri.sql` mevcut müşteri hesabı varsa bakiyeyi ve parolayı sıfırlamaz.
