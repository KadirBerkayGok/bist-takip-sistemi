-- =====================================================================
-- 14_giris.sql : kullanici adi + sifre ile giris ve roller
--   Kullanici tablosuna 3 kolon ekleniyor:
--     Rol       : YONETICI veya MUSTERI (CHECK kisiti)
--     Tuz       : her kullaniciya ozel rastgele deger (salt)
--     SifreHash : HASHBYTES('SHA2_256', Tuz + Sifre)  -> 32 byte
--   SIFRE HICBIR YERDE ACIK HALDE SAKLANMIYOR. giriste girilen sifre ayni tuzla
--   tekrar hash'lenip kayitli hash ile karsilastiriliyor.
--   tuz neden var: iki kullanicinin sifresi ayni olsa bile hash'leri farkli olur,
--   hazir "hash sozlukleri" (rainbow table) ise yaramaz.
--
--   sp_SifreBelirle    : sifre koyar / degistirir
--   sp_KullaniciGiris  : ad + sifre dogruysa kullaniciyi dondurur, yanlissa bos
--
-- DEMO HESAPLARI (sadece ders projesi icin):
--   yonetici / yonetici123      (rol: YONETICI)
--   diger tum kullanicilar / 1234  (rol: MUSTERI)
-- =====================================================================

USE BistDB_Arkadas;
GO

-- ---------------------------------------------------------------------
-- 1. kolonlari ekle (tekrar calistirilinca hata vermesin diye kontrol ediyorum)
-- ---------------------------------------------------------------------
IF COL_LENGTH(N'dbo.Kullanici', N'Rol') IS NULL
    ALTER TABLE Kullanici ADD
        Rol NVARCHAR(10) NOT NULL
            CONSTRAINT DF_Kullanici_Rol DEFAULT N'MUSTERI'                          -- mevcut kullanicilar musteri olur
            CONSTRAINT CK_Kullanici_Rol CHECK (Rol IN (N'YONETICI', N'MUSTERI'));
GO
IF COL_LENGTH(N'dbo.Kullanici', N'Tuz') IS NULL
    ALTER TABLE Kullanici ADD Tuz NVARCHAR(36) NULL;                                -- NEWID() metni
GO
IF COL_LENGTH(N'dbo.Kullanici', N'SifreHash') IS NULL
    ALTER TABLE Kullanici ADD SifreHash VARBINARY(32) NULL;                         -- SHA2_256 ciktisi 32 byte
GO

-- ---------------------------------------------------------------------
-- 2. sifre koyan prosedur
-- ---------------------------------------------------------------------
CREATE OR ALTER PROCEDURE sp_SifreBelirle
    @KullaniciId INT,
    @Sifre       NVARCHAR(100)
AS
BEGIN
    SET NOCOUNT ON;
    IF LEN(@Sifre) < 4
        THROW 50010, N'Şifre en az 4 karakter olmalı.', 1;

    DECLARE @Tuz NVARCHAR(36) = CONVERT(NVARCHAR(36), NEWID());                     -- her seferinde yeni rastgele tuz

    UPDATE Kullanici
    SET Tuz = @Tuz,
        SifreHash = HASHBYTES('SHA2_256', CONCAT(@Tuz, @Sifre))                     -- tuz + sifre -> hash
    WHERE KullaniciId = @KullaniciId;
END;
GO

-- ---------------------------------------------------------------------
-- 3. giris kontrolu: dogruysa 1 satir, yanlissa 0 satir doner
--    "kullanici yok" ile "sifre yanlis" ayni sonucu veriyor: saldirgan
--    hangi kullanici adlarinin var oldugunu ogrenemesin
-- ---------------------------------------------------------------------
CREATE OR ALTER PROCEDURE sp_KullaniciGiris
    @KullaniciAdi NVARCHAR(50),
    @Sifre        NVARCHAR(100)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT KullaniciId, KullaniciAdi, Rol
    FROM Kullanici
    WHERE KullaniciAdi = @KullaniciAdi
      AND SifreHash = HASHBYTES('SHA2_256', CONCAT(Tuz, @Sifre));                   -- ayni tuzla hash'le, karsilastir

    DECLARE @Bulundu INT = @@ROWCOUNT;                                              -- 1 = giris basarili

    -- giris denemesini logla (sifreyi YAZMIYORUM)
    INSERT INTO IslemLog (Mesaj, Hata)
    VALUES (LEFT(CONCAT(CASE WHEN @Bulundu = 1 THEN N'Giriş yapıldı: ' ELSE N'Giriş reddedildi: ' END, @KullaniciAdi), 200),
            CASE WHEN @Bulundu = 0 THEN N'Kullanıcı adı veya şifre hatalı' END);   -- basarisizsa Hata dolu
END;
GO

-- ---------------------------------------------------------------------
-- 4. demo verisi: yonetici hesabi ve sifresi olmayanlara varsayilan sifre
-- ---------------------------------------------------------------------
IF NOT EXISTS (SELECT 1 FROM Kullanici WHERE KullaniciAdi = N'yonetici')
    INSERT INTO Kullanici (KullaniciAdi, Eposta, Bakiye, Rol)
    VALUES (N'yonetici', N'yonetici@bisttakip.com', 0, N'YONETICI');
GO

DECLARE @Id INT, @Rol NVARCHAR(10);
DECLARE imlec CURSOR LOCAL FAST_FORWARD FOR                                          -- sifresiz her kullanici icin
    SELECT KullaniciId, Rol FROM Kullanici WHERE SifreHash IS NULL;
OPEN imlec;
FETCH NEXT FROM imlec INTO @Id, @Rol;
WHILE @@FETCH_STATUS = 0
BEGIN
    DECLARE @Varsayilan NVARCHAR(100) = CASE WHEN @Rol = N'YONETICI' THEN N'yonetici123' ELSE N'1234' END;
    EXEC sp_SifreBelirle @Id, @Varsayilan;                                          -- her birine ayri tuz
    FETCH NEXT FROM imlec INTO @Id, @Rol;
END
CLOSE imlec;
DEALLOCATE imlec;
GO

-- kontrol: hash'ler farkli olmali (ayni sifre "1234" olsa bile)
SELECT KullaniciAdi, Rol, Tuz, SifreHash FROM Kullanici ORDER BY Rol, KullaniciAdi;

/*
EXEC sp_KullaniciGiris N'ahmet_kaya', N'1234';    -- 1 satir
EXEC sp_KullaniciGiris N'ahmet_kaya', N'yanlis';  -- 0 satir
*/
