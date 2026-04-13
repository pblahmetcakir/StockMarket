namespace StockMarket.Types.Shared;

public sealed class LotDto
{
    public string Id { get; set; } = string.Empty;
    public string Symbol { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public int Remaining { get; set; }
    public double Price { get; set; }
    public DateTime CreatedUtc { get; set; }
}

