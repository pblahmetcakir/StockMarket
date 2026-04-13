using StockMarket.Types.Shared;

namespace StockMarket.Web.Ticker;

public sealed class PriceState
{
    public string Symbol { get; set; } = Company.Apple;
    public double CurrentPrice { get; set; }
    public int TickIndex { get; set; }
    public DateTime LastTickUtc { get; set; }
}
