# Özgün SQL çalışma dosyaları

> Yeni ekip kurulumlarında bu klasör yerine [`sql-test/`](../sql-test/README.md) kullanın.
> Bu klasör projenin özgün `BistDB` çalışma dosyalarını ve rapor geçmişini korur.

## çalıştırma sırası

| dosya | içerik |
|---|---|
| `01_tablolar.sql` | BistDB ve 11 tablo (DDL) |
| `02_ornek_veri.sql` | 13 sektör, 30 hisse |
| `02b_fiyat_yukleme.sql` | CSV → `StagingFiyat` → `MERGE` → `FiyatGecmisi` |
| `03_sorgular.sql` | temel DML: SELECT, JOIN, GROUP BY, HAVING, alt sorgu, INSERT / UPDATE / DELETE |
| `04_sinyal.sql` | window function ile SMA20/SMA50, `vw_TeknikGosterge`, `vw_Sinyal`, `vw_HisseDurum` |
| `05_procedure.sql` | `sp_GunlukYukleme`: staging → fiyat → gösterge → sinyal, tek transaction, hata olursa rollback + log |
| `06_trigger.sql` | `trg_FiyatGecmisi_Ekle`: yeni fiyat eklenince `IslemLog`'a özet kayıt |
| `07_yetki.sql` | `Analist` rolü: sadece okuma, silme/güncelleme engelli |
| `08_indeks.sql` | 2M satırlık test tablosunda indeksiz / indeksli karşılaştırma |
| `09_fonksiyon.sql` | kullanıcı tanımlı fonksiyonlar: `fn_GuncelFiyat`, `fn_PortfoyDegeri` (scalar), `fn_HisseGetiri` (table-valued) |
| `10_bakiye_trigger.sql` | `BakiyeGecmisi` denetim tablosu; `trg_PortfoyIslem_Bakiye` (INSERT/UPDATE/DELETE → bakiye, `inserted` + `deleted`), `trg_Kullanici_BakiyeGecmisi` (audit) |
| `11_islem_procedure.sql` | `sp_HisseAl`, `sp_HisseSat`: `UPDLOCK` ile kilitleme, bakiye / adet kontrolü, `THROW 5000x` hata kodları |
| `12_alarm.sql` | `FiyatAlarm`, `Bildirim` tabloları; `trg_AnlikFiyat_Alarm`: canlı fiyat gelince alarmı çalıştırır |
| `13_gostergeler.sql` | `vw_GelismisGosterge` (RSI14, Bollinger, 52 hafta), `vw_SektorSiralama` (`RANK`), `vw_SinyalBasari` (`LEAD`) |
| `14_giris.sql` | `Kullanici`'ya `Rol`, `Tuz`, `SifreHash`; `sp_SifreBelirle`, `sp_KullaniciGiris` (`HASHBYTES('SHA2_256')`), demo hesaplar |
| `15_final_rapor_sorgulari.sql` | Final raporundaki 5 sorgu (en az 3 tablo `JOIN`, `COUNT` / `SUM` / `AVG`, `GROUP BY`, `HAVING`) |

Not: `06_trigger.sql`, ilk fiyat yüklemesinden önce çalıştırılırsa yükleme de loglanır.

`09`–`14` arası dosyalar sırayla çalıştırılmalı (her biri bir öncekinin nesnelerini kullanıyor).
`13_gostergeler.sql` `WINDOW` ifadesini kullandığı için SQL Server 2022 gerekir.
Türkçe karakter içeren dosyalar UTF-8 (BOM'lu) kaydedildi; `sqlcmd` ile çalıştırırken `-f 65001` ekleyin.

## demo hesapları (`14_giris.sql`)

| kullanıcı | şifre | rol |
|---|---|---|
| `yonetici` | `yonetici123` | yönetici: tüm sayfalar, raporlar, sağ üstten "müşteri gibi gez" |
| `ahmet_kaya`, `ayse_demir`, ... | `1234` | müşteri: sadece kendi paneli, al/sat, alarmlar |

## fiyat verisini yükleme

```
cd veri
pip install -r requirements.txt
python fiyat_cek.py          # Yahoo'dan son 2 yıl -> fiyatlar.csv
python staging_yukle.py      # fiyatlar.csv -> StagingFiyat
```

Sonra SSMS'te: `EXEC sp_GunlukYukleme;`
