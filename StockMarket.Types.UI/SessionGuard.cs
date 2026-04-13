namespace StockMarket.Types.UI;

// Simple in-memory guard to control navigation between Admin and Trade
public sealed class SessionGuard
{
    // True while the user is in the Trade experience
    public bool InTradeSession { get; set; } = false;

    // One-shot gate to allow entering Trade directly after pressing the Admin button
    public bool GateCanEnterTrade { get; set; } = false;
}

