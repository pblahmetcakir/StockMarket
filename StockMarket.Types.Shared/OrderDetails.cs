namespace StockMarket.Types.Shared
{
    public sealed class OrderDetails
    {
        public string? Symbol { get; init; }
        public int Quantity { get; init; }
        // Executed average price (after slippage)
        public double ExecutedPrice { get; init; }
        public double TotalCost { get; init; }
        public double NewCashBalance { get; init; }

        // Extended execution detail
        public string Side { get; init; } = string.Empty; // BUY/SELL
        public BookingMethod Method { get; init; } = BookingMethod.FIFO;
        // Base mid price used before slippage
        public double BasePrice { get; init; }
        // Slippage per share (signed; + for BUY, - for SELL)
        public double SlippagePerShare { get; init; }
        public double Fees { get; init; }
        public double RealizedPnl { get; init; }
        public List<FillDetails> Fills { get; init; } = new();
    }
}
