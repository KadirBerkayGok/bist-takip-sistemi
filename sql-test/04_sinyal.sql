-- =====================================================================
-- 04_sinyal.sql : window function ile SMA20 / SMA50 hesabi ve
-- AL / SAT sinyali ureten view'lar (adim 15)
-- strateji (golden cross / death cross):
--   SMA20, SMA50'yi asagidan yukari keserse -> AL
--   SMA20, SMA50'yi yukaridan asagi keserse -> SAT
-- =====================================================================

USE BistDB_Arkadas;
GO

-- ---------------------------------------------------------------------
-- 1. vw_TeknikGosterge : her hisse ve her gun icin SMA20 ve SMA50
-- ---------------------------------------------------------------------
-- AVG() OVER (... ROWS BETWEEN 19 PRECEDING AND CURRENT ROW) = son 20 gunun ortalamasi
-- PARTITION BY HisseId  -> her hisse kendi icinde hesaplaniyor
-- ilk 19 gunde 20 gunluk veri olmadigi icin COUNT ile kontrol edip NULL birakiyorum
CREATE OR ALTER VIEW vw_TeknikGosterge
AS
SELECT
    f.HisseId,
    f.Tarih,
    f.Kapanis,
    CASE WHEN COUNT(*) OVER (PARTITION BY f.HisseId ORDER BY f.Tarih
                             ROWS BETWEEN 19 PRECEDING AND CURRENT ROW) = 20
         THEN CAST(AVG(f.Kapanis) OVER (PARTITION BY f.HisseId ORDER BY f.Tarih
                                        ROWS BETWEEN 19 PRECEDING AND CURRENT ROW) AS DECIMAL(12,4))
    END AS SMA20,
    CASE WHEN COUNT(*) OVER (PARTITION BY f.HisseId ORDER BY f.Tarih
                             ROWS BETWEEN 49 PRECEDING AND CURRENT ROW) = 50
         THEN CAST(AVG(f.Kapanis) OVER (PARTITION BY f.HisseId ORDER BY f.Tarih
                                        ROWS BETWEEN 49 PRECEDING AND CURRENT ROW) AS DECIMAL(12,4))
    END AS SMA50
FROM FiyatGecmisi f;
GO

-- ---------------------------------------------------------------------
-- 2. vw_Sinyal : SMA20 ile SMA50'nin kesistigi gunler
-- ---------------------------------------------------------------------
-- Fark = SMA20 - SMA50 ; LAG() ile bir onceki gunun farkini aliyorum
-- fark eksiden artiya geciyorsa AL, artidan eksiye geciyorsa SAT
CREATE OR ALTER VIEW vw_Sinyal
AS
WITH Farklar AS (
    SELECT
        HisseId, Tarih, Kapanis, SMA20, SMA50,
        SMA20 - SMA50 AS Fark,
        LAG(SMA20 - SMA50) OVER (PARTITION BY HisseId ORDER BY Tarih) AS OncekiFark
    FROM vw_TeknikGosterge
    WHERE SMA50 IS NOT NULL            -- iki ortalama da hesaplanmis gunlere bakiyorum
)
SELECT
    HisseId, Tarih, Kapanis, SMA20, SMA50,
    CASE WHEN OncekiFark <= 0 AND Fark > 0 THEN N'AL'
         ELSE N'SAT'
    END AS SinyalTuru
FROM Farklar
WHERE (OncekiFark <= 0 AND Fark > 0)   -- asagidan yukari kesim
   OR (OncekiFark >= 0 AND Fark < 0);  -- yukaridan asagi kesim
GO

-- ---------------------------------------------------------------------
-- 3. vw_HisseDurum : web sayfasinda gosterecegim ozet
-- ---------------------------------------------------------------------
-- her hissenin son gunku kapanisi, ortalamalari, trendi ve en son sinyali.
-- NOT: ilk surumde bu view vw_TeknikGosterge ve vw_Sinyal'i dogrudan okuyordu.
--      OUTER APPLY her hisse icin vw_Sinyal'i (yani tum window hesabini) bastan
--      calistirdigi icin sorgu ~6.5 sn suruyordu. sp_GunlukYukleme bu hesaplari
--      zaten TeknikGosterge ve Sinyal TABLOLARINA yaziyor; artik onlari okuyorum
--      (indeksli tablolardan okumak ~20 ms).
CREATE OR ALTER VIEW vw_HisseDurum
AS
WITH SonGun AS (
    SELECT f.HisseId, f.Tarih, f.Kapanis, t.SMA20, t.SMA50,
           ROW_NUMBER() OVER (PARTITION BY f.HisseId ORDER BY f.Tarih DESC) AS rn   -- 1 = en son islem gunu
    FROM FiyatGecmisi f
    LEFT JOIN TeknikGosterge t ON t.HisseId = f.HisseId AND t.Tarih = f.Tarih        -- o gunun ortalamalari (ilk 19 gun yok)
)
SELECT
    h.HisseId,
    h.Sembol,
    h.SirketAdi,
    s.SektorAdi,
    g.Tarih          AS SonTarih,
    g.Kapanis        AS SonKapanis,
    g.SMA20,
    g.SMA50,
    CASE WHEN g.SMA20 IS NULL OR g.SMA50 IS NULL THEN N'VERI AZ'
         WHEN g.SMA20 > g.SMA50 THEN N'YUKARI'
         ELSE N'ASAGI'
    END              AS Trend,
    son.SinyalTuru   AS SonSinyal,
    son.Tarih        AS SonSinyalTarihi
FROM Hisse h
JOIN Sektor s ON s.SektorId = h.SektorId
LEFT JOIN SonGun g ON g.HisseId = h.HisseId AND g.rn = 1
OUTER APPLY (                                  -- hissenin en son sinyalini aliyorum (yoksa NULL)
    SELECT TOP 1 sn.SinyalTuru, sn.Tarih
    FROM Sinyal sn                             -- procedure'un doldurdugu tablo (UQ_Sinyal_HisseTarih indeksi kullaniliyor)
    WHERE sn.HisseId = h.HisseId
    ORDER BY sn.Tarih DESC
) son;
GO

-- ---------------------------------------------------------------------
-- 4. ornek kullanim
-- ---------------------------------------------------------------------

-- THYAO'nun son 10 gunluk ortalamalari
SELECT TOP 10 t.Tarih, t.Kapanis, t.SMA20, t.SMA50
FROM vw_TeknikGosterge t
JOIN Hisse h ON h.HisseId = t.HisseId
WHERE h.Sembol = N'THYAO'
ORDER BY t.Tarih DESC;
GO

-- son 30 gunde uretilen sinyaller
SELECT h.Sembol, sn.Tarih, sn.SinyalTuru, sn.Kapanis, sn.SMA20, sn.SMA50
FROM vw_Sinyal sn
JOIN Hisse h ON h.HisseId = sn.HisseId
WHERE sn.Tarih >= DATEADD(DAY, -30, (SELECT MAX(Tarih) FROM FiyatGecmisi))
ORDER BY sn.Tarih DESC, h.Sembol;
GO

-- tum hisselerin ozet durumu
SELECT * FROM vw_HisseDurum ORDER BY SektorAdi, Sembol;
GO
