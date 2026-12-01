-- =====================================================================
-- 02_dml_sorgular.sql : ara rapor 2 kapsaminda yazdigim dml sorgulari
-- not: sorgulardaki bazi hisseler icin sql/02_ornek_veri.sql icindeki
--      13 sektor ve 30 hisse kaydinin yuklu olmasi gerekiyor
-- =====================================================================

USE BistDB;
GO

-- 1. sektor tablosuna yeni kayit ekleme
-- ornek olarak turizm sektorunu ekleyip kontrol ettim
INSERT INTO Sektor (SektorAdi)
VALUES (N'Turizm');
GO

SELECT * FROM Sektor WHERE SektorAdi = N'Turizm';
GO

-- 2. kullanici tablosuna coklu ornek veri girisi
-- simulasyonu test etmek icin farkli bakiyelerde 5 kullanici ekledim
INSERT INTO Kullanici (KullaniciAdi, Eposta, Bakiye)
VALUES
    (N'ahmet_kaya',    N'ahmet@bisttakip.com',   150000.00),
    (N'ayse_demir',    N'ayse@bisttakip.com',    225000.00),
    (N'mehmet_celik',  N'mehmet@bisttakip.com',   85000.00),
    (N'zeynep_yilmaz', N'zeynep@bisttakip.com',  310000.00),
    (N'can_ozkan',     N'can@bisttakip.com',     100000.00);
GO

SELECT * FROM Kullanici;
GO

-- 3. sartli veri filtreleme (where)
-- sadece bankacilik sektorundeki hisseleri filtreledim
SELECT HisseId, Sembol, SirketAdi, SektorId
FROM Hisse
WHERE SektorId = 1;
GO

-- 4. kayitlari siralama (order by)
-- kullanicilari bakiyesine gore buyukten kucuge siraladim
SELECT KullaniciId, KullaniciAdi, Eposta, Bakiye
FROM Kullanici
ORDER BY Bakiye DESC;
GO

-- 5. tekil degerleri cekme (distinct)
-- hisse tablosunda gecen benzersiz sektor id lerini listeledim
SELECT DISTINCT SektorId
FROM Hisse;
GO

-- 6. filtreleme ve siralamayi birlikte kullanma
-- bakiyesi 100.000 tl ve ustu olan kullanicilari alfabetik getirdim
SELECT KullaniciId, KullaniciAdi, Bakiye, KayitTarihi
FROM Kullanici
WHERE Bakiye >= 100000.00
ORDER BY KullaniciAdi ASC;
GO

-- 7. iliskisel tablolari birlestirme (inner join)
-- sektor id yerine direkt sektor adini gormek icin iki tabloyu bagladim
SELECT
    H.HisseId,
    H.Sembol,
    H.SirketAdi,
    S.SektorAdi
FROM Hisse H
INNER JOIN Sektor S ON H.SektorId = S.SektorId
ORDER BY S.SektorAdi, H.Sembol;
GO

-- 8. sartli kayit guncelleme (bakiye artirma)
-- mehmet_celik kullanicisinin bakiyesine ornek satis kazancini ekledim
UPDATE Kullanici
SET Bakiye = Bakiye + 25000.00
WHERE KullaniciAdi = N'mehmet_celik';
GO

SELECT KullaniciId, KullaniciAdi, Bakiye
FROM Kullanici
WHERE KullaniciAdi = N'mehmet_celik';
GO

-- 9. sartli kayit guncelleme (sirket unvani guncelleme)
-- asels sembollu hissenin resmi unvanini guncelledim
UPDATE Hisse
SET SirketAdi = N'Aselsan Elektronik Sanayi A.S.'
WHERE Sembol = N'ASELS';
GO

SELECT HisseId, Sembol, SirketAdi
FROM Hisse
WHERE Sembol = N'ASELS';
GO

-- 10. sartli kayit silme (delete)
-- basta test icin ekledigim turizm sektorunu where sartiyla geri sildim
DELETE FROM Sektor
WHERE SektorAdi = N'Turizm';
GO

SELECT * FROM Sektor WHERE SektorAdi = N'Turizm';
GO

-- 11. sinyal tablosuna ornek veri girisi
-- sembollerden hisseid bulup ayni gun ve hisse tekrar etmesin diye not exists kullandim
INSERT INTO Sinyal (HisseId, Tarih, SinyalTuru)
SELECT H.HisseId, V.Tarih, V.SinyalTuru
FROM (VALUES
    (N'THYAO', '2026-11-24', N'AL'),
    (N'GARAN', '2026-11-25', N'AL'),
    (N'ASELS', '2026-11-26', N'SAT'),
    (N'TUPRS', '2026-11-27', N'AL'),
    (N'BIMAS', '2026-11-28', N'SAT')
) AS V(Sembol, Tarih, SinyalTuru)
INNER JOIN Hisse H ON H.Sembol = V.Sembol
WHERE NOT EXISTS (
    SELECT 1 FROM Sinyal S WHERE S.HisseId = H.HisseId AND S.Tarih = V.Tarih
);
GO

