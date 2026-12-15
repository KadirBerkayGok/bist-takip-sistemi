-- =====================================================================
-- 05_procedure.sql : gunluk yuklemeyi tek pakette yapan stored procedure
-- (adim 16). hepsi tek transaction icinde: bir adim patlarsa hicbiri
-- kalici olmuyor (ROLLBACK), hata IslemLog tablosuna yaziliyor.
-- adimlar:
--   1. StagingFiyat -> FiyatGecmisi (MERGE)
--   2. vw_TeknikGosterge -> TeknikGosterge tablosu (MERGE)
--   3. vw_Sinyal -> Sinyal tablosu (MERGE)
--   4. staging temizlenir, basari logu yazilir
-- web'deki "Veriyi Guncelle" butonu bu proseduru cagiracak
-- gerekli: 04_sinyal.sql (view'lar) once calistirilmis olmali
-- =====================================================================

USE BistDB_Arkadas;
GO

CREATE OR ALTER PROCEDURE sp_GunlukYukleme
AS
BEGIN
    SET NOCOUNT ON;                    -- "x rows affected" mesajlari donmesin
    SET XACT_ABORT ON;                 -- herhangi bir hatada transaction otomatik geri alinabilir duruma dussun

    DECLARE @Eklenen INT = 0, @Guncellenen INT = 0, @SinyalSayisi INT = 0;   -- sonuc sayaclari
    DECLARE @Sonuc TABLE (Islem NVARCHAR(10));                                -- MERGE'un her satirda ne yaptigi (INSERT/UPDATE)

    BEGIN TRY
        BEGIN TRANSACTION;             -- buradan COMMIT'e kadar her sey tek paket

        -- 1. staging -> FiyatGecmisi
        ;WITH Temiz AS (
            SELECT h.HisseId, s.Tarih, s.Acilis, s.Yuksek, s.Dusuk, s.Kapanis, s.Hacim,
                   ROW_NUMBER() OVER (PARTITION BY h.HisseId, s.Tarih ORDER BY (SELECT NULL)) AS rn   -- ayni gun iki kez geldiyse 1'ini al
            FROM StagingFiyat s
            JOIN Hisse h ON h.Sembol = REPLACE(s.Sembol, N'.IS', N'')   -- yahoo "THYAO.IS" yaziyor, bizde "THYAO"
            WHERE s.Tarih IS NOT NULL AND s.Kapanis > 0                -- bos / bozuk satirlari ele
        )
        MERGE FiyatGecmisi AS hedef                                    -- MERGE = varsa guncelle, yoksa ekle (tek komut)
        USING (SELECT * FROM Temiz WHERE rn = 1) AS kaynak
            ON hedef.HisseId = kaynak.HisseId AND hedef.Tarih = kaynak.Tarih   -- eslesme anahtari: hisse + gun
        WHEN MATCHED THEN                                              -- o gunun fiyati zaten var -> guncelle
            UPDATE SET hedef.Acilis = kaynak.Acilis, hedef.Yuksek = kaynak.Yuksek,
                       hedef.Dusuk  = kaynak.Dusuk,  hedef.Kapanis = kaynak.Kapanis,
                       hedef.Hacim  = kaynak.Hacim
        WHEN NOT MATCHED BY TARGET THEN                                -- yeni gun -> ekle (trigger burada tetiklenir)
            INSERT (HisseId, Tarih, Acilis, Yuksek, Dusuk, Kapanis, Hacim)
            VALUES (kaynak.HisseId, kaynak.Tarih, kaynak.Acilis, kaynak.Yuksek,
                    kaynak.Dusuk, kaynak.Kapanis, kaynak.Hacim)
        OUTPUT $action INTO @Sonuc(Islem);                             -- her satir icin 'INSERT' ya da 'UPDATE' kaydet

        SELECT @Eklenen     = SUM(CASE WHEN Islem = N'INSERT' THEN 1 ELSE 0 END),   -- kac yeni fiyat
               @Guncellenen = SUM(CASE WHEN Islem = N'UPDATE' THEN 1 ELSE 0 END)    -- kac guncelleme
        FROM @Sonuc;

        -- 2. hesaplanan ortalamalari TeknikGosterge tablosuna yaziyorum
        MERGE TeknikGosterge AS hedef
        USING (SELECT HisseId, Tarih, SMA20, SMA50
               FROM vw_TeknikGosterge                                  -- window function ile hesaplayan view
               WHERE SMA20 IS NOT NULL) AS kaynak                      -- ilk 19 gunun ortalamasi yok, alma
            ON hedef.HisseId = kaynak.HisseId AND hedef.Tarih = kaynak.Tarih
        WHEN MATCHED AND (ISNULL(hedef.SMA20, -1) <> ISNULL(kaynak.SMA20, -1)       -- sadece degisen satirlari guncelle
                       OR ISNULL(hedef.SMA50, -1) <> ISNULL(kaynak.SMA50, -1)) THEN -- (ISNULL: NULL <> NULL karsilastirmasi icin)
            UPDATE SET hedef.SMA20 = kaynak.SMA20, hedef.SMA50 = kaynak.SMA50
        WHEN NOT MATCHED BY TARGET THEN
            INSERT (HisseId, Tarih, SMA20, SMA50)
            VALUES (kaynak.HisseId, kaynak.Tarih, kaynak.SMA20, kaynak.SMA50)
        WHEN NOT MATCHED BY SOURCE THEN    -- fiyati olmayan eski gosterge kalmasin
            DELETE;

        -- 3. sinyalleri Sinyal tablosuna yaziyorum (tablo her zaman view ile ayni olsun)
        MERGE Sinyal AS hedef
        USING (SELECT HisseId, Tarih, SinyalTuru FROM vw_Sinyal) AS kaynak   -- LAG ile bulunan kesisim gunleri
            ON hedef.HisseId = kaynak.HisseId AND hedef.Tarih = kaynak.Tarih
        WHEN MATCHED AND hedef.SinyalTuru <> kaynak.SinyalTuru THEN          -- AL iken SAT olduysa duzelt
            UPDATE SET hedef.SinyalTuru = kaynak.SinyalTuru
        WHEN NOT MATCHED BY TARGET THEN                                      -- yeni sinyal
            INSERT (HisseId, Tarih, SinyalTuru)
            VALUES (kaynak.HisseId, kaynak.Tarih, kaynak.SinyalTuru)
        WHEN NOT MATCHED BY SOURCE THEN                                      -- artik gecerli olmayan sinyali sil
            DELETE;

        SELECT @SinyalSayisi = COUNT(*) FROM Sinyal;                         -- log mesaji icin

        -- 4. staging'i bosaltiyorum ve basari logunu yaziyorum
        DELETE FROM StagingFiyat;                                            -- ara tablo bir sonraki yukleme icin bos kalsin

        INSERT INTO IslemLog (Mesaj)                                         -- Hata kolonu NULL -> basarili islem
        VALUES (CONCAT(N'sp_GunlukYukleme tamamlandi: ', ISNULL(@Eklenen, 0), N' yeni, ',
                       ISNULL(@Guncellenen, 0), N' guncellenen fiyat, toplam ', @SinyalSayisi, N' sinyal'));

        COMMIT TRANSACTION;                                                  -- her sey basarili -> kalici yap

        -- cagirana (web sayfasina) ozet donduruyorum
        SELECT ISNULL(@Eklenen, 0) AS EklenenFiyat,
               ISNULL(@Guncellenen, 0) AS GuncellenenFiyat,
               @SinyalSayisi AS ToplamSinyal;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0
            ROLLBACK TRANSACTION;          -- yarim kalan her seyi geri aliyorum

        -- log'u rollback'ten SONRA yaziyorum, yoksa o da geri alinirdi
        INSERT INTO IslemLog (Mesaj, Hata)
        VALUES (N'sp_GunlukYukleme HATA, islem geri alindi', LEFT(ERROR_MESSAGE(), 500));

        THROW;                             -- hatayi cagirana da iletiyorum
    END CATCH
END;
GO

-- ---------------------------------------------------------------------
-- kullanim
-- ---------------------------------------------------------------------
-- 1) python veri/fiyat_cek.py      (csv olusur)
-- 2) python veri/staging_yukle.py  (csv -> StagingFiyat)
-- 3) EXEC sp_GunlukYukleme;
/*
EXEC sp_GunlukYukleme;
SELECT TOP 5 * FROM IslemLog ORDER BY LogId DESC;
*/

-- ---------------------------------------------------------------------
-- rollback testi: hatali bir satir tum yuklemeyi geri aldirir
-- ---------------------------------------------------------------------
-- Yuksek < Dusuk oldugu icin CK_FiyatGecmisi_YuksekDusuk kisitina takiliyor,
-- ayni paketteki dogru satir da eklenmiyor; IslemLog'a hata kaydi dusuyor
/*
DELETE FROM StagingFiyat;
INSERT INTO StagingFiyat (Sembol, Tarih, Acilis, Yuksek, Dusuk, Kapanis, Hacim) VALUES
    (N'THYAO', '2030-01-02', 300, 310, 295, 305, 1000),   -- dogru satir
    (N'GARAN', '2030-01-02', 120, 100, 130, 125, 1000);   -- hatali satir (yuksek < dusuk)

EXEC sp_GunlukYukleme;                                     -- hata verir

SELECT COUNT(*) AS EklenenOlmamali FROM FiyatGecmisi WHERE Tarih = '2030-01-02';   -- 0 gelmeli
SELECT TOP 1 * FROM IslemLog ORDER BY LogId DESC;                                    -- hata logu
DELETE FROM StagingFiyat;
*/
