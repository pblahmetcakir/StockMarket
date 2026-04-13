using StockMarket.Types.Shared;

namespace StockMarket.Web.Requests;

public sealed class AdminResetRequest
{
    public int IntervalMs { get; set; }
    public GeneratorType GeneratorType { get; set; }
    public double StartPrice { get; set; }
    public double StartBalance { get; set; }
    public double FeePerTrade { get; set; }
    public double FeePerShare { get; set; }
    public double SlippageBps { get; set; }
}
