using StockMarket.Types.Shared;

namespace StockMarket.Backend.Entities;

public class Client
{
    public static Client NewDefault()
        => new()
        {
            Id = "Client-001",
            Balance = AppSettings.Default.StartBalance,
            Positions = new() { { Company.Apple, 0 } },
            LotsBySymbol = new() { { Company.Apple, new List<LotDto>() } }
        };

    public required string Id { get; set; }
    public required double Balance { get; set; }
    public required Dictionary<string, int> Positions { get; set; }
    public required Dictionary<string, List<LotDto>> LotsBySymbol { get; set; } //so much for separation of concerns :)
}
