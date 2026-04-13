using StockMarket.Backend.Entities;

namespace StockMarket.Backend.Repositories
{
    public interface IClientRepository
    {
        Client Get();

        void Set(Client client);
    }
}
