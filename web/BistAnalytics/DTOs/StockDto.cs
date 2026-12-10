
namespace BistAnalytics.DTOs;

public sealed class StockDto
{
    public int HisseId { get; set; }
    public string Sembol { get; set; } = "";
    public string SirketAdi { get; set; } = "";
    public string SektorAdi { get; set; } = "";
    public decimal? SonFiyat { get; set; }
    public decimal? OncekiKapanis { get; set; }
    public decimal? DegisimYuzdesi { get; set; }
    public DateTime? GuncellemeZamani { get; set; }
}
