using StockMarket.Types.Shared;

namespace StockMarket.Backend.Repositories;

public interface IAppSettingsRepository
{
    AppSettings Get();
    void Set(AppSettings settings);
}

