-- =====================================================================
-- 03_sorgular.sql : temel DML sorgulari (adim 13)
-- SELECT, INSERT, UPDATE, DELETE, JOIN, GROUP BY, HAVING, alt sorgu
-- her sorgunun ciktisinin ekran goruntusu rapora konacak
-- not: once 01, 02 ve fiyat yukleme (02b veya sp_GunlukYukleme) calismis olmali
-- =====================================================================

USE BistDB_Arkadas;                                          -- komutlar BistDB_Arkadas uzerinde calissin
GO

-- =====================================================================
-- A. SELECT
-- =====================================================================

-- A1. basit select: tum sektorleri alfabetik siraliyorum
SELECT SektorId, SektorAdi                           -- sadece iki sutunu getiriyorum
FROM Sektor                                          -- Sektor tablosundan
ORDER BY SektorAdi;                                  -- ada gore A'dan Z'ye siraliyorum
GO

-- A2. where + like: adinda "Banka" gecen sirketler
SELECT Sembol, SirketAdi                             -- sembol ve sirket adini aliyorum
FROM Hisse                                           -- Hisse tablosundan
WHERE SirketAdi LIKE N'%Banka%';                     -- % = herhangi bir metin; icinde "Banka" gecenler
GO

-- A3. top + order by: en yuksek hacimli 10 islem gunu
SELECT TOP 10 h.Sembol, f.Tarih, f.Hacim             -- ilk 10 satiri aliyorum
FROM FiyatGecmisi f                                  -- fiyat gecmisi tablosuna f takma adini verdim
JOIN Hisse h ON h.HisseId = f.HisseId                -- sembolu gostermek icin Hisse ile bagladim
ORDER BY f.Hacim DESC;                               -- hacmi buyukten kucuge siraladim
GO

-- A4. between: THYAO'nun 2026 kasim ayi kapanislari
SELECT f.Tarih, f.Kapanis                            -- tarih ve kapanis
FROM FiyatGecmisi f
JOIN Hisse h ON h.HisseId = f.HisseId
WHERE h.Sembol = N'THYAO'                            -- sadece THYAO
  AND f.Tarih BETWEEN '2026-11-01' AND '2026-11-30'  -- BETWEEN iki ucu da dahil ediyor
ORDER BY f.Tarih;                                    -- eskiden yeniye
GO

-- =====================================================================
-- B. JOIN
-- =====================================================================

-- B1. inner join (3 tablo): hisse + sektor + anlik fiyat
SELECT h.Sembol, s.SektorAdi, a.SonFiyat             -- uc tablodan sutun aliyorum
FROM Hisse h
INNER JOIN Sektor s     ON s.SektorId = h.SektorId   -- her hissenin sektoru (FK uzerinden)
INNER JOIN AnlikFiyat a ON a.HisseId = h.HisseId     -- anlik fiyati olan hisseler (olmayan dusuyor)
ORDER BY s.SektorAdi, h.Sembol;
GO

-- B2. left join: izleme listesine hic eklenmemis hisseler de gorunsun
SELECT h.Sembol, COUNT(i.KullaniciId) AS TakipEdenSayisi   -- COUNT(sutun) NULL'lari saymiyor
FROM Hisse h
LEFT JOIN IzlemeListesi i ON i.HisseId = h.HisseId          -- LEFT: eslesmeyen hisse de gelir, i.* NULL olur
GROUP BY h.Sembol                                           -- her hisse icin bir satir
ORDER BY TakipEdenSayisi DESC, h.Sembol;                    -- en cok takip edilen ustte
GO

-- B3. n-n iliski: hangi kullanici hangi hisseyi takip ediyor
SELECT k.KullaniciAdi, h.Sembol, i.EklenmeTarihi     -- kullanici + hisse + ne zaman eklendi
FROM IzlemeListesi i                                 -- ara (baglanti) tablosu
JOIN Kullanici k ON k.KullaniciId = i.KullaniciId    -- birinci taraf: kullanici
JOIN Hisse h     ON h.HisseId = i.HisseId            -- ikinci taraf: hisse
ORDER BY k.KullaniciAdi;
GO

-- =====================================================================
-- C. GROUP BY ve toplama fonksiyonlari
-- =====================================================================

-- C1. sektor basina hisse sayisi
SELECT s.SektorAdi, COUNT(*) AS HisseSayisi          -- COUNT(*) gruptaki satir sayisi
FROM Hisse h
JOIN Sektor s ON s.SektorId = h.SektorId
GROUP BY s.SektorAdi                                 -- ayni sektor adini tek satira topluyorum
ORDER BY HisseSayisi DESC;
GO

