-- =====================================================================
-- 11_islem_procedure.sql : musteri alim / satim prosedurleri
--   sp_HisseAl  : bakiye kontrolu + islem kaydi (+ bakiye trigger'la duser)
--   sp_HisseSat : elde adet kontrolu + islem kaydi (+ bakiye trigger'la artar)
-- web'deki musteri "Al / Sat" formu dogrudan bu prosedurleri cagiriyor.
--
-- ESZAMANLILIK (concurrency) problemi:
--   ayni musteri iki sekmeden ayni anda 60.000 TL'lik alim yapsin, bakiyesi 100.000 TL.
--   iki islem de bakiyeyi "100.000" okursa ikisi de kontrolu gecer -> bakiye eksiye duser.
-- cozum: bakiyeyi okurken WITH (UPDLOCK) ile satiri kilitliyorum.
--   1. islem satiri kilitler, 2. islem ayni SELECT'te BEKLER.
--   1. islem COMMIT edince 2. islem guncel bakiyeyi (40.000) okur ve reddedilir.
-- (CK_Kullanici_Bakiye kisiti da son savunma hatti olarak duruyor)
--
-- hata kodlari (THROW, 50000 ve ustu kullanici tanimli):
--   50000 adet gecersiz   50001 bakiye yetersiz   50002 elde yeterli hisse yok
--   50003 fiyat yok       50004 kullanici yok
-- gerekli: 09_fonksiyon.sql (fn_GuncelFiyat), 10_bakiye_trigger.sql
-- =====================================================================

USE BistDB_Arkadas;
GO

CREATE OR ALTER PROCEDURE sp_HisseAl
    @KullaniciId INT,
    @HisseId     INT,
    @Adet        INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;                                         -- hata olursa transaction kesin geri alinsin

    DECLARE @Bakiye DECIMAL(14,2), @Fiyat DECIMAL(12,4), @Tutar DECIMAL(16,2),
            @Sembol NVARCHAR(10), @Ad NVARCHAR(50), @IslemId INT, @Mesaj NVARCHAR(400);

    BEGIN TRY
        IF @Adet IS NULL OR @Adet <= 0
            THROW 50000, N'Adet 0''dan büyük olmalı.', 1;

        BEGIN TRANSACTION;

        -- 1. bakiyeyi KILITLEYEREK oku: baska bir islem bu satiri biz bitene kadar okuyup degistiremez
        SELECT @Bakiye = Bakiye, @Ad = KullaniciAdi
        FROM Kullanici WITH (UPDLOCK, ROWLOCK)                 -- UPDLOCK: "birazdan guncelleyecegim" kilidi
        WHERE KullaniciId = @KullaniciId;
        IF @Ad IS NULL
            THROW 50004, N'Kullanıcı bulunamadı.', 1;

        -- 2. fiyat: musteri fiyat belirleyemez, guncel piyasa fiyati kullaniliyor
        SET @Fiyat  = dbo.fn_GuncelFiyat(@HisseId);            -- 09_fonksiyon.sql
        SET @Sembol = (SELECT Sembol FROM Hisse WHERE HisseId = @HisseId);
        IF @Fiyat IS NULL OR @Sembol IS NULL
            THROW 50003, N'Bu hisse için güncel fiyat bulunamadı.', 1;

        -- 3. bakiye yetiyor mu?
        SET @Tutar = @Adet * @Fiyat;
        IF @Tutar > @Bakiye
        BEGIN
            SET @Mesaj = CONCAT(N'Bakiye yetersiz: alım tutarı ', FORMAT(@Tutar, 'N2', 'tr-TR'),
                                N' ₺, bakiyeniz ', FORMAT(@Bakiye, 'N2', 'tr-TR'), N' ₺.');
            THROW 50001, @Mesaj, 1;
        END

        -- 4. islemi kaydet. bakiyeyi BURADA dusurmuyorum: trg_PortfoyIslem_Bakiye dusuruyor
        EXEC sp_set_session_context N'kaynak', N'sp_HisseAl';  -- bakiye gecmisinde kaynak olarak gorunsun
        INSERT INTO PortfoyIslem (KullaniciId, HisseId, IslemTuru, Adet, Fiyat)
        VALUES (@KullaniciId, @HisseId, N'ALIS', @Adet, @Fiyat);
        SET @IslemId = SCOPE_IDENTITY();                       -- az once eklenen satirin id'si
        EXEC sp_set_session_context N'kaynak', NULL;

        INSERT INTO IslemLog (Mesaj)                           -- basarili islem logu
        VALUES (LEFT(CONCAT(N'sp_HisseAl: ', @Ad, N' ', @Adet, N' lot ', @Sembol,
                            N' aldı (', FORMAT(@Tutar, 'N2', 'tr-TR'), N' ₺)'), 200));

        COMMIT TRANSACTION;                                    -- kilit burada birakiliyor

        -- cagirana ozet (web sayfasi mesajda gosteriyor)
        SELECT @IslemId AS IslemId, @Fiyat AS Fiyat, @Adet AS Adet, @Tutar AS Tutar,
               (SELECT Bakiye FROM Kullanici WHERE KullaniciId = @KullaniciId) AS YeniBakiye;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;             -- yarim kalan her seyi geri al
        EXEC sp_set_session_context N'kaynak', NULL;

        INSERT INTO IslemLog (Mesaj, Hata)                     -- reddedilen / hatali islem de loglansin
        VALUES (LEFT(CONCAT(N'sp_HisseAl reddedildi: kullanıcı ', @KullaniciId, N', hisse ', @HisseId, N', ', @Adet, N' lot'), 200),
                LEFT(ERROR_MESSAGE(), 500));
        THROW;                                                 -- hatayi web sayfasina ilet
    END CATCH
END;
GO

CREATE OR ALTER PROCEDURE sp_HisseSat
    @KullaniciId INT,
    @HisseId     INT,
    @Adet        INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Eldeki INT, @Fiyat DECIMAL(12,4), @Tutar DECIMAL(16,2),
            @Sembol NVARCHAR(10), @Ad NVARCHAR(50), @IslemId INT, @Mesaj NVARCHAR(400);

    BEGIN TRY
        IF @Adet IS NULL OR @Adet <= 0
            THROW 50000, N'Adet 0''dan büyük olmalı.', 1;

        BEGIN TRANSACTION;

        -- 1. kullanici satirini kilitle: ayni musterinin iki satisi ayni anda "eldeki adet"i okuyamasin
        SELECT @Ad = KullaniciAdi
        FROM Kullanici WITH (UPDLOCK, ROWLOCK)
        WHERE KullaniciId = @KullaniciId;
        IF @Ad IS NULL
            THROW 50004, N'Kullanıcı bulunamadı.', 1;

        -- 2. elde kac lot var (alislar - satislar)
        SELECT @Eldeki = ISNULL(SUM(CASE WHEN IslemTuru = N'ALIS' THEN Adet ELSE -Adet END), 0)
        FROM PortfoyIslem
        WHERE KullaniciId = @KullaniciId AND HisseId = @HisseId;

        IF @Adet > @Eldeki
        BEGIN
            SET @Mesaj = CONCAT(N'Elde yeterli hisse yok: elinizde ', @Eldeki, N' lot var, ', @Adet, N' lot satılamaz.');
            THROW 50002, @Mesaj, 1;
        END

        SET @Fiyat  = dbo.fn_GuncelFiyat(@HisseId);
        SET @Sembol = (SELECT Sembol FROM Hisse WHERE HisseId = @HisseId);
        IF @Fiyat IS NULL
            THROW 50003, N'Bu hisse için güncel fiyat bulunamadı.', 1;
        SET @Tutar = @Adet * @Fiyat;

        -- 3. kaydet; para trigger ile bakiyeye ekleniyor
        EXEC sp_set_session_context N'kaynak', N'sp_HisseSat';
        INSERT INTO PortfoyIslem (KullaniciId, HisseId, IslemTuru, Adet, Fiyat)
        VALUES (@KullaniciId, @HisseId, N'SATIS', @Adet, @Fiyat);
        SET @IslemId = SCOPE_IDENTITY();
        EXEC sp_set_session_context N'kaynak', NULL;

        INSERT INTO IslemLog (Mesaj)
        VALUES (LEFT(CONCAT(N'sp_HisseSat: ', @Ad, N' ', @Adet, N' lot ', @Sembol,
                            N' sattı (', FORMAT(@Tutar, 'N2', 'tr-TR'), N' ₺)'), 200));

        COMMIT TRANSACTION;

        SELECT @IslemId AS IslemId, @Fiyat AS Fiyat, @Adet AS Adet, @Tutar AS Tutar,
               (SELECT Bakiye FROM Kullanici WHERE KullaniciId = @KullaniciId) AS YeniBakiye;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
        EXEC sp_set_session_context N'kaynak', NULL;

        INSERT INTO IslemLog (Mesaj, Hata)
        VALUES (LEFT(CONCAT(N'sp_HisseSat reddedildi: kullanıcı ', @KullaniciId, N', hisse ', @HisseId, N', ', @Adet, N' lot'), 200),
                LEFT(ERROR_MESSAGE(), 500));
        THROW;
    END CATCH
END;
GO

-- ---------------------------------------------------------------------
-- test
-- ---------------------------------------------------------------------
/*
EXEC sp_HisseAl  @KullaniciId = 1, @HisseId = 1, @Adet = 10;      -- basarili
EXEC sp_HisseSat @KullaniciId = 1, @HisseId = 1, @Adet = 999;     -- 50002: elde yeterli hisse yok
EXEC sp_HisseAl  @KullaniciId = 1, @HisseId = 1, @Adet = 9999999; -- 50001: bakiye yetersiz
EXEC sp_HisseSat @KullaniciId = 1, @HisseId = 1, @Adet = 10;      -- basarili
SELECT TOP 4 * FROM BakiyeGecmisi ORDER BY KayitId DESC;          -- kaynak: sp_HisseAl / sp_HisseSat

-- eszamanlilik denemesi (iki ayri SSMS penceresinde):
--   pencere 1: BEGIN TRAN; SELECT * FROM Kullanici WITH (UPDLOCK) WHERE KullaniciId = 1;   (commit etme)
--   pencere 2: EXEC sp_HisseAl 1, 1, 1;   -> pencere 1 COMMIT/ROLLBACK edene kadar bekler
*/
