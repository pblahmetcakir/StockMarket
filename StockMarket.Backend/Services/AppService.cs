using StockMarket.Backend.Entities;
using StockMarket.Backend.Repositories;
using StockMarket.Types.Shared;

namespace StockMarket.Backend.Services
{
    public sealed class AppService : IAppService
    {
        private readonly IClientRepository clientRepository;
        private readonly IAppSettingsRepository appSettingsRepository;

        public AppService(
            IClientRepository clientRepository,
            IAppSettingsRepository appSettingsRepository)
        {
            this.clientRepository = clientRepository;
            this.appSettingsRepository = appSettingsRepository;
        }

        public Result<AppSettings> Reset(int intervalMs, GeneratorType generatorType, double startBalance, double startPrice,
            double feePerTrade = 0, double feePerShare = 0, double slippageBps = 0)
        {
            var minSettings = AppSettings.Minimum;

            var appSettings = new AppSettings
            {
                IntervalMs = intervalMs < minSettings.IntervalMs ? minSettings.IntervalMs : intervalMs,
                GeneratorType = generatorType,
                StartBalance = startBalance < minSettings.StartBalance ? minSettings.StartBalance : startBalance,
                StartPrice = startPrice < minSettings.StartPrice ? minSettings.StartPrice : startPrice,
                FeePerTrade = feePerTrade < 0 ? 0 : feePerTrade,
                FeePerShare = feePerShare < 0 ? 0 : feePerShare,
                SlippageBps = slippageBps < 0 ? 0 : slippageBps
            };
            appSettingsRepository.Set(appSettings);

            var newClient = Client.NewDefault();
            clientRepository.Set(newClient);

            return new Result<AppSettings> { Success = true, Message = "App reset was successful", Data = appSettings };
        }

        public Result<ClientDto> GetClient()
        {
            var client = clientRepository.Get();
            var clientDto = new ClientDto
            {
                Id = client.Id,
                Balance = client.Balance,
                Positions = client.Positions.ToDictionary(),
                LotsBySymbol = client.LotsBySymbol.ToDictionary(
                    kvp => kvp.Key,
                    kvp => kvp.Value.Select(l => new LotDto
                    {
                        Id = l.Id,
                        Symbol = l.Symbol,
                        Quantity = l.Quantity,
                        Remaining = l.Remaining,
                        Price = l.Price,
                        CreatedUtc = l.CreatedUtc
                    }).ToList()
                )
            };
            return new Result<ClientDto> { Success = true, Data = clientDto };
        }

        public Result<OrderDetails> PlaceBuyOrder(string symbol, int quantity, double basePrice)
        {
            var client = clientRepository.Get();
            var appSettings = appSettingsRepository.Get();

            if (string.IsNullOrWhiteSpace(symbol))
                return new Result<OrderDetails> { Success = false, Message = "Symbol is required." };
            if (quantity <= 0)
                return new Result<OrderDetails> { Success = false, Message = "Quantity must be positive." };
            if (basePrice <= 0)
                return new Result<OrderDetails> { Success = false, Message = "Invalid base price." };

            double slippagePct = ComputeSlippagePct(appSettings, quantity);
            double execPrice = Math.Round(basePrice * (1.0 + slippagePct), 2, MidpointRounding.AwayFromZero);

            double fees = Math.Round(appSettings.FeePerTrade + appSettings.FeePerShare * quantity, 2, MidpointRounding.AwayFromZero);
            double notional = execPrice * quantity;
            double totalCost = notional + fees;

            if (client.Balance < totalCost)
            {
                return new Result<OrderDetails>
                {
                    Success = false,
                    Message = $"Insufficient funds. Required {totalCost.ToPriceStr()}, available {client.Balance.ToPriceStr()}."
                };
            }

            client.Balance -= totalCost;

            if (!client.Positions.TryGetValue(symbol, out var shares))
                client.Positions[symbol] = quantity;
            else
                client.Positions[symbol] = shares + quantity;

            if (!client.LotsBySymbol.TryGetValue(symbol, out var lots))
            {
                lots = [];
                client.LotsBySymbol[symbol] = lots;
            }

            var lot = new LotDto
            {
                Id = Guid.NewGuid().ToString("N"),
                Symbol = symbol,
                Quantity = quantity,
                Remaining = quantity,
                Price = execPrice,
                CreatedUtc = DateTime.UtcNow
            };
            lots.Add(lot);

            var details = new OrderDetails
            {
                Symbol = symbol,
                Quantity = quantity,
                Side = "BUY",
                Method = BookingMethod.FIFO,
                BasePrice = basePrice,
                SlippagePerShare = Math.Round(execPrice - basePrice, 2, MidpointRounding.AwayFromZero),
                ExecutedPrice = execPrice,
                TotalCost = Math.Round(totalCost, 2, MidpointRounding.AwayFromZero),
                NewCashBalance = Math.Round(client.Balance, 2, MidpointRounding.AwayFromZero),
                Fees = fees,
                RealizedPnl = 0,
                Fills =
                [
                    new() { LotId = lot.Id, Quantity = quantity, Price = execPrice, Value = notional, FeePortion = fees, RealizedPnl = 0 }
                ]
            };

            clientRepository.Set(client);

            return new Result<OrderDetails> { Success = true, Message = "Executed", Data = details };
        }

