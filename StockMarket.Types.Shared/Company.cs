namespace StockMarket.Types.Shared
{
    public record Company(string Name, string Symbol)
    {
        public static Company Apple = new("Apple", "AAPL");

        public override string ToString()
            => Symbol;

        public static implicit operator string(Company company)
            => company.ToString();
    }
}