-- C2. her hissenin fiyat istatistikleri (min, max, ortalama, gun sayisi)
SELECT h.Sembol,
       COUNT(*)                         AS GunSayisi,      -- kac gunluk veri var
       MIN(f.Kapanis)                   AS EnDusuk,        -- en dusuk kapanis
       MAX(f.Kapanis)                   AS EnYuksek,       -- en yuksek kapanis
       CAST(AVG(f.Kapanis) AS DECIMAL(12,2)) AS Ortalama,  -- ortalama kapanis (2 haneye yuvarladim)
       SUM(f.Hacim)                     AS ToplamHacim     -- toplam islem hacmi
FROM FiyatGecmisi f
JOIN Hisse h ON h.HisseId = f.HisseId
GROUP BY h.Sembol                                    -- her hisse icin ayri hesap
ORDER BY h.Sembol;
GO

-- C3. aylik ortalama kapanis (tarihe gore gruplama)
SELECT YEAR(f.Tarih) AS Yil, MONTH(f.Tarih) AS Ay,   -- tarihten yil ve ay cikariyorum
       CAST(AVG(f.Kapanis) AS DECIMAL(12,2)) AS OrtalamaKapanis
FROM FiyatGecmisi f
JOIN Hisse h ON h.HisseId = f.HisseId
WHERE h.Sembol = N'GARAN'                            -- tek bir hisse icin
GROUP BY YEAR(f.Tarih), MONTH(f.Tarih)               -- yil + ay ikilisine gore grupluyorum
ORDER BY Yil, Ay;
GO

-- C4. sinyal turune gore sayilar
SELECT SinyalTuru, COUNT(*) AS Adet                  -- AL kac tane, SAT kac tane
FROM Sinyal
GROUP BY SinyalTuru;
GO

-- =====================================================================
-- D. HAVING (gruplara filtre)
-- WHERE satirlari gruplamadan ONCE, HAVING gruplari gruplamadan SONRA eler
-- =====================================================================

-- D1. 2'den fazla hissesi olan sektorler
SELECT s.SektorAdi, COUNT(*) AS HisseSayisi
FROM Hisse h
JOIN Sektor s ON s.SektorId = h.SektorId
GROUP BY s.SektorAdi
HAVING COUNT(*) > 2                                  -- grubun satir sayisina gore filtre
ORDER BY HisseSayisi DESC;
GO

-- D2. ortalama kapanisi 100 TL'den yuksek olan hisseler
SELECT h.Sembol, CAST(AVG(f.Kapanis) AS DECIMAL(12,2)) AS Ortalama
FROM FiyatGecmisi f
JOIN Hisse h ON h.HisseId = f.HisseId
GROUP BY h.Sembol
HAVING AVG(f.Kapanis) > 100                          -- AVG gibi toplama fonksiyonu WHERE'de kullanilamaz, HAVING'de kullanilir
ORDER BY Ortalama DESC;
GO

-- D3. where + having birlikte: son 90 gunde 1'den fazla sinyal uretilen hisseler
SELECT h.Sembol, COUNT(*) AS SinyalSayisi
FROM Sinyal s
JOIN Hisse h ON h.HisseId = s.HisseId
WHERE s.Tarih >= DATEADD(DAY, -90, (SELECT MAX(Tarih) FROM Sinyal))   -- WHERE: once son 90 gunu aliyorum
GROUP BY h.Sembol
HAVING COUNT(*) > 1                                  -- HAVING: sonra 1'den fazla sinyali olanlari
ORDER BY SinyalSayisi DESC;
GO

-- =====================================================================
-- E. ALT SORGU (subquery)
-- =====================================================================

-- E1. where icinde tek deger donduren alt sorgu:
--     son gunku kapanisi, tum hisselerin son gun ortalamasindan yuksek olanlar
SELECT h.Sembol, f.Kapanis
FROM FiyatGecmisi f
JOIN Hisse h ON h.HisseId = f.HisseId
WHERE f.Tarih = (SELECT MAX(Tarih) FROM FiyatGecmisi)            -- alt sorgu 1: en son gun
  AND f.Kapanis > (SELECT AVG(Kapanis) FROM FiyatGecmisi
                   WHERE Tarih = (SELECT MAX(Tarih) FROM FiyatGecmisi))   -- alt sorgu 2: o gunun ortalamasi
ORDER BY f.Kapanis DESC;
GO

-- E2. IN ile alt sorgu: en az bir kullanicinin izledigi hisseler
SELECT Sembol, SirketAdi
FROM Hisse
WHERE HisseId IN (SELECT HisseId FROM IzlemeListesi);            -- alt sorgu bir id listesi donduruyor
GO

-- E3. NOT EXISTS: hic portfoy islemi yapmamis kullanicilar
SELECT k.KullaniciAdi, k.Bakiye
FROM Kullanici k
WHERE NOT EXISTS (SELECT 1 FROM PortfoyIslem p               -- ic sorgu dis sorgudaki k'ye bakiyor (correlated)
                  WHERE p.KullaniciId = k.KullaniciId);      -- eslesen satir yoksa kullanici listelenir
