namespace StockMarket.Types.Shared
{
    public sealed class AppSettings
    {
        public int IntervalMs { get; set; }
        public GeneratorType GeneratorType { get; set; }
        public double StartPrice { get; set; }
        public double StartBalance { get; set; }
        public double FeePerTrade { get; set; }
        public double FeePerShare { get; set; }
        public double SlippageBps { get; set; } // Slippage expressed in basis points (1 bps = 0.01%)

        public static readonly AppSettings Default
            = NewDefault();

        public static readonly AppSettings Minimum
            = new()
            {
                IntervalMs = 500,
                GeneratorType = GeneratorType.Deterministic,
                StartBalance = 10,
                StartPrice = 10,
                FeePerTrade = 0,
                FeePerShare = 0,
                SlippageBps = 0
            };

        public static AppSettings NewDefault()
            => new()
            {
                IntervalMs = 1000,
                GeneratorType = GeneratorType.Deterministic,
                StartBalance = 10_000,
                StartPrice = 152.34,
                FeePerTrade = 1.00,
                FeePerShare = 0.01,
                SlippageBps = 5.0
            };
    }
}
