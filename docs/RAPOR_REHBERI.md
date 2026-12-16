# Rapor hazırlama rehberi

Bu dosya dönem raporunu ekip içinde tutarlı hazırlamak için önerilen iskeleti ve kanıt dosyalarını eşleştirir.

## Önerilen rapor bölümleri

1. **Proje amacı ve problem tanımı**
   - BIST verisinin toplanması
   - Teknik göstergelerin hesaplanması
   - Sanal portföy ve kullanıcı rolleri
2. **Gereksinim analizi**
   - Yönetici ve müşteri kullanım senaryoları
   - İş kuralları ve yetki sınırları
3. **Veritabanı tasarımı**
   - ER diyagramı
   - Birincil/yabancı anahtarlar
   - Normalizasyon kararları
4. **İleri SQL bileşenleri**
   - View, stored procedure, trigger ve function
   - Transaction ve hata yönetimi
   - Window function ve indeks örnekleri
5. **Uygulama mimarisi**
   - ASP.NET Core MVC katmanları
   - Parametreli veri erişimi
   - Kimlik doğrulama ve roller
6. **Piyasa analizi**
   - OHLC mum grafiği ve hacim
   - SMA20/SMA50, Bollinger, RSI
   - AL/SAT sinyal mantığı
7. **Kullanıcı arayüzü**
   - Yönetici paneli
   - Müşteri paneli, izleme listesi ve sanal işlem
8. **Testler ve sonuçlar**
   - Başarılı ve hatalı giriş
   - Bakiye yetersizliği / elde olmayan hisse satışı
   - Alarm tetikleme
   - Tekrar çalıştırılabilir SQL kurulumları
9. **Kısıtlar ve geliştirme önerileri**
   - Veri sağlayıcı gecikmesi
   - Eğitim ortamı sınırları
   - Üretim ortamı gereksinimleri

## Kanıt haritası

| Rapordaki konu | Kaynak |
|---|---|
| ER diyagramı | `rapor/image.png`, `rapor/Bist_Proje.drawio.png` |
| Tablo ve ilişkiler | `sql-test/01_tablolar.sql` |
| Örnek veri | `sql-test/02_ornek_veri.sql` |
| Temel sorgular | `sql-test/03_sorgular.sql` |
| SMA ve sinyal | `sql-test/04_sinyal.sql` |
| Transaction prosedürü | `sql-test/05_procedure.sql` |
| Trigger | `sql-test/06_trigger.sql`, `10_bakiye_trigger.sql` |
| Rol ve yetki | `sql-test/07_yetki.sql`, `14_giris.sql` |
| İndeks karşılaştırması | `sql-test/08_indeks.sql` |
| Function örnekleri | `sql-test/09_fonksiyon.sql` |
| Alış/satış prosedürleri | `sql-test/11_islem_procedure.sql` |
| Alarm/bildirim | `sql-test/12_alarm.sql` |
| İleri göstergeler | `sql-test/13_gostergeler.sql` |
| Web arayüzü | `web/BistWeb/BistWeb/Views/` |
| Mum grafik | `Views/Sinyal/Detay.cshtml`, `wwwroot/js/trade-terminal.js` |
| Mum grafik ve teknik göstergeler | `docs/images/grafik-terminali.jpg` |
| Canlı piyasa ve saniyelik yenileme | `docs/images/canli-piyasa.jpg` |
| Sanal alış/satış | `docs/images/sanal-islem.jpg` |
| İzleme listesi | `docs/images/izleme-listesi.png` |
| Fiyat alarmı | `docs/images/fiyat-alarmi.jpg` |

## Ekran görüntüsü önerileri

- Giriş ekranı: yönetici/müşteri ayrımı
- Yönetici paneli: piyasa özeti
- Mum grafik: OHLC, hacim ve göstergeler birlikte
- Müşteri izleme listesi
- Sanal alış/satış ekranı
- Portföy dağılımı ve kâr/zarar
- Fiyat alarmı ve bildirim
- Hatalı işlem mesajı

Ekran görüntüsünde tarayıcıdaki kişisel sekmeler, kullanıcıya ait özel bilgiler veya gerçek parola görünmemelidir.

## Son kontrol listesi

- [ ] Rapordaki tablo ve nesne adları kodla aynı
- [ ] Ekran görüntüleri son arayüzden alındı
- [ ] Kaynak verinin gecikmeli olabileceği açıklandı
- [ ] Uygulamanın yatırım tavsiyesi olmadığı belirtildi
- [ ] Test sonuçları gerçekten çalıştırılan senaryolara dayanıyor
- [ ] Ekip üyelerinin katkıları ve kullanılan dal/commit bilgisi yazıldı
