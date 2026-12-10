using System.Diagnostics;
using BistWeb.Models;
using BistWeb.Veri;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace BistWeb.Controllers
{
    // =====================================================================
    // raporlar sayfasi: hazir SQL sorgulari.
    // ekranda gosterilen SQL metni ile calistirilan SQL AYNI string (asagidaki liste).
    // sunumda hem sonucu hem sorguyu tek ekranda gostermek icin.
    // =====================================================================
    [YoneticiGerekli]
    public class RaporController : Controller
    {
        private readonly Veritabani _db;
        public RaporController(Veritabani db) => _db = db;

        // ---------------------------------------------------------------
        // rapor listesi
        // ---------------------------------------------------------------
        private static readonly List<RaporTanimi> Raporlar =
        [
            new()
            {
                Anahtar = "en-cok-islem",
                Baslik = "En çok işlem yapılan hisseler",
                Aciklama = "Müşterilerin en çok alıp sattığı hisseler; alınan / satılan lot, işlem hacmi ve kaç farklı müşterinin işlem yaptığı.",
                Kavramlar = "JOIN · GROUP BY · COUNT(DISTINCT) · SUM(CASE)",
                Sql = """
SELECT TOP 10
       h.Sembol,
       h.SirketAdi,
       COUNT(*)                                                   AS IslemSayisi,
       SUM(CASE WHEN p.IslemTuru = N'ALIS'  THEN p.Adet ELSE 0 END) AS AlinanLot,
       SUM(CASE WHEN p.IslemTuru = N'SATIS' THEN p.Adet ELSE 0 END) AS SatilanLot,
       SUM(p.Adet * p.Fiyat)                                      AS IslemHacmi,
       COUNT(DISTINCT p.KullaniciId)                              AS MusteriSayisi
FROM PortfoyIslem p
JOIN Hisse h ON h.HisseId = p.HisseId
GROUP BY h.Sembol, h.SirketAdi
ORDER BY IslemSayisi DESC, IslemHacmi DESC;
""",
            },
            new()
            {
                Anahtar = "sektor-getiri",
                Baslik = "Sektör bazında ortalama getiri",
                Aciklama = "Her hisse için fn_HisseGetiri fonksiyonu 1 ay (21 gün) ve 1 yıl (252 gün) için çalıştırılıyor, sonuçlar sektöre göre ortalanıyor.",
                Kavramlar = "Table-valued function · CROSS APPLY · GROUP BY · AVG / MAX / MIN",
                Sql = """
SELECT s.SektorAdi,
       COUNT(*)                                   AS HisseSayisi,
       CAST(AVG(g1.GetiriYuzde) AS DECIMAL(8,2))  AS OrtGetiri1Ay,
       CAST(AVG(g12.GetiriYuzde) AS DECIMAL(8,2)) AS OrtGetiri1Yil,
       MAX(g12.GetiriYuzde)                       AS EnIyi1Yil,
       MIN(g12.GetiriYuzde)                       AS EnKotu1Yil
FROM Hisse h
JOIN Sektor s ON s.SektorId = h.SektorId
CROSS APPLY dbo.fn_HisseGetiri(h.HisseId, 21)  g1    -- son 1 ay
CROSS APPLY dbo.fn_HisseGetiri(h.HisseId, 252) g12   -- son 1 yil
WHERE g12.GetiriYuzde IS NOT NULL                    -- fiyat gecmisi olmayan hisseler haric
GROUP BY s.SektorAdi
ORDER BY OrtGetiri1Yil DESC;
""",
            },
            new()
            {
                Anahtar = "karli-musteri",
                Baslik = "En kârlı müşteriler",
                Aciklama = "Kâr/zarar = satışlardan gelen para − alışlara giden para + elde kalan hisselerin bugünkü değeri (fn_PortfoyDegeri).",
                Kavramlar = "Scalar function · LEFT JOIN · GROUP BY · ISNULL",
                Sql = """
SELECT k.KullaniciAdi,
       k.Bakiye                               AS Nakit,
       dbo.fn_PortfoyDegeri(k.KullaniciId)    AS HisseDegeri,
       k.Bakiye + dbo.fn_PortfoyDegeri(k.KullaniciId) AS ToplamVarlik,
       COUNT(p.IslemId)                       AS IslemSayisi,
       ISNULL(SUM(CASE WHEN p.IslemTuru = N'SATIS' THEN p.Adet * p.Fiyat
                       ELSE -p.Adet * p.Fiyat END), 0)
         + dbo.fn_PortfoyDegeri(k.KullaniciId) AS KarZarar
FROM Kullanici k
LEFT JOIN PortfoyIslem p ON p.KullaniciId = k.KullaniciId   -- islemi olmayan musteri de listelensin
WHERE k.Rol = N'MUSTERI'
GROUP BY k.KullaniciId, k.KullaniciAdi, k.Bakiye
ORDER BY KarZarar DESC;
""",
            },
            new()
            {
                Anahtar = "sinyal-basari",
                Baslik = "Sinyal başarı oranı (strateji işe yarıyor mu?)",
                Aciklama = "Her sinyalden 20 işlem günü sonra fiyat ne olmuş: AL'dan sonra yükseldiyse, SAT'tan sonra düştüyse başarılı. ROLLUP en alta TOPLAM satırı ekliyor.",
                Kavramlar = "LEAD() · View · GROUP BY ROLLUP · GROUPING()",
                Sql = """
SELECT CASE WHEN GROUPING(SinyalTuru) = 1 THEN N'TOPLAM' ELSE SinyalTuru END AS SinyalTuru,
       COUNT(*)                                                   AS SinyalSayisi,
       SUM(Basarili)                                              AS Basarili,
       CAST(100.0 * SUM(Basarili) / COUNT(*) AS DECIMAL(5,1))     AS BasariYuzde,
       CAST(AVG(Getiri20Gun) AS DECIMAL(6,2))                     AS Ort20GunGetiri,
       MAX(Getiri20Gun)                                           AS EnIyi,
       MIN(Getiri20Gun)                                           AS EnKotu
FROM vw_SinyalBasari
WHERE Basarili IS NOT NULL          -- uzerinden 20 gun gecmemis sinyaller haric
GROUP BY ROLLUP (SinyalTuru);
""",
            },
            new()
            {
                Anahtar = "sinyal-sektor",
                Baslik = "Sektörlere göre sinyal başarısı",
                Aciklama = "Strateji hangi sektörde daha iyi çalışıyor? En az 5 sinyali olan sektörler (HAVING).",
                Kavramlar = "View · GROUP BY · HAVING · AVG(CAST)",
                Sql = """
SELECT SektorAdi,
       COUNT(*)                                               AS SinyalSayisi,
       SUM(CASE WHEN SinyalTuru = N'AL' THEN 1 ELSE 0 END)    AS AlSinyali,
       SUM(CASE WHEN SinyalTuru = N'SAT' THEN 1 ELSE 0 END)   AS SatSinyali,
       CAST(100.0 * SUM(Basarili) / COUNT(*) AS DECIMAL(5,1)) AS BasariYuzde,
       CAST(AVG(Getiri20Gun) AS DECIMAL(6,2))                 AS Ort20GunGetiri
FROM vw_SinyalBasari
WHERE Basarili IS NOT NULL
GROUP BY SektorAdi
HAVING COUNT(*) >= 5
ORDER BY BasariYuzde DESC;
""",
            },
            new()
            {
                Anahtar = "rsi",
                Baslik = "RSI ve Bollinger: son durum",
                Aciklama = "Her hissenin son günkü RSI(14) değeri ve Bollinger bandındaki yeri. RSI 70 üstü aşırı alım, 30 altı aşırı satım kabul edilir. (Bütün geçmiş üzerinden pencere hesabı yaptığı için 1-2 sn sürebilir.)",
                Kavramlar = "LAG · SUM/AVG/STDEVP/MAX/MIN OVER (ROWS BETWEEN) · WINDOW · ROW_NUMBER",
                Sql = """
WITH Son AS (
    SELECT *, ROW_NUMBER() OVER (PARTITION BY HisseId ORDER BY Tarih DESC) AS rn
    FROM vw_GelismisGosterge
)
SELECT h.Sembol,
       s.Tarih,
       s.Kapanis,
       s.RSI14,
       CASE WHEN s.RSI14 >= 70 THEN N'Aşırı alım'
            WHEN s.RSI14 <= 30 THEN N'Aşırı satım'
            ELSE N'Normal' END                       AS RsiDurum,
       s.BollingerAlt,
       s.BollingerUst,
       CASE WHEN s.Kapanis > s.BollingerUst THEN N'Bandın üstünde'
            WHEN s.Kapanis < s.BollingerAlt THEN N'Bandın altında'
            ELSE N'Band içinde' END                  AS BandKonumu,
       s.Yuksek52H,
       s.Dusuk52H
FROM Son s
JOIN Hisse h ON h.HisseId = s.HisseId
WHERE s.rn = 1                                       -- her hissenin en son gunu
ORDER BY s.RSI14 DESC;
""",
            },
            new()
            {
                Anahtar = "sektor-sira",
                Baslik = "Sektör içi sıralama (son 20 gün)",
                Aciklama = "Her hisse kendi sektöründe ve tüm piyasada 20 günlük getirisine göre kaçıncı?",
                Kavramlar = "RANK() OVER (PARTITION BY) · COUNT(*) OVER · CROSS APPLY",
                Sql = """
SELECT SektorAdi,
       SektorIciSira,
       SektordekiHisse,
       Sembol,
       Getiri20Gun,
       GenelSira
FROM vw_SektorSiralama
ORDER BY SektorAdi, SektorIciSira;
""",
            },
            new()
            {
                Anahtar = "bakiye-gecmisi",
                Baslik = "Bakiye değişiklik geçmişi (audit)",
                Aciklama = "trg_Kullanici_BakiyeGecmisi trigger'ının yazdığı denetim kayıtları: eski / yeni bakiye, kaynak (prosedür, trigger, elle) ve kim yaptı.",
                Kavramlar = "AFTER UPDATE trigger · inserted / deleted · SESSION_CONTEXT · computed column",
                Sql = """
SELECT TOP 50
       b.Zaman,
       k.KullaniciAdi,
       b.EskiBakiye,
       b.YeniBakiye,
       b.Fark,                -- hesaplanan kolon: YeniBakiye - EskiBakiye
       b.Kaynak,
       b.Degistiren
FROM BakiyeGecmisi b
JOIN Kullanici k ON k.KullaniciId = b.KullaniciId
ORDER BY b.KayitId DESC;
""",
            },
            new()
            {
                Anahtar = "alarm-ozet",
                Baslik = "Fiyat alarmları özeti",
                Aciklama = "Hangi hisselere kaç alarm kurulmuş, kaçı çalışmış. Hiç alarmı olmayan hisseler gelmesin diye INNER JOIN.",
                Kavramlar = "GROUP BY · SUM(CASE) · MAX · alt sorgu",
                Sql = """
SELECT h.Sembol,
       COUNT(*)                                           AS ToplamAlarm,
       SUM(CASE WHEN a.Aktif = 1 THEN 1 ELSE 0 END)       AS Bekleyen,
       SUM(CASE WHEN a.Aktif = 0 THEN 1 ELSE 0 END)       AS Calisan,
       MAX(a.TetiklenmeZamani)                            AS SonCalisma,
       (SELECT COUNT(*) FROM Bildirim bl
        JOIN FiyatAlarm a2 ON a2.AlarmId = bl.AlarmId
        WHERE a2.HisseId = h.HisseId)                     AS BildirimSayisi
FROM FiyatAlarm a
JOIN Hisse h ON h.HisseId = a.HisseId
GROUP BY h.HisseId, h.Sembol
ORDER BY ToplamAlarm DESC;
""",
            },
        ];

        public IActionResult Index(string? r)
        {
            var secili = Raporlar.FirstOrDefault(x => x.Anahtar == r) ?? Raporlar[0];   // secilmediyse ilk rapor
            var sayfa = new RaporSayfa { Raporlar = Raporlar, Secili = secili };
            var sure = Stopwatch.StartNew();                                             // sorgu suresini olcuyorum
            try
            {
                (sayfa.Kolonlar, sayfa.Satirlar) = _db.Tablo(secili.Sql);
            }
            catch (SqlException ex)
            {
                sayfa.Hata = ex.Message;                                                 // or. ilgili sql dosyasi calistirilmamis
            }
            sayfa.SureMs = sure.Elapsed.TotalMilliseconds;
            return View(sayfa);
        }

        // ayni raporu CSV olarak indir
        public IActionResult Csv(string r)
        {
            var secili = Raporlar.FirstOrDefault(x => x.Anahtar == r);
            if (secili is null) return NotFound();
            var (kolonlar, satirlar) = _db.Tablo(secili.Sql);
            return Veri.Csv.Dosya("rapor_" + secili.Anahtar, kolonlar, satirlar);
        }
    }
}
