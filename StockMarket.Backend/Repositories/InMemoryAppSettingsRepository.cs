using StockMarket.Types.Shared;

namespace StockMarket.Backend.Repositories;

public sealed class InMemoryAppSettingsRepository : IAppSettingsRepository
{
    private AppSettings current = AppSettings.Default;

    public AppSettings Get()
        => new()
        {
            IntervalMs = current.IntervalMs,
            GeneratorType = current.GeneratorType,
            StartPrice = current.StartPrice,
            StartBalance = current.StartBalance,
            FeePerTrade = current.FeePerTrade,
            FeePerShare = current.FeePerShare,
            SlippageBps = current.SlippageBps
        };

    public void Set(AppSettings settings)
    {
        current = settings;
    }
}

