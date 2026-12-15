-- =====================================================================
-- 12_alarm.sql : fiyat alarmlari ve bildirimler
--   FiyatAlarm : musteri "THYAO 300 TL'nin ALTINA duserse haber ver" der
--   Bildirim   : alarm calisinca musteriye dusen mesaj (panelde zil ikonu)
--   trg_AnlikFiyat_Alarm : canli fiyat guncellenince (canli_fiyat.py MERGE)
--                          kosulu saglanan aktif alarmlari bulur, bildirim yazar,
--                          alarmi pasif yapar (bir kez calisir)
-- =====================================================================

USE BistDB_Arkadas;
GO

IF OBJECT_ID(N'dbo.FiyatAlarm', N'U') IS NULL
BEGIN
    CREATE TABLE FiyatAlarm (
        AlarmId          INT IDENTITY(1,1) NOT NULL
                         CONSTRAINT PK_FiyatAlarm PRIMARY KEY,
        KullaniciId      INT NOT NULL                                  -- alarmi kuran musteri
                         CONSTRAINT FK_FiyatAlarm_Kullanici REFERENCES Kullanici(KullaniciId) ON DELETE CASCADE,
        HisseId          INT NOT NULL                                  -- hangi hisse
                         CONSTRAINT FK_FiyatAlarm_Hisse REFERENCES Hisse(HisseId),
        Kosul            NVARCHAR(7) NOT NULL                          -- fiyat hedefin ALTINDA mi USTUNDE mi olunca
                         CONSTRAINT CK_FiyatAlarm_Kosul CHECK (Kosul IN (N'ALTINDA', N'USTUNDE')),
        HedefFiyat       DECIMAL(12,4) NOT NULL
                         CONSTRAINT CK_FiyatAlarm_Hedef CHECK (HedefFiyat > 0),
        Aktif            BIT NOT NULL
                         CONSTRAINT DF_FiyatAlarm_Aktif DEFAULT 1,     -- calisinca 0 oluyor
        OlusturmaZamani  DATETIME NOT NULL
                         CONSTRAINT DF_FiyatAlarm_Olusturma DEFAULT GETDATE(),
        TetiklenmeZamani DATETIME NULL,                                -- ne zaman calisti (calismadiysa NULL)
        TetiklenenFiyat  DECIMAL(12,4) NULL,                           -- calistigi andaki fiyat
        -- tetiklendiyse zamani da dolu olmali (tutarlilik kisiti)
        CONSTRAINT CK_FiyatAlarm_Tetiklenme CHECK (Aktif = 1 OR TetiklenmeZamani IS NOT NULL)
    );
    -- trigger "bu hissenin aktif alarmlari" diye ariyor -> (HisseId, Aktif) indeksi
    CREATE INDEX IX_FiyatAlarm_HisseAktif ON FiyatAlarm (HisseId, Aktif) INCLUDE (Kosul, HedefFiyat);
END
GO

IF OBJECT_ID(N'dbo.Bildirim', N'U') IS NULL
BEGIN
    CREATE TABLE Bildirim (
        BildirimId  INT IDENTITY(1,1) NOT NULL
                    CONSTRAINT PK_Bildirim PRIMARY KEY,
        KullaniciId INT NOT NULL
                    CONSTRAINT FK_Bildirim_Kullanici REFERENCES Kullanici(KullaniciId) ON DELETE CASCADE,
        AlarmId     INT NULL                                           -- hangi alarmdan geldi (baska tur bildirim icin NULL)
                    CONSTRAINT FK_Bildirim_Alarm REFERENCES FiyatAlarm(AlarmId),
        Mesaj       NVARCHAR(200) NOT NULL,
        Zaman       DATETIME NOT NULL
                    CONSTRAINT DF_Bildirim_Zaman DEFAULT GETDATE(),
        Okundu      BIT NOT NULL
                    CONSTRAINT DF_Bildirim_Okundu DEFAULT 0
    );
    CREATE INDEX IX_Bildirim_Kullanici ON Bildirim (KullaniciId, Okundu);   -- "okunmamis bildirim sayisi" icin
