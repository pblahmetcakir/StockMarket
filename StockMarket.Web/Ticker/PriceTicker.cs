using Microsoft.AspNetCore.SignalR;
using StockMarket.Backend.PriceGenerators;
using StockMarket.Types.Shared;
using StockMarket.Web.SignalR;

namespace StockMarket.Web.Ticker;

public sealed class PriceTicker : IPriceTicker
{
    private readonly IHubContext<TickerHub> hub;
    private readonly PriceState priceState;

    private readonly object lockObj = new();

    private IPriceGenerator priceGenerator;

    private CancellationTokenSource? cts;
    private Task? loop;

    public TickerState TickerState { get; private set; } = new();

    public PriceTicker(
        IHubContext<TickerHub> hub,
        PriceState priceState)
    {
        this.hub = hub;
        this.priceState = priceState;

        Reset(AppSettings.Default);
    }

    public Task StartAsync(CancellationToken cancellationToken = default)
    {
        if (TickerState.Status == TickerStatus.Running)
            return Task.CompletedTask;

        cts = new CancellationTokenSource();

        TickerState.Status = TickerStatus.Running;
        loop = RunAsync(cts.Token);

        return Task.CompletedTask;
    }

    public Task StopAsync()
    {
        TickerState.Status = TickerStatus.Stopped;

        cts?.Cancel();

        return Task.CompletedTask;
    }

    public void Reset(AppSettings appSettings)
    {
        lock (lockObj)
        {
            TickerState.Interval = TimeSpan.FromMilliseconds(appSettings.IntervalMs);
            priceGenerator = appSettings.GeneratorType switch
            {
                GeneratorType.Deterministic => new DeterministicPriceGenerator(appSettings.StartPrice),
                GeneratorType.Nondeterministic => new NondeterministicPriceGenerator(appSettings.StartPrice),
                _ => new DeterministicPriceGenerator(appSettings.StartPrice),
            };

            priceState.Symbol = Company.Apple;
            priceState.CurrentPrice = appSettings.StartPrice;
            priceState.TickIndex = 0;
            priceState.LastTickUtc = DateTime.UtcNow;
        }
    }

    private async Task RunAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                if (TickerState.Status == TickerStatus.Running)
                {
                    lock (lockObj)
                    {
                        priceState.TickIndex++;
                        priceState.CurrentPrice = priceGenerator.GeneratePrice(priceState.TickIndex);
                    }

                    var tick = new PriceTick
                    {
                        Symbol = priceState.Symbol,
                        Price = priceState.CurrentPrice,
                        Index = priceState.TickIndex,
                        Utc = DateTime.UtcNow
                    };

                    await hub.Clients.All.SendAsync("ReceivePriceTick", tick, ct);
                }

                await Task.Delay(TickerState.Interval, ct);
            }
            catch (TaskCanceledException)
            {
                break;
            }
            catch
            {
                await Task.Delay(TimeSpan.FromMilliseconds(500), ct);
            }
        }
    }
}
