-- =====================================================================
-- 15_final_rapor_sorgulari.sql : final raporunun 8. sorusundaki 5 sorgu
-- her sorgu en az 3 tabloyu JOIN ile birlestiriyor, aggregate fonksiyon
-- kullaniyor ve GROUP BY + HAVING iceriyor. sunumda SSMS'te tek tek
-- secip F5 ile calistirilacak.
-- =====================================================================

USE BistDB;
GO

-- ---------------------------------------------------------------------
-- Sorgu 1: sektor bazinda fiyat ozeti
-- Sektor + Hisse + FiyatGecmisi. en az 2 hissesi olan sektorlerde
-- hisse sayisi, gun sayisi, ortalama / en yuksek / en dusuk kapanis
-- ---------------------------------------------------------------------
SELECT s.SektorAdi,
       COUNT(DISTINCT h.HisseId)     AS HisseSayisi,
       COUNT(*)                      AS FiyatKaydi,
       CAST(AVG(f.Kapanis) AS DECIMAL(12,2)) AS OrtKapanis,
       MAX(f.Yuksek)                 AS EnYuksek,
       MIN(f.Dusuk)                  AS EnDusuk
FROM Sektor s
JOIN Hisse h        ON h.SektorId = s.SektorId
JOIN FiyatGecmisi f ON f.HisseId  = h.HisseId
GROUP BY s.SektorAdi
HAVING COUNT(DISTINCT h.HisseId) >= 2
ORDER BY OrtKapanis DESC;
GO

-- ---------------------------------------------------------------------
-- Sorgu 2: sektorlere gore AL / SAT sinyal sayilari
-- Sinyal + Hisse + Sektor. 10'dan fazla sinyal uretilen gruplar
-- ---------------------------------------------------------------------
SELECT s.SektorAdi,
       g.SinyalTuru,
       COUNT(*)                 AS SinyalSayisi,
       COUNT(DISTINCT g.HisseId) AS HisseSayisi,
       MIN(g.Tarih)             AS IlkSinyal,
       MAX(g.Tarih)             AS SonSinyal
FROM Sinyal g
JOIN Hisse h  ON h.HisseId  = g.HisseId
JOIN Sektor s ON s.SektorId = h.SektorId
GROUP BY s.SektorAdi, g.SinyalTuru
HAVING COUNT(*) > 10
ORDER BY s.SektorAdi, g.SinyalTuru;
GO

-- ---------------------------------------------------------------------
-- Sorgu 3: kullanicilarin portfoy islem ozeti
-- Kullanici + PortfoyIslem + Hisse. toplam alis / satis tutari,
-- islem yaptigi farkli hisse sayisi; en az 1 alisi olanlar
-- ---------------------------------------------------------------------
SELECT k.KullaniciAdi,
       COUNT(*)                   AS IslemSayisi,
       COUNT(DISTINCT p.HisseId)  AS FarkliHisse,
       SUM(CASE WHEN p.IslemTuru = N'ALIS'  THEN p.Adet * p.Fiyat ELSE 0 END) AS ToplamAlis,
       SUM(CASE WHEN p.IslemTuru = N'SATIS' THEN p.Adet * p.Fiyat ELSE 0 END) AS ToplamSatis,
       MAX(p.IslemZamani)         AS SonIslem
FROM Kullanici k
JOIN PortfoyIslem p ON p.KullaniciId = k.KullaniciId
JOIN Hisse h        ON h.HisseId     = p.HisseId
GROUP BY k.KullaniciAdi
HAVING SUM(CASE WHEN p.IslemTuru = N'ALIS' THEN 1 ELSE 0 END) >= 1
ORDER BY ToplamAlis DESC;
GO

-- ---------------------------------------------------------------------
-- Sorgu 4: kapanisi SMA50'nin uzerinde kalan gun orani (trend gucu)
-- Hisse + Sektor + FiyatGecmisi + TeknikGosterge. gunlerin %60'indan
-- fazlasinda 50 gunluk ortalamanin uzerinde kapanan hisseler
-- ---------------------------------------------------------------------
SELECT h.Sembol,
       s.SektorAdi,
       COUNT(*) AS GunSayisi,
       SUM(CASE WHEN f.Kapanis > t.SMA50 THEN 1 ELSE 0 END) AS UstundeGun,
       CAST(100.0 * SUM(CASE WHEN f.Kapanis > t.SMA50 THEN 1 ELSE 0 END) / COUNT(*) AS DECIMAL(5,1)) AS UstundeYuzde,
       CAST(AVG(f.Kapanis - t.SMA50) AS DECIMAL(10,2)) AS OrtFark
FROM Hisse h
JOIN Sektor s         ON s.SektorId = h.SektorId
JOIN FiyatGecmisi f   ON f.HisseId  = h.HisseId
JOIN TeknikGosterge t ON t.HisseId  = f.HisseId AND t.Tarih = f.Tarih
WHERE t.SMA50 IS NOT NULL
GROUP BY h.Sembol, s.SektorAdi
HAVING 100.0 * SUM(CASE WHEN f.Kapanis > t.SMA50 THEN 1 ELSE 0 END) / COUNT(*) > 60
ORDER BY UstundeYuzde DESC;
GO

-- ---------------------------------------------------------------------
-- Sorgu 5: son 30 islem gununde ortalamanin uzerinde hacim gorenler
-- Hisse + Sektor + FiyatGecmisi. HAVING icinde alt sorgu ile tum
-- hisselerin ortalama hacmiyle karsilastiriliyor
-- ---------------------------------------------------------------------
DECLARE @Baslangic DATE = (SELECT DATEADD(DAY, -30, MAX(Tarih)) FROM FiyatGecmisi);

SELECT h.Sembol,
       s.SektorAdi,
       COUNT(*)              AS GunSayisi,
       SUM(f.Hacim)          AS ToplamHacim,
       AVG(f.Hacim)          AS OrtHacim,
       CAST(100.0 * (MAX(f.Kapanis) - MIN(f.Kapanis)) / MIN(f.Kapanis) AS DECIMAL(6,2)) AS FiyatAraligiYuzde
FROM Hisse h
JOIN Sektor s       ON s.SektorId = h.SektorId
JOIN FiyatGecmisi f ON f.HisseId  = h.HisseId
WHERE f.Tarih > @Baslangic
GROUP BY h.Sembol, s.SektorAdi
HAVING AVG(f.Hacim) > (SELECT AVG(Hacim) FROM FiyatGecmisi WHERE Tarih > @Baslangic)
ORDER BY OrtHacim DESC;
GO
