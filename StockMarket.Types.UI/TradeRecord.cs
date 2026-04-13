namespace StockMarket.Types.UI;

public sealed class TradeRecord
{
    public DateTime Time { get; set; }
    public string Side { get; set; } = string.Empty; // BUY/SELL
    public int Qty { get; set; }
    public double Price { get; set; }
    public string Status { get; set; } = string.Empty; // Executed/Failed
    public string Method { get; set; } = string.Empty; // FIFO/LIFO/Specific
    public double Fees { get; set; }
    public double RealizedPnl { get; set; }
}
