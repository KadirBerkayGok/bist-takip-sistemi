-- =====================================================================
-- 10_bakiye_trigger.sql : bakiyenin otomatik guncellenmesi ve denetim (audit)
--   1. BakiyeGecmisi tablosu       : bakiye her degistiginde eski / yeni deger
--   2. trg_PortfoyIslem_Bakiye     : PortfoyIslem'e INSERT / UPDATE / DELETE
--                                    gelince Kullanici.Bakiye'yi duzeltir
--   3. trg_Kullanici_BakiyeGecmisi : Kullanici.Bakiye degisince BakiyeGecmisi'ne yazar
-- trigger icinde iki sanal tablo var:
--   inserted = komuttan SONRAKI satirlar (INSERT ve UPDATE'te dolu)
--   deleted  = komuttan ONCEKI satirlar  (DELETE ve UPDATE'te dolu)
-- UPDATE = eski satirin silinip yenisinin eklenmesi gibi dusunulur: ikisi de dolu.
-- =====================================================================

USE BistDB_Arkadas;
GO

-- ---------------------------------------------------------------------
-- 1. denetim tablosu
-- ---------------------------------------------------------------------
IF OBJECT_ID(N'dbo.BakiyeGecmisi', N'U') IS NULL
BEGIN
    CREATE TABLE BakiyeGecmisi (
        KayitId     INT IDENTITY(1,1) NOT NULL
                    CONSTRAINT PK_BakiyeGecmisi PRIMARY KEY,
        KullaniciId INT NOT NULL                                     -- bakiyesi degisen kullanici
                    CONSTRAINT FK_BakiyeGecmisi_Kullanici REFERENCES Kullanici(KullaniciId)
                    ON DELETE CASCADE,                               -- kullanici silinirse gecmisi de silinsin
        EskiBakiye  DECIMAL(14,2) NOT NULL,                          -- deleted tablosundan
        YeniBakiye  DECIMAL(14,2) NOT NULL,                          -- inserted tablosundan
        Fark        AS (YeniBakiye - EskiBakiye),                    -- hesaplanan (computed) kolon, saklanmiyor
        Kaynak      NVARCHAR(100) NOT NULL,                          -- degisikligi ne yapti (prosedur / elle / ...)
        Degistiren  NVARCHAR(100) NOT NULL,                          -- kim yapti (web kullanicisi ya da sql girisi)
        Zaman       DATETIME NOT NULL
                    CONSTRAINT DF_BakiyeGecmisi_Zaman DEFAULT GETDATE()
    );
    CREATE INDEX IX_BakiyeGecmisi_Kullanici ON BakiyeGecmisi (KullaniciId, Zaman DESC);   -- "bu kullanicinin gecmisi" sorgusu icin
END
GO

-- ---------------------------------------------------------------------
-- 2. islem kaydi degisince bakiyeyi otomatik guncelle
--    ALIS -> para cikar (-adet*fiyat), SATIS -> para girer (+adet*fiyat)
--    net etki = yeni satirlarin etkisi (inserted) - eski satirlarin etkisi (deleted)
-- ---------------------------------------------------------------------
CREATE OR ALTER TRIGGER trg_PortfoyIslem_Bakiye
ON PortfoyIslem
AFTER INSERT, UPDATE, DELETE                       -- uc komutta da calisiyor
AS
BEGIN
    SET NOCOUNT ON;

    -- bakiye gecmisinde "kaynak" olarak gorunsun (prosedur kendi adini yazdiysa onu koruyorum)
    DECLARE @Ayarladim BIT = 0;
    IF SESSION_CONTEXT(N'kaynak') IS NULL
    BEGIN
        EXEC sp_set_session_context N'kaynak', N'PortfoyIslem trigger';
        SET @Ayarladim = 1;                        -- is bitince geri temizleyecegim
    END

    UPDATE k
    SET Bakiye = k.Bakiye + e.NetEtki              -- CK_Kullanici_Bakiye: eksiye duserse hata -> tum komut geri alinir
    FROM Kullanici k
    JOIN (
        SELECT KullaniciId, SUM(Etki) AS NetEtki   -- kullanici basina toplam etki (cok satirli komutlar icin)
        FROM (
            SELECT KullaniciId,
                   CASE WHEN IslemTuru = N'ALIS' THEN -1 ELSE 1 END * Adet * Fiyat AS Etki    -- yeni hal: uygula
            FROM inserted
            UNION ALL
            SELECT KullaniciId,
                   CASE WHEN IslemTuru = N'ALIS' THEN 1 ELSE -1 END * Adet * Fiyat           -- eski hal: geri al (ters isaret)
            FROM deleted
        ) etkiler
        GROUP BY KullaniciId
    ) e ON e.KullaniciId = k.KullaniciId
    WHERE e.NetEtki <> 0;                          -- degismeyen kullaniciyi bosuna guncelleme

    IF @Ayarladim = 1
        EXEC sp_set_session_context N'kaynak', NULL;   -- sonraki elle guncellemeler yanlis etiketlenmesin
END;
GO

-- ---------------------------------------------------------------------
-- 3. bakiye degisikliklerini kaydet (audit)
--    inserted ile deleted'i KullaniciId uzerinden eslestirip
--    sadece Bakiye'si gercekten degisen satirlari yaziyorum
-- ---------------------------------------------------------------------
CREATE OR ALTER TRIGGER trg_Kullanici_BakiyeGecmisi
ON Kullanici
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT UPDATE(Bakiye) RETURN;                  -- UPDATE komutu Bakiye kolonuna hic dokunmadiysa cik

    INSERT INTO BakiyeGecmisi (KullaniciId, EskiBakiye, YeniBakiye, Kaynak, Degistiren)
    SELECT i.KullaniciId,
           d.Bakiye,                               -- onceki deger
           i.Bakiye,                               -- sonraki deger
           ISNULL(CAST(SESSION_CONTEXT(N'kaynak') AS NVARCHAR(100)), N'elle guncelleme'),   -- prosedur / trigger / elle
           ISNULL(CAST(SESSION_CONTEXT(N'kullanici') AS NVARCHAR(100)), SUSER_SNAME())      -- web kullanicisi yoksa sql girisi
    FROM inserted i
    JOIN deleted d ON d.KullaniciId = i.KullaniciId
    WHERE i.Bakiye <> d.Bakiye;                    -- ayni kalanlari yazma
END;
GO

-- ---------------------------------------------------------------------
-- test
-- ---------------------------------------------------------------------
/*
DECLARE @K INT = (SELECT TOP 1 KullaniciId FROM Kullanici ORDER BY KullaniciId);
SELECT Bakiye AS Once FROM Kullanici WHERE KullaniciId = @K;

INSERT INTO PortfoyIslem (KullaniciId, HisseId, IslemTuru, Adet, Fiyat) VALUES (@K, 1, N'ALIS', 10, 100);   -- -1000
SELECT Bakiye AS AlistanSonra FROM Kullanici WHERE KullaniciId = @K;

DELETE FROM PortfoyIslem WHERE KullaniciId = @K AND Adet = 10 AND Fiyat = 100;                             -- +1000 geri
SELECT Bakiye AS SildiktenSonra FROM Kullanici WHERE KullaniciId = @K;

SELECT TOP 5 * FROM BakiyeGecmisi ORDER BY KayitId DESC;   -- iki kayit: -1000 ve +1000
*/
