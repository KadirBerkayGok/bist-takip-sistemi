
USE BistDB;
GO

-- Anlik fiyat tablosunun genisletilmesi

IF COL_LENGTH('dbo.AnlikFiyat', 'PiyasaZamani') IS NULL
    ALTER TABLE dbo.AnlikFiyat
    ADD PiyasaZamani DATETIMEOFFSET NULL;
GO

IF COL_LENGTH('dbo.AnlikFiyat', 'GunlukAcilis') IS NULL
    ALTER TABLE dbo.AnlikFiyat
    ADD GunlukAcilis DECIMAL(12,4) NULL;
GO

IF COL_LENGTH('dbo.AnlikFiyat', 'GunlukYuksek') IS NULL
    ALTER TABLE dbo.AnlikFiyat
    ADD GunlukYuksek DECIMAL(12,4) NULL;
GO

IF COL_LENGTH('dbo.AnlikFiyat', 'GunlukDusuk') IS NULL
    ALTER TABLE dbo.AnlikFiyat
    ADD GunlukDusuk DECIMAL(12,4) NULL;
GO

IF COL_LENGTH('dbo.AnlikFiyat', 'GunlukHacim') IS NULL
    ALTER TABLE dbo.AnlikFiyat
    ADD GunlukHacim BIGINT NULL;
GO

-- Gun ici fiyat hareketleri

IF OBJECT_ID('dbo.GunIciFiyat', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.GunIciFiyat
    (
        GunIciFiyatId BIGINT IDENTITY(1,1)
            PRIMARY KEY,

        HisseId INT NOT NULL,
        Zaman DATETIMEOFFSET NOT NULL,

        Acilis DECIMAL(12,4) NOT NULL,
        Yuksek DECIMAL(12,4) NOT NULL,
        Dusuk DECIMAL(12,4) NOT NULL,
        Kapanis DECIMAL(12,4) NOT NULL,

        Hacim BIGINT NOT NULL DEFAULT 0,

        CONSTRAINT FK_GunIciFiyat_Hisse
            FOREIGN KEY (HisseId)
            REFERENCES dbo.Hisse(HisseId),

        CONSTRAINT UQ_GunIciFiyat
            UNIQUE (HisseId, Zaman),

        CONSTRAINT CK_GunIciFiyat_Fiyat
            CHECK (
                Acilis > 0 AND
                Kapanis > 0 AND
                Dusuk > 0 AND
                Yuksek >= Dusuk AND
                Yuksek >= Acilis AND
                Yuksek >= Kapanis AND
                Dusuk <= Acilis AND
                Dusuk <= Kapanis
            ),

        CONSTRAINT CK_GunIciFiyat_Hacim
            CHECK (Hacim >= 0)
    );
END;
GO

-- Veri servisi izleme tablosu

IF OBJECT_ID('dbo.VeriServisDurumu', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.VeriServisDurumu
    (
        ServisAdi NVARCHAR(50) PRIMARY KEY,

        Durum NVARCHAR(20) NOT NULL,

        SonCalisma DATETIMEOFFSET NULL,

        SonBasariliCalisma DATETIMEOFFSET NULL,

        SonrakiCalisma DATETIMEOFFSET NULL,

        BasariliHisseSayisi INT NOT NULL DEFAULT 0,

        BasarisizHisseSayisi INT NOT NULL DEFAULT 0,

        IslenenKayitSayisi INT NOT NULL DEFAULT 0,

        HataMesaji NVARCHAR(1000) NULL
    );
END;
GO

IF NOT EXISTS
(
    SELECT 1 FROM dbo.VeriServisDurumu
    WHERE ServisAdi = 'MarketDataService'
)
BEGIN
    INSERT INTO dbo.VeriServisDurumu
        (ServisAdi, Durum)
    VALUES
        ('MarketDataService', 'BEKLIYOR');
END;
GO

-- Performans indeksleri

IF NOT EXISTS
(
    SELECT 1 FROM sys.indexes
    WHERE name = 'IX_GunIciFiyat_Zaman'
      AND object_id = OBJECT_ID('dbo.GunIciFiyat')
)
BEGIN
    CREATE INDEX IX_GunIciFiyat_Zaman
    ON dbo.GunIciFiyat(Zaman DESC, HisseId);
END;
GO

SELECT name AS TabloAdi
FROM sys.tables
ORDER BY name;
GO
