using Microsoft.AspNetCore.SignalR;
using StockMarket.Web.Ticker;
using StockMarket.Types.Shared;

namespace StockMarket.Web.SignalR;

public sealed class TickerHub : Hub
{
    private readonly IPriceTicker priceTicker;

    public TickerHub(IPriceTicker ticker)
    {
        priceTicker = ticker;
    }

    public Task Start()
        => priceTicker.StartAsync();

    public Task Stop()
        => priceTicker.StopAsync();

    public TickerState GetState()
        => priceTicker.TickerState;
}
