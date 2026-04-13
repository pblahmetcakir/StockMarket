namespace StockMarket.Types.Shared;

public sealed class PriceTick
{
    public static readonly PriceTick Default
        = new();

    public string Symbol { get; set; } = string.Empty;
    public double Price { get; set; }
    public int Index { get; set; }
    public DateTime Utc { get; set; }
}
