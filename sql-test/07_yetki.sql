-- =====================================================================
-- 07_yetki.sql : rol ve yetkilendirme (adim 18)
-- Analist rolu: tum tablo ve view'lari okuyabilir,
-- ama ekleme / guncelleme / silme / prosedur calistirma yapamaz
-- =====================================================================

USE BistDB_Arkadas;
GO

-- ---------------------------------------------------------------------
-- 1. rolu olusturma
-- ---------------------------------------------------------------------
IF DATABASE_PRINCIPAL_ID(N'Analist') IS NULL
    CREATE ROLE Analist;
GO

-- dbo semasindaki her seyi okuyabilsin (yeni eklenen tablolar da otomatik dahil)
GRANT SELECT ON SCHEMA::dbo TO Analist;

-- veri degistirmesini acikca yasakliyorum
-- DENY, GRANT'ten guclu: kullanici baska bir rolden yetki alsa bile engel kalir
DENY INSERT, UPDATE, DELETE ON SCHEMA::dbo TO Analist;
DENY EXECUTE ON SCHEMA::dbo TO Analist;   -- sp_GunlukYukleme'yi de calistiramasin
GO

-- ---------------------------------------------------------------------
-- 2. test kullanicisi
-- ---------------------------------------------------------------------
-- WITHOUT LOGIN: sunucuya baglanamayan, sadece test icin kullandigim kullanici
-- gercek kullanimda: CREATE LOGIN ... ve CREATE USER ... FOR LOGIN ...
IF DATABASE_PRINCIPAL_ID(N'analist_test') IS NULL
    CREATE USER analist_test WITHOUT LOGIN;
GO

ALTER ROLE Analist ADD MEMBER analist_test;
GO

-- ---------------------------------------------------------------------
-- 3. yetki testi
-- ---------------------------------------------------------------------
-- EXECUTE AS ile o kullanicinin yerine gecip deniyorum, REVERT ile geri donuyorum
EXECUTE AS USER = N'analist_test';

SELECT USER_NAME() AS SuAnkiKullanici;

-- okuma: calismali
SELECT TOP 5 Sembol, SirketAdi FROM Hisse ORDER BY Sembol;

-- silme: hata vermeli (The DELETE permission was denied ...)
BEGIN TRY
    DELETE FROM Hisse WHERE Sembol = N'THYAO';
    SELECT N'silme CALISTI (beklenmiyordu)' AS Sonuc;
END TRY
BEGIN CATCH
    SELECT N'silme engellendi' AS Sonuc, ERROR_MESSAGE() AS Hata;
END CATCH;

-- guncelleme: hata vermeli
BEGIN TRY
    UPDATE Kullanici SET Bakiye = 0;
    SELECT N'guncelleme CALISTI (beklenmiyordu)' AS Sonuc;
END TRY
BEGIN CATCH
    SELECT N'guncelleme engellendi' AS Sonuc, ERROR_MESSAGE() AS Hata;
END CATCH;

REVERT;
GO

-- ---------------------------------------------------------------------
-- 4. kim hangi yetkiye sahip, kontrol
-- ---------------------------------------------------------------------
SELECT pr.name AS Rol, pe.state_desc AS Durum, pe.permission_name AS Yetki,
       pe.class_desc AS Kapsam
FROM sys.database_permissions pe
JOIN sys.database_principals pr ON pr.principal_id = pe.grantee_principal_id
WHERE pr.name = N'Analist'
ORDER BY pe.state_desc, pe.permission_name;
GO
