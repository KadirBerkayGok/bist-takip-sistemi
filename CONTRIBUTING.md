# Katkı rehberi

## Dal akışı

1. Uzak değişiklikleri alın.
2. Yapacağınız iş için kısa ve açıklayıcı bir dal oluşturun.
3. Yalnızca ilgili dosyaları değiştirin.
4. Dar kapsamlı kontrolleri, ardından derlemeyi çalıştırın.
5. Pull request açın.

```bash
git fetch origin
git switch feature/pro-finance-platform
git pull
git switch -c feature/kisa-aciklama
```

Önerilen dal önekleri:

- `feature/`: yeni özellik
- `fix/`: hata düzeltmesi
- `docs/`: dokümantasyon
- `refactor/`: davranışı değiştirmeyen düzenleme

## Commit mesajı

Kısa, emir kipinde ve değişikliği anlatan mesaj kullanın:

```text
Müşteri portföy filtresini ekle
Canlı fiyat zamanını düzelt
Kurulum rehberini güncelle
```

## Göndermeden önce

```bash
cd web/BistWeb/BistWeb
dotnet build --no-restore
git diff --check
```

Manuel kontrol:

- Yönetici ve müşteri girişi açılıyor mu?
- Mum grafik ve hacim görünüyor mu?
- İzle/Sanal/Canlı bağlantıları doğru sayfaya gidiyor mu?
- Alış/satışta bakiye ve adet kuralları korunuyor mu?
- SQL dosyaları `BistDB_Arkadas` veritabanını mı hedefliyor?

## Veritabanı güvenliği

- `DROP`, `TRUNCATE` veya geniş kapsamlı `DELETE` eklemeyin.
- Özgün `BistDB` üzerinde test yapmayın.
- Yeni kurulum ve testler için `sql-test/` kullanın.
- Parola, token ve bağlantı anahtarlarını commit etmeyin.
- Tekrar çalıştırılabilir SQL tercih edin.

## Pull request içeriği

- Değişikliğin amacı
- Değişen önemli dosyalar
- Çalıştırılan test/derleme
- Arayüz değiştiyse ekran görüntüsü
- Bilinen risk veya eksik
