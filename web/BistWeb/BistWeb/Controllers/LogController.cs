using BistWeb.Models;
using BistWeb.Veri;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using static BistWeb.Veri.Veritabani;

namespace BistWeb.Controllers
{
    // IslemLog tablosunun sayfasi: normal islemler ve hatalar ayri sekmelerde
    [YoneticiGerekli]                                              // musteri loglari goremez
    public class LogController : Controller
    {
        private readonly Veritabani _db;
        public LogController(Veritabani db) => _db = db;

        // tur: "hepsi", "islem" (Hata IS NULL) veya "hata" (Hata IS NOT NULL)
        public IActionResult Index(string tur = "hepsi")
        {
            if (tur is not ("hepsi" or "islem" or "hata")) tur = "hepsi";     // bilinmeyen deger gelirse hepsi

            var sayfa = new LogSayfa { Tur = tur };
            sayfa.Kayitlar = _db.Listele(@"
                SELECT TOP 300 LogId, Zaman, Mesaj, Hata
                FROM IslemLog
                WHERE @Tur = N'hepsi'                                         -- filtre yok
                   OR (@Tur = N'islem' AND Hata IS NULL)                      -- sadece basarili islemler
                   OR (@Tur = N'hata'  AND Hata IS NOT NULL)                  -- sadece hatalar
                ORDER BY LogId DESC",                                         // en yeni ustte
                LogOku, P("@Tur", tur));

            // sekmelerdeki sayilar
            sayfa.ToplamSayi = Convert.ToInt32(_db.Deger("SELECT COUNT(*) FROM IslemLog"));
            sayfa.HataSayisi = Convert.ToInt32(_db.Deger("SELECT COUNT(*) FROM IslemLog WHERE Hata IS NOT NULL"));
            return View(sayfa);
        }

        // ana sayfa da ayni okuma fonksiyonunu kullaniyor
        internal static LogKaydi LogOku(SqlDataReader r) => new()
        {
            LogId = (int)r["LogId"],
            Zaman = (DateTime)r["Zaman"],
            Mesaj = (string)r["Mesaj"],
            Hata = r.MetinYaDaNull("Hata"),
        };
    }
}