GO

-- E4. select icinde alt sorgu: her hissenin son kapanisi ve son sinyali
SELECT h.Sembol,
       (SELECT TOP 1 f.Kapanis FROM FiyatGecmisi f            -- her satir icin ayri calisan alt sorgu
        WHERE f.HisseId = h.HisseId ORDER BY f.Tarih DESC) AS SonKapanis,
       (SELECT TOP 1 s.SinyalTuru FROM Sinyal s
        WHERE s.HisseId = h.HisseId ORDER BY s.Tarih DESC) AS SonSinyal
FROM Hisse h
ORDER BY h.Sembol;
GO

-- E5. from icinde alt sorgu (turetilmis tablo): sektor bazinda ortalama gunluk degisim
SELECT x.SektorAdi, CAST(AVG(x.DegisimYuzde) AS DECIMAL(8,2)) AS OrtDegisimYuzde
FROM (                                               -- once her hissenin yuzde degisimini hesapliyorum
    SELECT s.SektorAdi,
           (a.SonFiyat - a.OncekiKapanis) * 100.0 / a.OncekiKapanis AS DegisimYuzde
    FROM AnlikFiyat a
    JOIN Hisse h  ON h.HisseId = a.HisseId
    JOIN Sektor s ON s.SektorId = h.SektorId
    WHERE a.OncekiKapanis > 0                        -- sifira bolme olmasin
) AS x                                               -- turetilmis tabloya x adini verdim
GROUP BY x.SektorAdi                                 -- sonra sektore gore ortalamasini aliyorum
ORDER BY OrtDegisimYuzde DESC;
GO

-- =====================================================================
-- F. INSERT, UPDATE, DELETE
-- ayni test kaydi uzerinde: ekle -> guncelle -> sil (veritabani eski haline doner)
-- =====================================================================

-- F1. INSERT: yeni kullanici (Bakiye ve KayitTarihi DEFAULT ile doluyor)
INSERT INTO Kullanici (KullaniciAdi, Eposta)         -- sadece zorunlu sutunlari veriyorum
VALUES (N'test_ogrenci', N'test.ogrenci@bisttakip.com');
SELECT * FROM Kullanici WHERE KullaniciAdi = N'test_ogrenci';   -- Bakiye = 100000 (DEFAULT) gelmeli
GO

-- F2. INSERT ... SELECT: test kullanicisina bankacilik hisselerini izleme listesine ekliyorum
INSERT INTO IzlemeListesi (KullaniciId, HisseId)
SELECT k.KullaniciId, h.HisseId                      -- VALUES yerine bir sorgunun sonucunu ekliyorum
FROM Kullanici k
CROSS JOIN Hisse h                                   -- kullanici x hisse tum eslesmeler
JOIN Sektor s ON s.SektorId = h.SektorId
WHERE k.KullaniciAdi = N'test_ogrenci'
  AND s.SektorAdi = N'Bankacılık';                   -- sadece bankacilik hisseleri
SELECT COUNT(*) AS EklenenIzleme                     -- 6 gelmeli
FROM IzlemeListesi i JOIN Kullanici k ON k.KullaniciId = i.KullaniciId
WHERE k.KullaniciAdi = N'test_ogrenci';
GO

-- F3. UPDATE: bakiyeyi %10 artiriyorum
UPDATE Kullanici
SET Bakiye = Bakiye * 1.10                           -- mevcut degerin uzerine hesap
WHERE KullaniciAdi = N'test_ogrenci';                -- WHERE olmazsa TUM kullanicilar guncellenirdi!
SELECT KullaniciAdi, Bakiye FROM Kullanici WHERE KullaniciAdi = N'test_ogrenci';   -- 110000 gelmeli
GO

-- F4. UPDATE + JOIN: test kullanicisinin izleme tarihlerini bugune cekiyorum
UPDATE i
SET i.EklenmeTarihi = GETDATE()                      -- simdiki zaman
FROM IzlemeListesi i
JOIN Kullanici k ON k.KullaniciId = i.KullaniciId    -- hangi satirlarin guncellenecegini join ile buluyorum
WHERE k.KullaniciAdi = N'test_ogrenci';
GO

-- F5. DELETE: once bagli izleme kayitlarini, sonra kullaniciyi siliyorum
--     (once kullaniciyi silmeye calissaydim FK_IzlemeListesi_Kullanici hata verirdi)
DELETE i
FROM IzlemeListesi i
JOIN Kullanici k ON k.KullaniciId = i.KullaniciId
WHERE k.KullaniciAdi = N'test_ogrenci';

DELETE FROM Kullanici WHERE KullaniciAdi = N'test_ogrenci';
SELECT COUNT(*) AS KalanTestKaydi FROM Kullanici WHERE KullaniciAdi = N'test_ogrenci';   -- 0 gelmeli
GO
