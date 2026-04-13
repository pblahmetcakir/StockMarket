namespace StockMarket.Backend.PriceGenerators
{
    /// <summary>
    /// Nondeterministic, stochastic price series. New instance gives a new path.
    /// Model: Geometric Brownian Motion with optional mild mean reversion on log-price.
    /// Good for simulations and Monte Carlo style runs.
    /// </summary>
    public sealed class NondeterministicPriceGenerator : IPriceGenerator
    {
        private readonly double startPrice;
        private readonly double driftPerTick;       // drift per tick in log space
        private readonly double sigma;    // volatility per sqrt tick in log space
        private readonly double kappa;    // mean reversion strength on log-price
        private readonly double anchor;   // long-run anchor level for price

        private double lastLogPrice;
        private readonly Random random;

        private int lastIndex = -1;
        private double spareGaussian;
        private bool hasSpareGaussian = false;


        public NondeterministicPriceGenerator(
            double startPrice = 100.00,
            double driftPerTick = 0.00003,
            double sigma = 0.01,
            double kappa = 0.0005,
            double anchor = 100.00,
            int? seed = null)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(startPrice);
            ArgumentOutOfRangeException.ThrowIfNegative(sigma);
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(anchor);

            this.startPrice = startPrice;
            this.driftPerTick = driftPerTick;
            this.sigma = sigma;
            this.kappa = kappa;
            this.anchor = anchor;
            lastLogPrice = Math.Log(this.startPrice);

            random = seed.HasValue ? new Random(seed.Value) : new Random();
        }

        public double GeneratePrice(int index)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(index);

            // If we need to rewind, recompute from scratch to preserve path consistency
            if (index <= lastIndex)
            {
                lastIndex = -1;
                lastLogPrice = Math.Log(startPrice);
                hasSpareGaussian = false;
            }

            while (lastIndex < index)
            {
                StepOneTick();
                lastIndex++;
            }

            double price = Math.Exp(lastLogPrice);
            return Math.Max(0.01, Math.Round(price, 2, MidpointRounding.AwayFromZero));
        }

        private void StepOneTick()
        {
            // Ornstein-Uhlenbeck mean reversion in log space toward log(anchor)
            double logAnchor = Math.Log(anchor);
            double reversion = kappa * (logAnchor - lastLogPrice);

            // GBM increment on log-price: mu - 0.5 sigma^2 + sigma * Z
            double z = NextStandardNormal();
            double drift = driftPerTick - 0.5 * sigma * sigma;
            double dLog = reversion + drift + sigma * z;

            // Soft clamp extreme shocks to avoid absurd moves
            if (dLog > 0.15) dLog = 0.15;        // about +16 percent move
            if (dLog < -0.15) dLog = -0.15;      // about -14 percent move

            lastLogPrice += dLog;
        }

        private double NextStandardNormal()
        {
            if (hasSpareGaussian)
            {
                hasSpareGaussian = false;
                return spareGaussian;
            }

            // Box-Muller transform
            double u1, u2;
            do
            {
                u1 = random.NextDouble();
                u2 = random.NextDouble();
                // avoid log(0)
                if (u1 < 1e-12) u1 = 1e-12;
                double r = Math.Sqrt(-2.0 * Math.Log(u1));
                double theta = 2.0 * Math.PI * u2;
                spareGaussian = r * Math.Sin(theta);
                hasSpareGaussian = true;
                return r * Math.Cos(theta);
            } while (false);
        }
    }
}
