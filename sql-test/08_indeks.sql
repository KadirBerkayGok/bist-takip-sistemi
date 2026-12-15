-- =====================================================================
-- 08_indeks.sql : indeks ve performans testi (adim 19)
-- FiyatGecmisi'ne benzeyen ama UNIQUE (HisseId, Tarih) kisiti olmayan
-- (yani indeksi olmayan) bir test tablosuna 2 milyon satir dolduruyorum,
-- ayni sorguyu indeksiz ve indeksli calistirip karsilastiriyorum.
-- ekran goruntusu icin: SSMS'te "Include Actual Execution Plan" (Ctrl+M)
-- acik olsun, Messages sekmesindeki STATISTICS IO / TIME ciktisina bakilsin
-- =====================================================================

USE BistDB_Arkadas;
GO

-- ---------------------------------------------------------------------
-- 1. test tablosu
-- ---------------------------------------------------------------------
DROP TABLE IF EXISTS IndeksTest;
GO

CREATE TABLE IndeksTest (
    TestId  BIGINT IDENTITY(1,1) NOT NULL
            CONSTRAINT PK_IndeksTest PRIMARY KEY,   -- sadece TestId uzerinde clustered indeks var
    HisseId INT           NOT NULL,
    Tarih   DATE          NOT NULL,
    Kapanis DECIMAL(12,4) NOT NULL,
    Hacim   BIGINT        NULL
);
GO

-- ---------------------------------------------------------------------
-- 2. 2.000.000 satir doldurma
-- ---------------------------------------------------------------------
-- sys.all_columns'u kendisiyle cross join yapip sayi uretiyorum (dongu yok, hizli)
-- 1000 hisse x 2000 gun gibi dusunulebilir
;WITH Sayilar AS (
    SELECT TOP (2000000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) - 1 AS n
    FROM sys.all_columns a CROSS JOIN sys.all_columns b
)
INSERT INTO IndeksTest WITH (TABLOCK) (HisseId, Tarih, Kapanis, Hacim)
SELECT
    n % 1000 + 1,                                          -- 1..1000 arasi hisse
    DATEADD(DAY, -CAST(n / 1000 AS INT), '2026-12-01'),    -- her hisse icin 2000 farkli gun
    CAST(10 + (n % 997) * 0.37 AS DECIMAL(12,4)),          -- uydurma fiyat
    (n % 50000) * 100                                      -- uydurma hacim
FROM Sayilar;
GO

SELECT COUNT(*) AS SatirSayisi FROM IndeksTest;
GO

-- ---------------------------------------------------------------------
-- 3. test sorgusu: bir hissenin 1 yillik fiyatlari
-- ---------------------------------------------------------------------
-- olcumu adil yapmak icin her calistirmadan once cache'i temizlemek istersem
-- (sysadmin yetkisi gerekir, sadece test makinesinde):
--   CHECKPOINT; DBCC DROPCLEANBUFFERS;

SET STATISTICS IO ON;
SET STATISTICS TIME ON;
GO

-- 3a. INDEKSIZ: tum tabloyu tariyor (Clustered Index Scan, ~2M satir okunuyor)
SELECT Tarih, Kapanis, Hacim
FROM IndeksTest
WHERE HisseId = 427 AND Tarih BETWEEN '2025-01-01' AND '2025-12-31'
ORDER BY Tarih;
GO

-- indeksi olusturuyorum: once HisseId, sonra Tarih (WHERE'deki sirayla)
-- INCLUDE: sorgunun istedigi diger sutunlari indekse koyuyorum,
--          boylece ana tabloya geri donmesine (Key Lookup) gerek kalmiyor
CREATE NONCLUSTERED INDEX IX_IndeksTest_HisseTarih
    ON IndeksTest (HisseId, Tarih)
    INCLUDE (Kapanis, Hacim);
GO

-- 3b. INDEKSLI: sadece ilgili satirlara gidiyor (Index Seek)
SELECT Tarih, Kapanis, Hacim
FROM IndeksTest
WHERE HisseId = 427 AND Tarih BETWEEN '2025-01-01' AND '2025-12-31'
ORDER BY Tarih;
GO

SET STATISTICS IO OFF;
SET STATISTICS TIME OFF;
GO

-- ---------------------------------------------------------------------
-- 4. rapor icin ozet tablo: ayni sorguyu 20'ser kez calistirip ortalama sure
-- ---------------------------------------------------------------------
-- indeksi kapatip (DISABLE) acarak (REBUILD) iki durumu ayni oturumda olcuyorum
DECLARE @Sonuc TABLE (Durum NVARCHAR(20), OrtalamaMs DECIMAL(10,2));
DECLARE @i INT, @bas DATETIME2, @toplam BIGINT, @x INT;

ALTER INDEX IX_IndeksTest_HisseTarih ON IndeksTest DISABLE;
SELECT @i = 0, @toplam = 0;
WHILE @i < 20
BEGIN
    SET @bas = SYSDATETIME();
    SELECT @x = COUNT(*) FROM IndeksTest
    WHERE HisseId = 427 AND Tarih BETWEEN '2025-01-01' AND '2025-12-31';
    SET @toplam += DATEDIFF(MICROSECOND, @bas, SYSDATETIME());
    SET @i += 1;
END
INSERT INTO @Sonuc VALUES (N'Indeksiz', @toplam / 20 / 1000.0);

ALTER INDEX IX_IndeksTest_HisseTarih ON IndeksTest REBUILD;
SELECT @i = 0, @toplam = 0;
WHILE @i < 20
BEGIN
    SET @bas = SYSDATETIME();
    SELECT @x = COUNT(*) FROM IndeksTest
    WHERE HisseId = 427 AND Tarih BETWEEN '2025-01-01' AND '2025-12-31';
    SET @toplam += DATEDIFF(MICROSECOND, @bas, SYSDATETIME());
    SET @i += 1;
END
INSERT INTO @Sonuc VALUES (N'Indeksli', @toplam / 20 / 1000.0);

SELECT Durum, OrtalamaMs FROM @Sonuc;
GO

-- ---------------------------------------------------------------------
-- 5. temizlik (rapor bittikten sonra istersem)
-- ---------------------------------------------------------------------
-- DROP TABLE IF EXISTS IndeksTest;
