namespace StockMarket.Backend.PriceGenerators
{
    /// <summary>
    /// Deterministic, repeatable price series. Same inputs yield the same outputs every run.
    /// Model: log-price = log(S0) + drift * t + seasonal waves
    /// Good for demos, backfills, reproducible tests.
    /// </summary>
    public sealed class DeterministicPriceGenerator : IPriceGenerator
    {
        private readonly double startPrice;
        private readonly double driftPerTick;   // e.g., 0.0001 means ~0.01% per tick drift
        private readonly int periodShort;       // ticks
        private readonly int periodLong;        // ticks
        private readonly double ampShort;       // amplitude as fraction in log space
        private readonly double ampLong;        // amplitude as fraction in log space

        public DeterministicPriceGenerator(
            double startPrice = 100.00,
            double driftPerTick = 0.00005,
            int periodShort = 60,
            int periodLong = 6 * 60,
            double ampShort = 0.0025,
            double ampLong = 0.01)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(startPrice);
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(periodShort);
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(periodLong);

            this.startPrice = startPrice;
            this.driftPerTick = driftPerTick;
            this.periodShort = periodShort;
            this.periodLong = periodLong;
            this.ampShort = ampShort;
            this.ampLong = ampLong;
        }

        public double GeneratePrice(int index)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(index);

            // Deterministic, smooth components
            var baseLog = Math.Log(startPrice) + driftPerTick * index;

            // Two sinusoidal components to mimic intraday and slower cycles
            var twoPiIndex = 2.0 * Math.PI * index;
            var shortWave = ampShort * Math.Sin(twoPiIndex / periodShort);
            var longWave = ampLong * Math.Sin(twoPiIndex / periodLong);

            var logPrice = baseLog + shortWave + longWave;
            var price = Math.Exp(logPrice);

            // Round to cents, clamp to a sensible floor
            return Math.Max(0.01, Math.Round(price, 2, MidpointRounding.AwayFromZero));
        }
    }
}
