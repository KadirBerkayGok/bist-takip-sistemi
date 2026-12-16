USE BistDB_Arkadas;
GO

-- 1. Sektorlere gore fiyat ozeti
SELECT s.SektorAdi,
       COUNT(DISTINCT h.HisseId) AS HisseSayisi,
       COUNT(*) AS FiyatKaydi,
       CAST(AVG(f.Kapanis) AS DECIMAL(12,2)) AS OrtKapanis,
       MAX(f.Yuksek) AS EnYuksek,
       MIN(f.Dusuk) AS EnDusuk
FROM Sektor s
JOIN Hisse h ON h.SektorId = s.SektorId
JOIN FiyatGecmisi f ON f.HisseId = h.HisseId
GROUP BY s.SektorAdi
HAVING COUNT(DISTINCT h.HisseId) >= 2
ORDER BY OrtKapanis DESC;
GO

-- 2. Sektorlere gore AL / SAT sinyali sayisi
SELECT s.SektorAdi, g.SinyalTuru,
       COUNT(*) AS SinyalSayisi,
       COUNT(DISTINCT g.HisseId) AS HisseSayisi,
       MIN(g.Tarih) AS IlkSinyal,
       MAX(g.Tarih) AS SonSinyal
FROM Sinyal g
JOIN Hisse h ON h.HisseId = g.HisseId
JOIN Sektor s ON s.SektorId = h.SektorId
GROUP BY s.SektorAdi, g.SinyalTuru
HAVING COUNT(*) > 10
ORDER BY s.SektorAdi, g.SinyalTuru;
GO

-- 3. Musterilerin alim / satim ozeti
SELECT k.KullaniciAdi,
       COUNT(*) AS IslemSayisi,
       COUNT(DISTINCT h.HisseId) AS FarkliHisse,
       SUM(CASE WHEN p.IslemTuru = N'ALIS' THEN p.Adet * p.Fiyat ELSE 0 END) AS ToplamAlis,
       SUM(CASE WHEN p.IslemTuru = N'SATIS' THEN p.Adet * p.Fiyat ELSE 0 END) AS ToplamSatis,
       MAX(p.IslemZamani) AS SonIslem
FROM Kullanici k
JOIN PortfoyIslem p ON p.KullaniciId = k.KullaniciId
JOIN Hisse h ON h.HisseId = p.HisseId
GROUP BY k.KullaniciAdi
HAVING SUM(CASE WHEN p.IslemTuru = N'ALIS' THEN 1 ELSE 0 END) >= 1
ORDER BY ToplamAlis DESC;
GO

-- 4. Fiyati uzun sure SMA50 uzerinde kalan hisseler
SELECT h.Sembol, s.SektorAdi,
       COUNT(*) AS GunSayisi,
       SUM(CASE WHEN f.Kapanis > t.SMA50 THEN 1 ELSE 0 END) AS UstundeGun,
       CAST(100.0 * SUM(CASE WHEN f.Kapanis > t.SMA50 THEN 1 ELSE 0 END)
            / COUNT(*) AS DECIMAL(5,1)) AS UstundeYuzde,
       CAST(AVG(f.Kapanis - t.SMA50) AS DECIMAL(10,2)) AS OrtFark
FROM Hisse h
JOIN Sektor s ON s.SektorId = h.SektorId
JOIN FiyatGecmisi f ON f.HisseId = h.HisseId
JOIN TeknikGosterge t ON t.HisseId = f.HisseId AND t.Tarih = f.Tarih
WHERE t.SMA50 IS NOT NULL
GROUP BY h.Sembol, s.SektorAdi
HAVING AVG(f.Hacim) > (
    SELECT AVG(Hacim) FROM FiyatGecmisi WHERE Tarih > @Baslangic
)
ORDER BY OrtHacim DESC;
GO
HAVING 100.0 * SUM(CASE WHEN f.Kapanis > t.SMA50 THEN 1 ELSE 0 END) / COUNT(*) > 60
ORDER BY UstundeYuzde DESC;
GO

-- 5. Son 30 gunde ortalamanin ustunde hacme sahip hisseler
DECLARE @Baslangic DATE =
    (SELECT DATEADD(DAY, -30, MAX(Tarih)) FROM FiyatGecmisi);

SELECT h.Sembol, s.SektorAdi,
       COUNT(*) AS GunSayisi,
       SUM(f.Hacim) AS ToplamHacim,
       AVG(f.Hacim) AS OrtHacim,
       CAST(100.0 * (MAX(f.Kapanis) - MIN(f.Kapanis)) / MIN(f.Kapanis)
            AS DECIMAL(6,2)) AS FiyatAraligiYuzde
FROM Hisse h
JOIN Sektor s ON s.SektorId = h.SektorId
JOIN FiyatGecmisi f ON f.HisseId = h.HisseId
WHERE f.Tarih > @Baslangic
GROUP BY h.Sembol, s.SektorAdi
