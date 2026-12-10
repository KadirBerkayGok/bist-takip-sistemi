SQL dosyaları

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

Not: `06_trigger.sql`, ilk fiyat yüklemesinden önce çalıştırılırsa yükleme de loglanır.

## fiyat verisini yükleme

```
cd veri
pip install -r requirements.txt
python fiyat_cek.py          # Yahoo'dan son 2 yıl -> fiyatlar.csv
python staging_yukle.py      # fiyatlar.csv -> StagingFiyat
```

Sonra SSMS'te: `EXEC sp_GunlukYukleme;`
