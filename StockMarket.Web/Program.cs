using StockMarket.Backend.Repositories;
using StockMarket.Backend.Services;
using StockMarket.Types.UI;
using StockMarket.Web.SignalR;
using StockMarket.Web.Ticker;

internal class Program
{
    private static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        // Services
        builder.Services.AddRazorPages();
        builder.Services.AddServerSideBlazor();
        builder.Services.AddSignalR();
        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddSwaggerGen();
        builder.Services.AddControllers();

        // Single-user demo state

        builder.Services.AddSingleton<IClientRepository, InMemoryClientRepository>();
        builder.Services.AddSingleton<IAppSettingsRepository, InMemoryAppSettingsRepository>();
        builder.Services.AddScoped<IAppService, AppService>();

        // Default generator and ticker
        builder.Services.AddSingleton<PriceState>();
        builder.Services.AddSingleton<IPriceTicker, PriceTicker>();

        // UI
        builder.Services.AddSingleton<ToastService>();
        builder.Services.AddSingleton<SessionGuard>();

        // HttpClient for Blazor (server-side; used to call Minimal APIs from components)
        // HttpClient for Blazor Server components with app BaseAddress
        builder.Services.AddScoped(sp => new HttpClient
        {
            BaseAddress = new Uri(sp.GetRequiredService<Microsoft.AspNetCore.Components.NavigationManager>().BaseUri)
        });

        var app = builder.Build();

        if (app.Environment.IsDevelopment())
        {
            app.UseDeveloperExceptionPage();
            app.UseSwagger();
            app.UseSwaggerUI();
        }

        app.UseStaticFiles();
        app.UseRouting();

        // SignalR hub
        app.MapHub<TickerHub>("/hubs/ticker");

        // MVC Controllers
        app.MapControllers();

        // Blazor
        app.MapBlazorHub();
        app.MapFallbackToPage("/_Host");

        // Do not auto-start ticker; control via Admin

        app.Run();
    }
}
