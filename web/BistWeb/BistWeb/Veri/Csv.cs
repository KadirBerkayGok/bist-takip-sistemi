using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Mvc;

namespace BistWeb.Veri
{
    // ---------------------------------------------------------------------
    // CSV disa aktarma (Excel'de acilabilir)
    //   - ayirici noktali virgul (;): turkce Excel'de virgul ondalik ayraci oldugu icin
    //   - sayilar turkce bicimde (1234,56)
    //   - dosyanin basinda UTF-8 BOM: Excel turkce karakterleri (ş, ğ, İ) dogru gostersin
    // ---------------------------------------------------------------------
    public static class Csv
    {
        private static readonly CultureInfo Tr = new("tr-TR");

        public static FileContentResult Dosya(string dosyaAdi, IEnumerable<string> basliklar, IEnumerable<IEnumerable<object?>> satirlar)
        {
            var sb = new StringBuilder();
            sb.AppendLine(string.Join(";", basliklar.Select(Hucre)));                 // ilk satir: kolon adlari
            foreach (var satir in satirlar)
                sb.AppendLine(string.Join(";", satir.Select(Hucre)));                  // her kayit bir satir

            var bom = Encoding.UTF8.GetPreamble();                                     // EF BB BF
            var icerik = bom.Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
            return new FileContentResult(icerik, "text/csv; charset=utf-8")
            {
                FileDownloadName = $"{dosyaAdi}_{DateTime.Now:yyyyMMdd_HHmm}.csv",     // or. islemlerim_20261210_1530.csv
            };
        }

        // tek hucre: degeri metne cevir, icinde ; " veya satir sonu varsa tirnak icine al
        private static string Hucre(object? deger)
        {
            string metin = deger switch
            {
                null => "",
                DateTime t => t.TimeOfDay == TimeSpan.Zero ? t.ToString("dd.MM.yyyy", Tr) : t.ToString("dd.MM.yyyy HH:mm", Tr),
                decimal d => d.ToString("0.##", Tr),
                double d => d.ToString("0.##", Tr),
                bool b => b ? "Evet" : "Hayır",
                _ => Convert.ToString(deger, Tr) ?? "",
            };
            if (metin.IndexOfAny([';', '"', '\n', '\r']) >= 0)
                metin = "\"" + metin.Replace("\"", "\"\"") + "\"";                     // CSV kurali: " -> ""
            return metin;
        }
    }
}
