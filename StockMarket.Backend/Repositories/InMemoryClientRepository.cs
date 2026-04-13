using StockMarket.Backend.Entities;

namespace StockMarket.Backend.Repositories
{
    public sealed class InMemoryClientRepository : IClientRepository
    {
        private Client client = Client.NewDefault();

        public Client Get()
            => new()
            {
                Id = client.Id,
                Balance = client.Balance,
                Positions = client.Positions.ToDictionary(),
                LotsBySymbol = client.LotsBySymbol.ToDictionary(),
            };

        public void Set(Client client)
        {
            this.client = client;
        }
    }
}