        public Result<OrderDetails> PlaceSellOrder(string symbol, int quantity, double basePrice, BookingMethod method, Dictionary<string, int>? specificLots)
        {
            var client = clientRepository.Get();
            var appSettings = appSettingsRepository.Get();

            if (string.IsNullOrWhiteSpace(symbol))
                return new Result<OrderDetails> { Success = false, Message = "Symbol is required." };
            if (quantity <= 0)
                return new Result<OrderDetails> { Success = false, Message = "Quantity must be positive." };
            if (basePrice <= 0)
                return new Result<OrderDetails> { Success = false, Message = "Invalid base price." };

            if (!client.Positions.TryGetValue(symbol, out var shares) || shares < quantity)
                return new Result<OrderDetails> { Success = false, Message = "Insufficient shares to sell." };

            // Determine fills by booking method
            if (!client.LotsBySymbol.TryGetValue(symbol, out var lots) || lots.Count == 0)
                return new Result<OrderDetails> { Success = false, Message = "Client has no lots to sell." };

            List<(LotDto lot, int qty)> consumption;
            try
            {
                consumption = SelectLots(lots, method, specificLots, quantity);
            }
            catch (Exception ex)
            {
                return new Result<OrderDetails> { Success = false, Message = ex.Message };
            }

            var slippagePct = ComputeSlippagePct(appSettings, quantity);
            var execPrice = Math.Round(basePrice * (1.0 - slippagePct), 2, MidpointRounding.AwayFromZero);
            var fees = Math.Round(appSettings.FeePerTrade + appSettings.FeePerShare * quantity, 2, MidpointRounding.AwayFromZero);

            var fills = new List<FillDetails>();
            var proceeds = 0d;
            var realized = 0d;

            foreach (var (lot, qty) in consumption)
            {
                // compute proceeds per lot at the same execPrice for simplicity
                var value = execPrice * qty;
                proceeds += value;
                var pnl = (execPrice - lot.Price) * qty;
                realized += pnl;
                fills.Add(new FillDetails
                {
                    LotId = lot.Id,
                    Quantity = qty,
                    Price = execPrice,
                    Value = value,
                    FeePortion = Math.Round(fees * (qty / (double)quantity), 2, MidpointRounding.AwayFromZero),
                    RealizedPnl = pnl
                });

                lot.Remaining -= qty;
            }

            // Remove depleted lots
            client.LotsBySymbol[symbol] = lots.Where(l => l.Remaining > 0).ToList();

            client.Positions[symbol] = shares - quantity;

            double totalProceeds = Math.Round(proceeds - fees, 2, MidpointRounding.AwayFromZero);
            client.Balance += totalProceeds;

            var details = new OrderDetails
            {
                Symbol = symbol,
                Quantity = quantity,
                Side = "SELL",
                Method = method,
                BasePrice = basePrice,
                SlippagePerShare = Math.Round(execPrice - basePrice, 2, MidpointRounding.AwayFromZero),
                ExecutedPrice = execPrice,
                TotalCost = Math.Round(proceeds, 2, MidpointRounding.AwayFromZero),
                NewCashBalance = Math.Round(client.Balance, 2, MidpointRounding.AwayFromZero),
                Fees = fees,
                RealizedPnl = Math.Round(realized, 2, MidpointRounding.AwayFromZero),
                Fills = fills
            };

            clientRepository.Set(client);

            return new Result<OrderDetails> { Success = true, Message = "Executed", Data = details };
        }


        private static List<(LotDto lot, int qty)> SelectLots(List<LotDto> lots, BookingMethod method, Dictionary<string, int>? specificLots, int quantity)
        {
            var result = new List<(LotDto, int)>();

            int remaining = quantity;

            if (method == BookingMethod.Specific)
            {
                if (specificLots is null || specificLots.Count == 0)
                    throw new InvalidOperationException("Specific lot selection required.");

                foreach (var kvp in specificLots)
                {
                    var lot = lots.FirstOrDefault(l => l.Id == kvp.Key) ?? throw new InvalidOperationException("Selected lot not found.");

                    int qty = kvp.Value;
                    if (qty <= 0 || qty > lot.Remaining)
                        throw new InvalidOperationException("Invalid quantity for selected lot.");

                    result.Add((lot, qty));
                    remaining -= qty;
                }

                if (remaining != 0)
                    throw new InvalidOperationException("Selected quantities must equal order quantity.");

                return result;
            }

            var ordered = method == BookingMethod.FIFO
                ? lots.OrderBy(l => l.CreatedUtc)
                : lots.OrderByDescending(l => l.CreatedUtc);

            foreach (var lot in ordered)
            {
                if (remaining == 0)
                    break;

                if (lot.Remaining <= 0)
                    continue;

                int take = Math.Min(lot.Remaining, remaining);
                result.Add((lot, take));
                remaining -= take;
            }

            if (remaining != 0)
                throw new InvalidOperationException("Insufficient lot quantities.");

            return result;
        }

        private static double ComputeSlippagePct(AppSettings settings, int quantity)
        {
            // Simple model: base bps + tiny linear impact per share
            // bps -> percent; plus 0.001% per 100 shares
            var basePct = (settings.SlippageBps / 10000.0);
            var impactPct = (quantity / 100.0) * 0.00001; // 1e-5 per 100 shares
            return basePct + impactPct;
        }
    }
}
