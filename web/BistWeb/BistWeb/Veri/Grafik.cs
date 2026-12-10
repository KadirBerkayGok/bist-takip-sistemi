using System.Globalization;
using Microsoft.AspNetCore.Html;

namespace BistWeb.Veri
{
    // tablolardaki kucuk cizgi grafikleri (sparkline).
    // internet olmasa da calissin diye kutuphane kullanmadan SVG olarak uretiyorum.
    public static class Grafik
    {
        public static IHtmlContent Sparkline(IReadOnlyList<decimal> degerler, int genislik = 110, int yukseklik = 30)
        {
            if (degerler.Count < 2) return HtmlString.Empty;                       // cizmek icin en az 2 nokta lazim

            decimal min = degerler.Min(), max = degerler.Max();                     // dikey olcek icin en kucuk / en buyuk
            if (max == min) max = min + 1;                                          // duz cizgide sifira bolme olmasin

            string F(double v) => v.ToString("0.#", CultureInfo.InvariantCulture);  // svg'de ondalik ayraci nokta olmali
            var noktalar = degerler.Select((d, i) =>
                $"{F(i * (genislik - 2.0) / (degerler.Count - 1) + 1)}," +          // x: soldan saga esit aralik
                $"{F((double)((max - d) / (max - min)) * (yukseklik - 4) + 2)}");    // y: buyuk deger yukarida

            bool yukseldi = degerler[^1] >= degerler[0];                            // donemin sonu basindan yuksek mi
            string renk = yukseldi ? "#16a34a" : "#dc2626";                         // yesil / kirmizi

            return new HtmlString(
                $"<svg class=\"sparkline\" width=\"{genislik}\" height=\"{yukseklik}\" viewBox=\"0 0 {genislik} {yukseklik}\" aria-hidden=\"true\">" +
                $"<polyline points=\"{string.Join(' ', noktalar)}\" fill=\"none\" stroke=\"{renk}\" stroke-width=\"1.6\" stroke-linejoin=\"round\" />" +
                "</svg>");
        }
    }
}
