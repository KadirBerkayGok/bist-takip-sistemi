-- =====================================================================
-- 13_gostergeler.sql : window function vitrini
--   1. vw_GelismisGosterge : RSI(14), Bollinger bantlari, 52 haftalik zirve / dip
--   2. vw_SektorSiralama   : sektor icinde 20 gunluk getiriye gore RANK()
--   3. vw_SinyalBasari     : sinyalden 20 islem gunu sonra fiyat ne oldu (LEAD)
-- window function'lar ic ice yazilamadigi icin (AVG(LAG(...)) olmaz)
-- hesabi CTE katmanlarina boluyorum: her katman bir oncekinin sonucunu kullaniyor.
-- =====================================================================

USE BistDB_Arkadas;
GO

-- ---------------------------------------------------------------------
-- 1. vw_GelismisGosterge
--   RSI (Relative Strength Index, 14 gun):
--     fark = bugunku kapanis - dunku kapanis            (LAG)
--     kazanc = fark > 0 ise fark, kayip = fark < 0 ise -fark
--     ortalama kazanc / kayip = son 14 gunun ortalamasi (SUM OVER ... / 14)
--     RSI = 100 - 100 / (1 + ortKazanc / ortKayip)       70 ustu "asiri alim", 30 alti "asiri satim"
--   Bollinger: SMA20 +- 2 x standart sapma(20)           (STDEVP OVER)
--   52 hafta: son 252 islem gununun en yuksek / en dusuk kapanisi (MAX / MIN OVER)
-- ---------------------------------------------------------------------
CREATE OR ALTER VIEW vw_GelismisGosterge
AS
WITH Fark AS (                                                     -- katman 1: gunluk fark
    SELECT HisseId, Tarih, Kapanis,
           Kapanis - LAG(Kapanis) OVER (PARTITION BY HisseId ORDER BY Tarih) AS GunlukFark   -- ilk gun NULL
    FROM FiyatGecmisi
),
KazancKayip AS (                                                   -- katman 2: farki ikiye ayir
    SELECT HisseId, Tarih, Kapanis, GunlukFark,
           CASE WHEN GunlukFark > 0 THEN GunlukFark ELSE 0 END  AS Kazanc,
           CASE WHEN GunlukFark < 0 THEN -GunlukFark ELSE 0 END AS Kayip
    FROM Fark
),
Pencereler AS (                                                    -- katman 3: kayan pencere hesaplari
    SELECT HisseId, Tarih, Kapanis,
           SUM(Kazanc) OVER w14 / 14.0                AS OrtKazanc,     -- son 14 gunun ortalama kazanci
           SUM(Kayip)  OVER w14 / 14.0                AS OrtKayip,      -- son 14 gunun ortalama kaybi
           COUNT(GunlukFark) OVER w14                 AS FarkSayisi,    -- 14 gun dolmus mu
           AVG(Kapanis) OVER w20                      AS Ort20,         -- 20 gunluk ortalama (orta bant)
           STDEVP(Kapanis) OVER w20                   AS Sapma20,       -- 20 gunluk standart sapma
           COUNT(*) OVER w20                          AS GunSayisi20,
           MAX(Kapanis) OVER w252                     AS Yuksek52H,     -- 52 hafta ~ 252 islem gunu
           MIN(Kapanis) OVER w252                     AS Dusuk52H
    FROM KazancKayip
    -- WINDOW: ayni pencere tanimini tekrar tekrar yazmamak icin (SQL Server 2022+)
    WINDOW w14  AS (PARTITION BY HisseId ORDER BY Tarih ROWS BETWEEN 13 PRECEDING AND CURRENT ROW),
           w20  AS (PARTITION BY HisseId ORDER BY Tarih ROWS BETWEEN 19 PRECEDING AND CURRENT ROW),
           w252 AS (PARTITION BY HisseId ORDER BY Tarih ROWS BETWEEN 251 PRECEDING AND CURRENT ROW)
)
SELECT
    HisseId, Tarih, Kapanis,
    CAST(CASE WHEN FarkSayisi < 14 THEN NULL                       -- yeterli veri yok
              WHEN OrtKayip = 0 THEN 100                           -- hic kayip yoksa RSI 100
              ELSE 100 - 100 / (1 + OrtKazanc / OrtKayip)
         END AS DECIMAL(6,2))                                       AS RSI14,
    CAST(CASE WHEN GunSayisi20 = 20 THEN Ort20 + 2 * Sapma20 END AS DECIMAL(12,4)) AS BollingerUst,
    CAST(CASE WHEN GunSayisi20 = 20 THEN Ort20 END AS DECIMAL(12,4))               AS BollingerOrta,
    CAST(CASE WHEN GunSayisi20 = 20 THEN Ort20 - 2 * Sapma20 END AS DECIMAL(12,4)) AS BollingerAlt,
    Yuksek52H,
    Dusuk52H