SELECT S.SinyalId, H.Sembol, S.Tarih, S.SinyalTuru
FROM Sinyal S
INNER JOIN Hisse H ON S.HisseId = H.HisseId
ORDER BY S.Tarih DESC;
GO

-- 12. portfoy islem tablosuna sanal alim/satim kaydi ekleme
-- kullanici adi ve hisse sembolunu id lere cevirip ornek alim satim kayitlari girdim
INSERT INTO PortfoyIslem (KullaniciId, HisseId, IslemTuru, Adet, Fiyat)
SELECT K.KullaniciId, H.HisseId, V.IslemTuru, V.Adet, V.Fiyat
FROM (VALUES
    (N'ahmet_kaya',    N'THYAO', N'ALIS',  100, 295.50),
    (N'ayse_demir',    N'GARAN', N'ALIS',  250, 118.40),
    (N'zeynep_yilmaz', N'TUPRS', N'ALIS',  150, 162.80),
    (N'mehmet_celik',  N'ASELS', N'SATIS',  80,  71.25)
) AS V(KullaniciAdi, Sembol, IslemTuru, Adet, Fiyat)
INNER JOIN Kullanici K ON K.KullaniciAdi = V.KullaniciAdi
INNER JOIN Hisse H ON H.Sembol = V.Sembol
WHERE NOT EXISTS (
    SELECT 1 FROM PortfoyIslem P
    WHERE P.KullaniciId = K.KullaniciId AND P.HisseId = H.HisseId
      AND P.IslemTuru = V.IslemTuru AND P.Adet = V.Adet
);
GO

SELECT P.IslemId, K.KullaniciAdi, H.Sembol, P.IslemTuru, P.Adet, P.Fiyat
FROM PortfoyIslem P
INNER JOIN Kullanici K ON P.KullaniciId = K.KullaniciId
INNER JOIN Hisse H ON P.HisseId = H.HisseId
ORDER BY P.IslemId ASC;
GO

-- 13. al sinyali uretilen hisseleri sektorleriyle listeleme
-- uc tabloyu birlestirip sadece al sinyali alanlari en yeniden eskiye siraladim
SELECT DISTINCT
    H.Sembol,
    H.SirketAdi,
    SK.SektorAdi,
    S.Tarih,
    S.SinyalTuru
FROM Sinyal S
INNER JOIN Hisse H ON S.HisseId = H.HisseId
INNER JOIN Sektor SK ON H.SektorId = SK.SektorId
WHERE S.SinyalTuru = N'AL'
ORDER BY S.Tarih DESC;
GO

-- 14. izleme listesi tablosuna veri girisi
-- kullanicilarin takip ettigi hisseleri ekledim, ayni eslesme tekrar etmesin diye kontrol koydum
INSERT INTO IzlemeListesi (KullaniciId, HisseId)
SELECT K.KullaniciId, H.HisseId
FROM (VALUES
    (N'ahmet_kaya',    N'THYAO'),
    (N'ahmet_kaya',    N'ASELS'),
    (N'ayse_demir',    N'GARAN'),
    (N'zeynep_yilmaz', N'TUPRS')
) AS V(KullaniciAdi, Sembol)
INNER JOIN Kullanici K ON K.KullaniciAdi = V.KullaniciAdi
INNER JOIN Hisse H ON H.Sembol = V.Sembol
WHERE NOT EXISTS (
    SELECT 1 FROM IzlemeListesi I
    WHERE I.KullaniciId = K.KullaniciId AND I.HisseId = H.HisseId
);
GO

SELECT K.KullaniciAdi, H.Sembol, I.EklenmeTarihi
FROM IzlemeListesi I
INNER JOIN Kullanici K ON I.KullaniciId = K.KullaniciId
INNER JOIN Hisse H ON I.HisseId = H.HisseId;
GO

-- 15. staging fiyat tablosuna ham veri aktarimi
-- dis kaynaktan gelmis gibi ornek ham gunluk fiyat verilerini buraya attim
INSERT INTO StagingFiyat (Sembol, Tarih, Acilis, Yuksek, Dusuk, Kapanis, Hacim)
VALUES
    (N'THYAO', '2026-11-28', 292.00, 297.50, 290.50, 295.50, 18500000),
    (N'GARAN', '2026-11-28', 117.00, 119.20, 116.50, 118.40, 24300000),
    (N'ASELS', '2026-11-28',  70.50,  72.00,  70.10,  71.25, 15200000);
GO

SELECT * FROM StagingFiyat;
GO

