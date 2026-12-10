using BistWeb.Models;
using BistWeb.Veri;
using Microsoft.AspNetCore.Mvc;

namespace BistWeb.Controllers
{
    // AnlikFiyat tablosunu gosteren sayfa. tablo veri/canli_fiyat.py ile doluyor.
    // sayfa her 30 saniyede tabloyu (Tablo action'i) yeniden cekiyor.
    public class CanliFiyatController : Controller
    {
        private readonly Veritabani _db;
        public CanliFiyatController(Veritabani db) => _db = db;

        public IActionResult Index() => View(Oku());

        public IActionResult Tablo() => PartialView("_Tablo", Oku());

        // degisim yuzdesini tabloda tutmuyorum, sorguda hesapliyorum
        private List<AnlikFiyatSatiri> Oku() => _db.Listele(@"
            SELECT a.HisseId, h.Sembol, h.SirketAdi, s.SektorAdi, a.SonFiyat, a.OncekiKapanis,
                   CAST((a.SonFiyat - a.OncekiKapanis) * 100.0 / NULLIF(a.OncekiKapanis, 0) AS DECIMAL(8,2)) AS DegisimYuzde,
                   a.GuncellemeZamani
            FROM AnlikFiyat a
            JOIN Hisse h  ON h.HisseId = a.HisseId
            JOIN Sektor s ON s.SektorId = h.SektorId
            ORDER BY h.Sembol",
            r => new AnlikFiyatSatiri
            {
                HisseId = (int)r["HisseId"],
                Sembol = (string)r["Sembol"],
                SirketAdi = (string)r["SirketAdi"],
                SektorAdi = (string)r["SektorAdi"],
                SonFiyat = (decimal)r["SonFiyat"],
                OncekiKapanis = r.DecimalYaDaNull("OncekiKapanis"),
                DegisimYuzde = r.DecimalYaDaNull("DegisimYuzde"),
                GuncellemeZamani = (DateTime)r["GuncellemeZamani"],
            });
    }
}
