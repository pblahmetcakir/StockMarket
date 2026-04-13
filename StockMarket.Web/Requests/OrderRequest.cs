using StockMarket.Types.Shared;

namespace StockMarket.Web.Requests;

public sealed class OrderRequest
{
    public string Symbol { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public BookingMethod? BookingMethod { get; set; }
    public Dictionary<string, int>? SpecificLots { get; set; } // For Specific booking: lotId -> quantity
}
