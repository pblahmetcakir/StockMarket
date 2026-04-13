namespace StockMarket.Backend.PriceGenerators
{
    public interface IPriceGenerator
    {
        double GeneratePrice(int index);
    }
}