FROM Pencereler;
GO

-- ---------------------------------------------------------------------
-- 2. vw_SektorSiralama : her hissenin 20 gunluk getirisi ve sektor icindeki sirasi
--    RANK()       : esitlikte ayni sirayi verir, sonraki sirayi atlar (1,1,3)
--    PARTITION BY : sira her sektorde 1'den basliyor
-- ---------------------------------------------------------------------
CREATE OR ALTER VIEW vw_SektorSiralama
AS
SELECT
    s.SektorAdi,
    h.HisseId,
    h.Sembol,
    g.GetiriYuzde AS Getiri20Gun,
    RANK() OVER (PARTITION BY s.SektorId ORDER BY g.GetiriYuzde DESC) AS SektorIciSira,   -- sektorunde kacinci
    COUNT(*) OVER (PARTITION BY s.SektorId)                           AS SektordekiHisse, -- sektorde kac hisse var
    RANK() OVER (ORDER BY g.GetiriYuzde DESC)                         AS GenelSira        -- tum piyasada kacinci
FROM Hisse h
JOIN Sektor s ON s.SektorId = h.SektorId
CROSS APPLY dbo.fn_HisseGetiri(h.HisseId, 20) g                     -- 09_fonksiyon.sql
WHERE g.GetiriYuzde IS NOT NULL;                                    -- fiyat gecmisi olmayan hisseler haric
GO

-- ---------------------------------------------------------------------
-- 3. vw_SinyalBasari : strateji ise yariyor mu?
--    LEAD(Kapanis, 20) = 20 islem gunu SONRAKI kapanis (LAG'in tersi, ileriye bakar)
--    AL sinyalinden sonra fiyat yukseldiyse, SAT sinyalinden sonra dustuyse "basarili"
-- ---------------------------------------------------------------------
CREATE OR ALTER VIEW vw_SinyalBasari
AS
WITH Ileri AS (
    SELECT HisseId, Tarih, Kapanis,
           LEAD(Kapanis, 20) OVER (PARTITION BY HisseId ORDER BY Tarih) AS Kapanis20Sonra,   -- 20 gun sonraki fiyat
           LEAD(Tarih, 20)   OVER (PARTITION BY HisseId ORDER BY Tarih) AS Tarih20Sonra
    FROM FiyatGecmisi
)
SELECT
    sn.SinyalId,
    sn.HisseId,
    h.Sembol,
    sk.SektorAdi,
    sn.Tarih,
    sn.SinyalTuru,
    i.Kapanis          AS SinyalFiyati,
    i.Kapanis20Sonra,
    i.Tarih20Sonra,
    CAST((i.Kapanis20Sonra - i.Kapanis) * 100.0 / i.Kapanis AS DECIMAL(8,2)) AS Getiri20Gun,
    CASE WHEN i.Kapanis20Sonra IS NULL THEN NULL                    -- henuz 20 gun gecmedi
         WHEN sn.SinyalTuru = N'AL'  AND i.Kapanis20Sonra > i.Kapanis THEN 1
         WHEN sn.SinyalTuru = N'SAT' AND i.Kapanis20Sonra < i.Kapanis THEN 1
         ELSE 0
    END AS Basarili
FROM Sinyal sn
JOIN Ileri  i  ON i.HisseId = sn.HisseId AND i.Tarih = sn.Tarih
JOIN Hisse  h  ON h.HisseId = sn.HisseId
JOIN Sektor sk ON sk.SektorId = h.SektorId;
GO

-- ---------------------------------------------------------------------
-- ornek raporlar
-- ---------------------------------------------------------------------
/*
-- RSI'a gore asiri alim / satim durumundaki hisseler (son gun)
SELECT h.Sembol, g.Tarih, g.Kapanis, g.RSI14,
       CASE WHEN g.RSI14 >= 70 THEN N'Aşırı alım' WHEN g.RSI14 <= 30 THEN N'Aşırı satım' ELSE N'Normal' END AS Durum
FROM (SELECT *, ROW_NUMBER() OVER (PARTITION BY HisseId ORDER BY Tarih DESC) AS rn FROM vw_GelismisGosterge) g
JOIN Hisse h ON h.HisseId = g.HisseId
WHERE g.rn = 1
ORDER BY g.RSI14 DESC;

-- sinyal turune gore basari orani
SELECT SinyalTuru, COUNT(*) AS Sinyal, SUM(Basarili) AS Basarili,
       CAST(AVG(CAST(Basarili AS DECIMAL(5,2))) * 100 AS DECIMAL(5,1)) AS BasariYuzde,
       CAST(AVG(Getiri20Gun) AS DECIMAL(6,2)) AS OrtGetiri
FROM vw_SinyalBasari
WHERE Basarili IS NOT NULL
GROUP BY SinyalTuru;
*/
