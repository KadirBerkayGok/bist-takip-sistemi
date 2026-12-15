-- =====================================================================
-- 15_demo_musteri.sql
-- BistDB_Arkadas icin tekrar calistirilabilir musteri demo hesabi.
-- Mevcut kullanicilari, portfoy islemlerini ve bakiyeleri degistirmez.
-- =====================================================================

USE BistDB_Arkadas;
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRANSACTION;

DECLARE @KullaniciId INT;
DECLARE @YeniHesap BIT = 0;

SELECT @KullaniciId = KullaniciId
FROM Kullanici
WHERE KullaniciAdi = N'ahmet_kaya';

IF @KullaniciId IS NULL
BEGIN
    INSERT INTO Kullanici (KullaniciAdi, Eposta, Bakiye, Rol)
    VALUES (N'ahmet_kaya', N'ahmet@bisttakip.local', 150000.00, N'MUSTERI');

    SET @KullaniciId = CONVERT(INT, SCOPE_IDENTITY());
    SET @YeniHesap = 1;
END;

IF @YeniHesap = 1
   OR EXISTS (
       SELECT 1
       FROM Kullanici
       WHERE KullaniciId = @KullaniciId
         AND (Tuz IS NULL OR SifreHash IS NULL)
   )
BEGIN
    EXEC sp_SifreBelirle @KullaniciId, N'1234';
END;

INSERT INTO IzlemeListesi (KullaniciId, HisseId)
SELECT @KullaniciId, h.HisseId
FROM Hisse h
WHERE h.Sembol IN (N'THYAO', N'ASELS', N'GARAN')
  AND NOT EXISTS (
      SELECT 1
      FROM IzlemeListesi i
      WHERE i.KullaniciId = @KullaniciId
        AND i.HisseId = h.HisseId
  );

COMMIT TRANSACTION;
GO

SELECT KullaniciId, KullaniciAdi, Rol, Bakiye
FROM Kullanici
WHERE KullaniciAdi = N'ahmet_kaya';
GO
