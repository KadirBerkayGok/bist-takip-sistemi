-- =====================================================================
-- 06_trigger.sql : FiyatGecmisi tablosuna yeni fiyat eklenince
-- IslemLog tablosuna otomatik kayit atan trigger (adim 17)
-- =====================================================================

USE BistDB_Arkadas;
GO

-- trigger satir basina degil KOMUT basina bir kez calisir.
-- tek INSERT ile 15.000 satir gelirse 15.000 log degil, 1 ozet log yaziyorum.
-- "inserted" = o komutla eklenen satirlari tutan sanal tablo
CREATE OR ALTER TRIGGER trg_FiyatGecmisi_Ekle
ON FiyatGecmisi                                -- hangi tabloyu dinliyor
AFTER INSERT                                   -- ekleme basariyla bittikten SONRA calisir
AS
BEGIN
    SET NOCOUNT ON;                            -- trigger'in kendi "rows affected" mesaji cagirani karistirmasin

    IF NOT EXISTS (SELECT 1 FROM inserted)     -- MERGE hic satir eklemediyse log yazmiyorum
        RETURN;

    INSERT INTO IslemLog (Mesaj)               -- Hata NULL birakiliyor: bu bir basarili islem kaydi
    SELECT LEFT(CONCAT(                        -- LEFT(...,200): Mesaj kolonu NVARCHAR(200)
               N'FiyatGecmisi: ', COUNT(*), N' yeni fiyat eklendi (',              -- kac satir eklendi
               COUNT(DISTINCT i.HisseId), N' hisse, ',                             -- kac farkli hisse
               CASE WHEN COUNT(DISTINCT i.HisseId) = 1 THEN MAX(h.Sembol) + N', ' ELSE N'' END,   -- tek hisseyse adini yaz
               MIN(i.Tarih), N' / ', MAX(i.Tarih), N')'), 200)                    -- tarih araligi
    FROM inserted i                            -- bu komutla eklenen satirlar
    JOIN Hisse h ON h.HisseId = i.HisseId;     -- sembolu almak icin
END;
GO

-- ---------------------------------------------------------------------
-- test: tek bir fiyat ekleyip log tablosuna bakiyorum
-- (test bitince ekledigim satiri siliyorum, log kaydi kaliyor)
-- ---------------------------------------------------------------------
/*
INSERT INTO FiyatGecmisi (HisseId, Tarih, Acilis, Yuksek, Dusuk, Kapanis, Hacim)
SELECT HisseId, '2030-01-01', 100, 105, 99, 104, 5000
FROM Hisse WHERE Sembol = N'ASELS';

SELECT TOP 3 * FROM IslemLog ORDER BY LogId DESC;   -- "1 yeni fiyat eklendi (1 hisse, ASELS, ...)" gorunmeli

DELETE FROM FiyatGecmisi WHERE Tarih = '2030-01-01';
*/
