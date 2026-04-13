namespace StockMarket.Types.Shared;

public sealed class ClientDto
{
    public string Id { get; set; } = string.Empty;
    public double Balance { get; set; }
    public Dictionary<string, int> Positions { get; set; } = [];
    public Dictionary<string, List<LotDto>> LotsBySymbol { get; set; } = new();
}
