-- =====================================================================
-- 02b_fiyat_yukleme.sql : yahoo'dan gelen csv'yi once StagingFiyat'a,
-- oradan MERGE ile FiyatGecmisi tablosuna aktariyorum (adim 10)
-- akis: veri/fiyat_cek.py -> fiyatlar.csv -> StagingFiyat -> MERGE -> FiyatGecmisi
-- =====================================================================

USE BistDB_Arkadas;
GO

-- ---------------------------------------------------------------------
-- 1. csv'yi staging tablosuna yukleme
-- ---------------------------------------------------------------------
-- yol A: BULK INSERT (sql server servisinin dosyayi okuma izni olmali,
--        olmazsa "Access is denied" hatasi verir; o zaman yol B'yi kullaniyorum)
-- yol B: komut satirindan  python veri/staging_yukle.py
/*
DELETE FROM StagingFiyat;                         -- onceki yuklemeden kalanlari sildim

BULK INSERT StagingFiyat
FROM 'C:\bist\fiyatlar.csv'                       -- dosyanin tam yolunu buraya yaziyorum
WITH (
    FIRSTROW = 2,                                 -- ilk satir baslik, atliyorum
    FIELDTERMINATOR = ',',
    ROWTERMINATOR = '0x0a',                       -- satir sonu \n
    CODEPAGE = '65001',                           -- utf-8
    TABLOCK
);
*/

-- staging'e ne geldigini kontrol ediyorum
SELECT COUNT(*) AS StagingSatir, COUNT(DISTINCT Sembol) AS HisseSayisi,
       MIN(Tarih) AS IlkTarih, MAX(Tarih) AS SonTarih
FROM StagingFiyat;
GO

-- ---------------------------------------------------------------------
-- 2. staging'den FiyatGecmisi'ne MERGE
-- ---------------------------------------------------------------------
-- staging tablosu kisitsiz oldugu icin once temiz veriyi seciyorum:
--   * sembolu Hisse tablosunda olmayanlar dusuyor (JOIN)
--   * kapanisi bos/0 olanlar dusuyor
--   * ayni hisse+tarih iki kere geldiyse ROW_NUMBER ile tekini aliyorum
-- MERGE: kayit varsa fiyatlari guncelliyor, yoksa ekliyor
CREATE TABLE #MergeSonuc (Islem NVARCHAR(10));   -- merge'in yaptigi islemleri buraya topluyorum

;WITH Temiz AS (
    SELECT h.HisseId, s.Tarih, s.Acilis, s.Yuksek, s.Dusuk, s.Kapanis, s.Hacim,
           ROW_NUMBER() OVER (PARTITION BY h.HisseId, s.Tarih ORDER BY (SELECT NULL)) AS rn
    FROM StagingFiyat s
    JOIN Hisse h ON h.Sembol = REPLACE(s.Sembol, N'.IS', N'')   -- ".IS" ekiyle gelirse de eslessin
    WHERE s.Tarih IS NOT NULL AND s.Kapanis > 0
)
MERGE FiyatGecmisi AS hedef
USING (SELECT * FROM Temiz WHERE rn = 1) AS kaynak
    ON hedef.HisseId = kaynak.HisseId AND hedef.Tarih = kaynak.Tarih
WHEN MATCHED THEN                                 -- ayni gun zaten varsa fiyatlari guncelledim
    UPDATE SET hedef.Acilis  = kaynak.Acilis,
               hedef.Yuksek  = kaynak.Yuksek,
               hedef.Dusuk   = kaynak.Dusuk,
               hedef.Kapanis = kaynak.Kapanis,
               hedef.Hacim   = kaynak.Hacim
WHEN NOT MATCHED BY TARGET THEN                   -- yeni gun ise ekledim
    INSERT (HisseId, Tarih, Acilis, Yuksek, Dusuk, Kapanis, Hacim)
    VALUES (kaynak.HisseId, kaynak.Tarih, kaynak.Acilis, kaynak.Yuksek,
            kaynak.Dusuk, kaynak.Kapanis, kaynak.Hacim)
OUTPUT $action INTO #MergeSonuc(Islem);          -- kac ekleme / guncelleme oldugunu sayacagim

SELECT Islem, COUNT(*) AS Adet FROM #MergeSonuc GROUP BY Islem;   -- INSERT / UPDATE sayilari
DROP TABLE #MergeSonuc;
GO

-- ---------------------------------------------------------------------
-- 3. kontrol
-- ---------------------------------------------------------------------
SELECT h.Sembol, COUNT(*) AS GunSayisi, MIN(f.Tarih) AS IlkTarih, MAX(f.Tarih) AS SonTarih
FROM FiyatGecmisi f
JOIN Hisse h ON h.HisseId = f.HisseId
GROUP BY h.Sembol
ORDER BY h.Sembol;
GO
