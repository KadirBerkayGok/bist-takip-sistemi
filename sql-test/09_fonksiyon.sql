-- =====================================================================
-- 09_fonksiyon.sql : kullanici tanimli fonksiyonlar (user-defined function)
--   1. fn_GuncelFiyat     (scalar)            : hissenin guncel fiyati
--   2. fn_PortfoyDegeri   (scalar)            : bir musterinin hisselerinin guncel degeri
--   3. fn_HisseGetiri     (inline table-valued): son N islem gunundeki getiri ozeti
-- scalar fonksiyon TEK deger dondurur, SELECT icinde kolon gibi kullanilir.
-- table-valued fonksiyon TABLO dondurur, FROM / CROSS APPLY ile kullanilir.
-- =====================================================================

USE BistDB_Arkadas;
GO

-- ---------------------------------------------------------------------
-- 1. fn_GuncelFiyat : once canli fiyat (AnlikFiyat), yoksa son kapanis
-- ---------------------------------------------------------------------
CREATE OR ALTER FUNCTION dbo.fn_GuncelFiyat (@HisseId INT)
RETURNS DECIMAL(12,4)                                       -- donus tipi: tek bir fiyat
AS
BEGIN
    RETURN COALESCE(                                        -- ilk NULL olmayan degeri dondur
        (SELECT SonFiyat FROM AnlikFiyat WHERE HisseId = @HisseId),                                -- 1. tercih: canli
        (SELECT TOP 1 Kapanis FROM FiyatGecmisi WHERE HisseId = @HisseId ORDER BY Tarih DESC)     -- 2. tercih: son kapanis
    );
END;
GO

-- ---------------------------------------------------------------------
-- 2. fn_PortfoyDegeri : musterinin elindeki hisselerin bugunku toplam degeri
--    net adet = alislar - satislar (GROUP BY ile hisse basina)
-- ---------------------------------------------------------------------
CREATE OR ALTER FUNCTION dbo.fn_PortfoyDegeri (@KullaniciId INT)
RETURNS DECIMAL(16,2)
AS
BEGIN
    DECLARE @Deger DECIMAL(16,2);                           -- sonucu tutacak degisken

    SELECT @Deger = SUM(x.NetAdet * dbo.fn_GuncelFiyat(x.HisseId))   -- adet x guncel fiyat, hepsinin toplami
    FROM (
        SELECT HisseId,
               SUM(CASE WHEN IslemTuru = N'ALIS' THEN Adet ELSE -Adet END) AS NetAdet   -- alis +, satis -
        FROM PortfoyIslem
        WHERE KullaniciId = @KullaniciId                    -- sadece bu musteri
        GROUP BY HisseId                                    -- hisse basina tek satir
        HAVING SUM(CASE WHEN IslemTuru = N'ALIS' THEN Adet ELSE -Adet END) > 0   -- elde kalmayanlari alma
    ) x;

    RETURN ISNULL(@Deger, 0);                               -- hic hissesi yoksa 0
END;
GO

-- ---------------------------------------------------------------------
-- 3. fn_HisseGetiri : hissenin son @Gun islem gunundeki performansi
--    inline TVF: govdesi tek bir SELECT, sql server bunu view gibi sorguya gomer (hizli)
-- ---------------------------------------------------------------------
CREATE OR ALTER FUNCTION dbo.fn_HisseGetiri (@HisseId INT, @Gun INT)
RETURNS TABLE
AS
RETURN
    WITH Son AS (                                           -- hissenin en yeni @Gun+1 gunu
        SELECT TOP (@Gun + 1) Tarih, Kapanis, Yuksek, Dusuk
        FROM FiyatGecmisi
        WHERE HisseId = @HisseId
        ORDER BY Tarih DESC
    )
    SELECT
        MIN(Tarih)                                                   AS BaslangicTarihi,
        MAX(Tarih)                                                   AS BitisTarihi,
        (SELECT TOP 1 Kapanis FROM Son ORDER BY Tarih ASC)           AS BaslangicFiyati,   -- donemin ilk kapanisi
        (SELECT TOP 1 Kapanis FROM Son ORDER BY Tarih DESC)          AS BitisFiyati,       -- donemin son kapanisi
        CAST(((SELECT TOP 1 Kapanis FROM Son ORDER BY Tarih DESC)
              - (SELECT TOP 1 Kapanis FROM Son ORDER BY Tarih ASC)) * 100.0
             / NULLIF((SELECT TOP 1 Kapanis FROM Son ORDER BY Tarih ASC), 0)
             AS DECIMAL(8,2))                                        AS GetiriYuzde,       -- yuzde degisim
        MAX(Yuksek)                                                  AS EnYuksek,          -- donemin zirvesi
        MIN(Dusuk)                                                   AS EnDusuk,           -- donemin dibi
        COUNT(*) - 1                                                 AS GunSayisi          -- kac islem gunu
    FROM Son;
GO

-- ---------------------------------------------------------------------
-- ornek kullanim
-- ---------------------------------------------------------------------
/*
SELECT dbo.fn_GuncelFiyat(28) AS THYAOFiyat;

SELECT KullaniciAdi, Bakiye,
       dbo.fn_PortfoyDegeri(KullaniciId)          AS HisseDegeri,
       Bakiye + dbo.fn_PortfoyDegeri(KullaniciId) AS ToplamVarlik
FROM Kullanici;

-- CROSS APPLY: her hisse icin fonksiyonu calistirip sonucu yanina ekler
SELECT h.Sembol, g.*
FROM Hisse h
CROSS APPLY dbo.fn_HisseGetiri(h.HisseId, 20) g
ORDER BY g.GetiriYuzde DESC;
*/
