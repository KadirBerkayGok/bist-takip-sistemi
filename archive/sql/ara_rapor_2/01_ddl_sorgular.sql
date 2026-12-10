-- =====================================================================
-- 01_ddl_sorgular.sql : ara rapor 2 kapsaminda yazdigim ddl sorgular
-- =====================================================================

-- 1. veritabani olusturma
-- bistdb daha once olusturulmadiysa sifirdan aciyorum
IF DB_ID('BistDB') IS NULL
    CREATE DATABASE BistDB;
GO

-- bundan sonraki komutlar bistdb icinde calissin diye secim yapiyorum
USE BistDB;
GO

-- 2. sektor tablosu
-- hisselerin bagli oldugu sektorleri tutuyorum, ayni sektor tekrar etmesin diye unique koydum
CREATE TABLE Sektor (
    SektorId  INT IDENTITY(1,1) NOT NULL
              CONSTRAINT PK_Sektor PRIMARY KEY,
    SektorAdi NVARCHAR(50) NOT NULL
              CONSTRAINT UQ_Sektor_SektorAdi UNIQUE
);
GO

-- 3. hisse tablosu
-- borsa kodlari tekil olsun diye unique, her hisse bir sektore baglansin diye fk tanimladim
CREATE TABLE Hisse (
    HisseId   INT IDENTITY(1,1) NOT NULL
              CONSTRAINT PK_Hisse PRIMARY KEY,
    Sembol    NVARCHAR(10) NOT NULL
              CONSTRAINT UQ_Hisse_Sembol UNIQUE,
    SirketAdi NVARCHAR(100) NOT NULL,
    SektorId  INT NOT NULL
              CONSTRAINT FK_Hisse_Sektor REFERENCES Sektor(SektorId)
);
GO

-- 4. kullanici tablosu
-- yeni gelen kullaniciya otomatik 100.000 tl bakiye verdim, bakiye eksiye dusmesin diye check ekledim
CREATE TABLE Kullanici (
    KullaniciId  INT IDENTITY(1,1) NOT NULL
                 CONSTRAINT PK_Kullanici PRIMARY KEY,
    KullaniciAdi NVARCHAR(50) NOT NULL
                 CONSTRAINT UQ_Kullanici_KullaniciAdi UNIQUE,
    Eposta       NVARCHAR(100) NOT NULL
                 CONSTRAINT UQ_Kullanici_Eposta UNIQUE,
    Bakiye       DECIMAL(14,2) NOT NULL
                 CONSTRAINT DF_Kullanici_Bakiye DEFAULT 100000
                 CONSTRAINT CK_Kullanici_Bakiye CHECK (Bakiye >= 0),
    KayitTarihi  DATETIME NOT NULL
                 CONSTRAINT DF_Kullanici_KayitTarihi DEFAULT GETDATE()
);
GO

-- 5. izleme listesi tablosu
-- bir kullanici ayni hisseyi iki kere favoriye alamasin diye iki kolonu bilesik pk yaptim
CREATE TABLE IzlemeListesi (
    KullaniciId   INT NOT NULL
                  CONSTRAINT FK_Izleme_Kullanici REFERENCES Kullanici(KullaniciId),
    HisseId       INT NOT NULL
                  CONSTRAINT FK_Izleme_Hisse REFERENCES Hisse(HisseId),
    EklenmeTarihi DATETIME NOT NULL
                  CONSTRAINT DF_Izleme_EklenmeTarihi DEFAULT GETDATE(),
    CONSTRAINT PK_IzlemeListesi PRIMARY KEY (KullaniciId, HisseId)
);
GO

-- 6. fiyat gecmisi tablosu
-- gunluk acilis, yuksek, dusuk, kapanis ve hacim verilerini mantiksal check kurallariyla sakliyorum
CREATE TABLE FiyatGecmisi (
    FiyatId BIGINT IDENTITY(1,1) NOT NULL
            CONSTRAINT PK_FiyatGecmisi PRIMARY KEY,
    HisseId INT NOT NULL
            CONSTRAINT FK_Fiyat_Hisse REFERENCES Hisse(HisseId),
    Tarih   DATE NOT NULL,
    Acilis  DECIMAL(10,2) NOT NULL,
    Yuksek  DECIMAL(10,2) NOT NULL,
    Dusuk   DECIMAL(10,2) NOT NULL,
    Kapanis DECIMAL(10,2) NOT NULL,
    Hacim   BIGINT NOT NULL,
    CONSTRAINT UQ_Fiyat_HisseTarih UNIQUE (HisseId, Tarih),
    CONSTRAINT CK_Fiyat_Pozitif CHECK (Acilis > 0 AND Yuksek > 0 AND Dusuk > 0 AND Kapanis > 0),
    CONSTRAINT CK_Hacim_Pozitif CHECK (Hacim >= 0),
    CONSTRAINT CK_Fiyat_YuksekDusuk CHECK (Yuksek >= Dusuk AND Yuksek >= Acilis AND Yuksek >= Kapanis AND Dusuk <= Acilis AND Dusuk <= Kapanis)
);
GO

-- 7. sinyal tablosu
-- uretilen al ve sat sinyallerini tutuyorum, baska bir metin girilmesin diye check koydum
CREATE TABLE Sinyal (
    SinyalId   INT IDENTITY(1,1) NOT NULL
               CONSTRAINT PK_Sinyal PRIMARY KEY,
    HisseId    INT NOT NULL
               CONSTRAINT FK_Sinyal_Hisse REFERENCES Hisse(HisseId),
    Tarih      DATE NOT NULL,
    SinyalTuru NVARCHAR(3) NOT NULL
               CONSTRAINT CK_Sinyal_SinyalTuru CHECK (SinyalTuru IN (N'AL', N'SAT')),
    CONSTRAINT UQ_Sinyal_HisseTarih UNIQUE (HisseId, Tarih)
);
GO

