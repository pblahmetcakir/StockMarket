namespace StockMarket.Types.Shared;

public sealed class FillDetails
{
    // For BUY, this is the newly created lot id; for SELL, the consumed lot id
    public string LotId { get; init; } = string.Empty;
    public int Quantity { get; init; }
    public double Price { get; init; }
    public double Value { get; init; }
    public double FeePortion { get; init; }
    public double RealizedPnl { get; init; }
}

