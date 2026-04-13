using Microsoft.AspNetCore.Mvc;
using StockMarket.Web.Ticker;
using StockMarket.Web.Requests;
using StockMarket.Backend.Services;
using StockMarket.Types.Shared;

namespace StockMarket.Web.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class OrdersController : BaseController
{
    private readonly IAppService appService;
    private readonly PriceState priceState;

    public OrdersController(
        IAppService appService,
        PriceState priceState)
    {
        this.appService = appService;
        this.priceState = priceState;
    }

    [HttpPost("buy")]
    public IActionResult Buy([FromBody] OrderRequest req)
    {
        if (req is null || string.IsNullOrWhiteSpace(req.Symbol) || req.Quantity <= 0)
            return BadRequest(new { message = "Invalid request." });

        var result = appService.PlaceBuyOrder(req.Symbol, req.Quantity, priceState.CurrentPrice);

        return FromResult(result);
    }

    [HttpPost("sell")]
    public IActionResult Sell([FromBody] OrderRequest req)
    {
        if (req is null || string.IsNullOrWhiteSpace(req.Symbol) || req.Quantity <= 0)
            return BadRequest(new { message = "Invalid request." });

        var method = req.BookingMethod ?? BookingMethod.FIFO;
        var result = appService.PlaceSellOrder(req.Symbol, req.Quantity, priceState.CurrentPrice, method, req.SpecificLots);

        return FromResult(result);
    }
}