-- 8. portfoy islem tablosu
-- sanal alim satim hareketlerini kaydediyorum, adet ve fiyat sifirdan buyuk olmak zorunda
CREATE TABLE PortfoyIslem (
    IslemId     INT IDENTITY(1,1) NOT NULL
                CONSTRAINT PK_PortfoyIslem PRIMARY KEY,
    KullaniciId INT NOT NULL
                CONSTRAINT FK_Portfoy_Kullanici REFERENCES Kullanici(KullaniciId),
    HisseId     INT NOT NULL
                CONSTRAINT FK_Portfoy_Hisse REFERENCES Hisse(HisseId),
    IslemTuru   NVARCHAR(5) NOT NULL
                CONSTRAINT CK_Portfoy_IslemTuru CHECK (IslemTuru IN (N'ALIS', N'SATIS')),
    Adet        INT NOT NULL
                CONSTRAINT CK_Portfoy_Adet CHECK (Adet > 0),
    Fiyat       DECIMAL(10,2) NOT NULL
                CONSTRAINT CK_Portfoy_Fiyat CHECK (Fiyat > 0),
    IslemZamani DATETIME NOT NULL
                CONSTRAINT DF_Portfoy_IslemZamani DEFAULT GETDATE()
);
GO

-- 9. kullanici tablosuna sonradan telefon sutunu ve kisit ekleme
-- sutun daha once yoksa ekliyorum, varsa hata vermeden geciyorum
IF COL_LENGTH('Kullanici', 'TelefonNo') IS NULL
BEGIN
    ALTER TABLE Kullanici
    ADD TelefonNo VARCHAR(15) NULL;
END
GO

-- numara bos degilse 05 ile baslamasini zorunlu tutan kisiti ekliyorum
IF OBJECT_ID('CK_Kullanici_Telefon', 'C') IS NULL
BEGIN
    ALTER TABLE Kullanici
    ADD CONSTRAINT CK_Kullanici_Telefon
    CHECK (TelefonNo IS NULL OR TelefonNo LIKE '05%');
END
GO

-- 10. gecici tablo olusturma, icini bosaltma ve silme (truncate & drop)
-- anlik veri denemesi icin gecici tablo acip once truncate ile bosalttim sonra drop ile sildim
CREATE TABLE GeciciFiyat (
    GeciciId INT IDENTITY(1,1) PRIMARY KEY,
    Sembol   VARCHAR(10) NOT NULL,
    Fiyat    DECIMAL(10,2) NOT NULL
);
GO

TRUNCATE TABLE GeciciFiyat;
GO

DROP TABLE GeciciFiyat;
GO

-- 11. teknik gosterge tablosu
-- 20 ve 50 gunluk hareketli ortalamalari gun bazinda tekil olarak sakliyorum
CREATE TABLE TeknikGosterge (
    GostergeId INT IDENTITY(1,1) NOT NULL
               CONSTRAINT PK_TeknikGosterge PRIMARY KEY,
    HisseId    INT NOT NULL
               CONSTRAINT FK_TeknikGosterge_Hisse REFERENCES Hisse(HisseId),
    Tarih      DATE NOT NULL,
    SMA20      DECIMAL(12,4) NULL,
    SMA50      DECIMAL(12,4) NULL,
    CONSTRAINT UQ_TeknikGosterge_HisseTarih UNIQUE (HisseId, Tarih)
);
GO

-- 12. anlik fiyat tablosu
-- hisse ile birebir iliskili olsun diye hisseid alanini hem pk hem fk yaptim
CREATE TABLE AnlikFiyat (
    HisseId          INT NOT NULL
                     CONSTRAINT PK_AnlikFiyat PRIMARY KEY
                     CONSTRAINT FK_AnlikFiyat_Hisse REFERENCES Hisse(HisseId),
    SonFiyat         DECIMAL(12,4) NOT NULL
                     CONSTRAINT CK_AnlikFiyat_SonFiyat CHECK (SonFiyat > 0),
    OncekiKapanis    DECIMAL(12,4) NULL,
    GuncellemeZamani DATETIME NOT NULL
                     CONSTRAINT DF_AnlikFiyat_Zaman DEFAULT GETDATE()
);
GO

-- 13. sirket adi sutununun uzunlugunu artirma
-- bazi sirket isimleri uzun oldugu icin 100 karakteri 150 ye cikardim
ALTER TABLE Hisse
ALTER COLUMN SirketAdi NVARCHAR(150) NOT NULL;
GO

-- 14. islem log tablosu
-- veri cekme ve hesaplama adimlarinda cikan kayitlari ve hatalari burada tutuyorum
CREATE TABLE IslemLog (
    LogId INT IDENTITY(1,1) NOT NULL
          CONSTRAINT PK_IslemLog PRIMARY KEY,
    Zaman DATETIME NOT NULL
          CONSTRAINT DF_IslemLog_Zaman DEFAULT GETDATE(),
    Mesaj NVARCHAR(200) NOT NULL,
    Hata  NVARCHAR(500) NULL
);
GO

-- 15. staging fiyat tablosu
-- dis kaynaktan gelen ham verileri ana tabloya almadan once burada topluyorum
CREATE TABLE StagingFiyat (
    Sembol  NVARCHAR(10) NULL,
    Tarih   DATE NULL,
    Acilis  DECIMAL(12,4) NULL,
    Yuksek  DECIMAL(12,4) NULL,
    Dusuk   DECIMAL(12,4) NULL,
    Kapanis DECIMAL(12,4) NULL,
    Hacim   BIGINT NULL
);
GO
