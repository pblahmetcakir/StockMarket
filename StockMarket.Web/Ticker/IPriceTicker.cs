using StockMarket.Types.Shared;

namespace StockMarket.Web.Ticker;

public interface IPriceTicker
{
    TickerState TickerState { get; }

    Task StartAsync(CancellationToken cancellationToken = default);
    Task StopAsync();

    void Reset(AppSettings appSettings);
}