END
GO

-- ---------------------------------------------------------------------
-- trigger: AnlikFiyat'a INSERT veya UPDATE gelince alarmlari kontrol et
-- ---------------------------------------------------------------------
CREATE OR ALTER TRIGGER trg_AnlikFiyat_Alarm
ON AnlikFiyat
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    -- calisan alarmlari bir tablo degiskeninde topluyorum (OUTPUT ile)
    DECLARE @Calisan TABLE (AlarmId INT, KullaniciId INT, HisseId INT, Kosul NVARCHAR(7),
                            HedefFiyat DECIMAL(12,4), Fiyat DECIMAL(12,4));

    -- 1. kosulu saglanan aktif alarmlari pasif yap, hangileri oldugunu @Calisan'a yaz
    UPDATE a
    SET Aktif = 0,
        TetiklenmeZamani = GETDATE(),
        TetiklenenFiyat = i.SonFiyat
    OUTPUT inserted.AlarmId, inserted.KullaniciId, inserted.HisseId, inserted.Kosul,
           inserted.HedefFiyat, inserted.TetiklenenFiyat
    INTO @Calisan
    FROM FiyatAlarm a
    JOIN inserted i ON i.HisseId = a.HisseId                    -- sadece fiyati yeni gelen hisseler
    WHERE a.Aktif = 1
      AND (   (a.Kosul = N'ALTINDA' AND i.SonFiyat <= a.HedefFiyat)   -- fiyat hedefin altina indi
           OR (a.Kosul = N'USTUNDE' AND i.SonFiyat >= a.HedefFiyat)); -- fiyat hedefin ustune cikti

    IF NOT EXISTS (SELECT 1 FROM @Calisan) RETURN;              -- calisan alarm yoksa cik

    -- 2. her calisan alarm icin musteriye bildirim
    INSERT INTO Bildirim (KullaniciId, AlarmId, Mesaj)
    SELECT c.KullaniciId, c.AlarmId,
           LEFT(CONCAT(N'🔔 ', h.Sembol, N' ', FORMAT(c.Fiyat, 'N2', 'tr-TR'), N' ₺ oldu: hedef ',
                       FORMAT(c.HedefFiyat, 'N2', 'tr-TR'), N' ₺',
                       CASE c.Kosul WHEN N'ALTINDA' THEN N' altına indi.' ELSE N' üstüne çıktı.' END), 200)
    FROM @Calisan c
    JOIN Hisse h ON h.HisseId = c.HisseId;

    -- 3. ozet log
    INSERT INTO IslemLog (Mesaj)
    SELECT CONCAT(N'trg_AnlikFiyat_Alarm: ', COUNT(*), N' fiyat alarmı çalıştı')
    FROM @Calisan;
END;
GO

-- ---------------------------------------------------------------------
-- test: THYAO icin guncel fiyatin ustunde bir "ALTINDA" alarmi kurup fiyati guncelliyorum
-- ---------------------------------------------------------------------
/*
DECLARE @H INT = (SELECT HisseId FROM Hisse WHERE Sembol = N'THYAO');
INSERT INTO FiyatAlarm (KullaniciId, HisseId, Kosul, HedefFiyat)
VALUES (1, @H, N'ALTINDA', (SELECT SonFiyat + 1 FROM AnlikFiyat WHERE HisseId = @H));

UPDATE AnlikFiyat SET GuncellemeZamani = GETDATE() WHERE HisseId = @H;   -- trigger calisir

SELECT TOP 3 * FROM FiyatAlarm ORDER BY AlarmId DESC;   -- Aktif = 0, TetiklenmeZamani dolu
SELECT TOP 3 * FROM Bildirim ORDER BY BildirimId DESC;  -- "THYAO ... altına indi."
*/