-- 16. staging tablosundan kalici fiyat gecmisi tablosuna aktarim
-- sembolu hisse tablosundan eslestirip kisitlardan gecen verileri kalici tabloya tasidim
INSERT INTO FiyatGecmisi (HisseId, Tarih, Acilis, Yuksek, Dusuk, Kapanis, Hacim)
SELECT H.HisseId, S.Tarih, S.Acilis, S.Yuksek, S.Dusuk, S.Kapanis, S.Hacim
FROM StagingFiyat S
INNER JOIN Hisse H ON H.Sembol = S.Sembol
WHERE NOT EXISTS (
    SELECT 1 FROM FiyatGecmisi F
    WHERE F.HisseId = H.HisseId AND F.Tarih = S.Tarih
);
GO

SELECT F.FiyatId, H.Sembol, F.Tarih, F.Acilis, F.Yuksek, F.Dusuk, F.Kapanis, F.Hacim
FROM FiyatGecmisi F
INNER JOIN Hisse H ON F.HisseId = H.HisseId;
GO

-- 17. teknik gosterge tablosuna hareketli ortalama verisi ekleme
-- sma20 ve sma50 degerlerini ornek olarak tabloya kaydettim
INSERT INTO TeknikGosterge (HisseId, Tarih, SMA20, SMA50)
SELECT H.HisseId, V.Tarih, V.SMA20, V.SMA50
FROM (VALUES
    (N'THYAO', '2026-11-28', 289.40, 281.10),
    (N'GARAN', '2026-11-28', 116.80, 113.50),
    (N'ASELS', '2026-11-28',  71.90,  72.40)
) AS V(Sembol, Tarih, SMA20, SMA50)
INNER JOIN Hisse H ON H.Sembol = V.Sembol
WHERE NOT EXISTS (
    SELECT 1 FROM TeknikGosterge T
    WHERE T.HisseId = H.HisseId AND T.Tarih = V.Tarih
);
GO

SELECT T.GostergeId, H.Sembol, T.Tarih, T.SMA20, T.SMA50
FROM TeknikGosterge T
INNER JOIN Hisse H ON T.HisseId = H.HisseId;
GO

-- 18. anlik fiyat tablosuna son piyasa verisi ekleme
-- ana ekranda hizli gostermek icin son fiyat ve onceki kapanis degerlerini girdim
INSERT INTO AnlikFiyat (HisseId, SonFiyat, OncekiKapanis)
SELECT H.HisseId, V.SonFiyat, V.OncekiKapanis
FROM (VALUES
    (N'THYAO', 295.50, 291.00),
    (N'GARAN', 118.40, 117.10),
    (N'ASELS',  71.25,  70.80)
) AS V(Sembol, SonFiyat, OncekiKapanis)
INNER JOIN Hisse H ON H.Sembol = V.Sembol
WHERE NOT EXISTS (
    SELECT 1 FROM AnlikFiyat A WHERE A.HisseId = H.HisseId
);
GO

SELECT H.Sembol, A.SonFiyat, A.OncekiKapanis, A.GuncellemeZamani
FROM AnlikFiyat A
INNER JOIN Hisse H ON A.HisseId = H.HisseId;
GO

-- 19. islem log tablosuna sistem ve hata kaydi ekleme
-- normal adimlarda hata kismini null biraktim, ornek timeout icin hata mesaji yazdim
INSERT INTO IslemLog (Mesaj, Hata)
VALUES
    (N'Gunluk fiyat aktarimi basariyla tamamlandi.', NULL),
    (N'Teknik gostergeler (SMA20/SMA50) hesaplandi.', NULL),
    (N'Yahoo Finance baglanti zaman asimi uyarisi.', N'Timeout after 10s');
GO

SELECT * FROM IslemLog;
GO

-- 20. hisse tablosuna yeni hisseler ekleme
-- ilk 30 hissenin yanina alark, doas ve astor hisselerini sektorleriyle eslestirip ekledim
INSERT INTO Hisse (Sembol, SirketAdi, SektorId)
SELECT V.Sembol, V.SirketAdi, S.SektorId
FROM (VALUES
    (N'ALARK', N'Alarko Holding', N'Holding'),
    (N'DOAS',  N'Doğuş Otomotiv', N'Otomotiv'),
    (N'ASTOR', N'Astor Enerji',   N'Enerji')
) AS V(Sembol, SirketAdi, SektorAdi)
INNER JOIN Sektor S ON S.SektorAdi = V.SektorAdi
WHERE NOT EXISTS (
    SELECT 1 FROM Hisse H WHERE H.Sembol = V.Sembol
);
GO

SELECT H.HisseId, H.Sembol, H.SirketAdi, S.SektorAdi
FROM Hisse H
INNER JOIN Sektor S ON H.SektorId = S.SektorId
WHERE H.Sembol IN (N'ALARK', N'DOAS', N'ASTOR');
GO
