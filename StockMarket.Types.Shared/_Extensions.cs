namespace StockMarket.Types.Shared
{
    public static class _Extensions
    {
        public static string ToPriceStr(this double price)
            => price.ToString("$#,0.00;-$#,0.00");

        public static string ToLocalStr(this DateTime dateTime)
            => dateTime.ToLocalTime().ToString("HH:mm:ss");

        public static int GetShares(this ClientDto? clientDto, string symbol)
            => clientDto?.Positions.TryGetValue(symbol, out var shares) == true ? shares : 0;
        public static List<LotDto> GetLots(this ClientDto? clientDto, string symbol)
            => clientDto?.LotsBySymbol.TryGetValue(symbol, out var lotDtos) == true ? lotDtos : [];
    }
}
