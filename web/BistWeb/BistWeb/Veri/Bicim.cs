using System.Globalization;

namespace BistWeb.Veri
{
    // ekranda sayilari ve tarihleri turkce gostermek icin
    // (form verisi invariant kulturle okunuyor, sadece gosterim turkce)
    public static class Bicim
    {
        private static readonly CultureInfo Tr = new("tr-TR");

        public static string Fiyat(decimal? d) => d is null ? "-" : d.Value.ToString("N2", Tr);
        public static string Para(decimal? d) => d is null ? "-" : d.Value.ToString("N2", Tr) + " ₺";
        public static string Sayi(long? n) => n is null ? "-" : n.Value.ToString("N0", Tr);
        public static string Yuzde(decimal? d) => d is null ? "-" : (d > 0 ? "+" : "") + d.Value.ToString("N2", Tr) + "%";
        public static string Tarih(DateTime? t) => t is null ? "-" : t.Value.ToString("dd.MM.yyyy", Tr);
        public static string TarihSaat(DateTime? t) => t is null ? "-" : t.Value.ToString("dd.MM.yyyy HH:mm:ss", Tr);

        // pozitif yesil, negatif kirmizi (yazi rengi)
        public static string RenkSinifi(decimal? d) => d is null || d == 0 ? "" : d > 0 ? "text-success" : "text-danger";

        // yuzde "hap"inin css sinifi (site.css: .degisim.yukari / .asagi / .sabit)
        public static string DegisimSinifi(decimal? d) => d is null || d == 0 ? "degisim sabit" : d > 0 ? "degisim yukari" : "degisim asagi";

        // yuzde + ok isareti: "▲ +2,70%"
        public static string OkluYuzde(decimal? d) => d is null ? "-" : (d > 0 ? "▲ " : d < 0 ? "▼ " : "") + Yuzde(d);
    }
}
