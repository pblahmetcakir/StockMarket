namespace StockMarket.Types.Shared;

public sealed class TickerState
{
    public TimeSpan Interval { get; set; }
    public TickerStatus Status { get; set; }
}
