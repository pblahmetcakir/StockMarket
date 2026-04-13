using StockMarket.Types.Shared;

namespace StockMarket.Backend.Services
{
    public interface IAppService
    {
        Result<AppSettings> Reset(int intervalMs, GeneratorType generatorType, double startBalance, double startPrice,
            double feePerTrade = 0, double feePerShare = 0, double slippageBps = 0);

        Result<ClientDto> GetClient();

        Result<OrderDetails> PlaceBuyOrder(string symbol, int quantity, double basePrice);
        Result<OrderDetails> PlaceSellOrder(string symbol, int quantity, double basePrice, BookingMethod method, Dictionary<string, int>? specificLots);
    }
}
