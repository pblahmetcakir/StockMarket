using Microsoft.AspNetCore.Mvc;
using StockMarket.Backend.Services;
using StockMarket.Web.Requests;
using StockMarket.Web.Ticker;

namespace StockMarket.Web.Controllers;

[ApiController]
[Route("api/admin")]
public sealed class AdminController : BaseController
{
    private readonly IAppService appService;
    private readonly IPriceTicker priceTicker;

    public AdminController(
        IAppService appService,
        IPriceTicker priceTicker)
    {
        this.appService = appService;
        this.priceTicker = priceTicker;
    }

    [HttpPost("reset")]
    public IActionResult Reset([FromBody] AdminResetRequest req)
    {
        if (req is null)
            return BadRequest(new { message = "Invalid request." });

        var result = appService.Reset(
            req.IntervalMs,
            req.GeneratorType,
            req.StartBalance,
            req.StartPrice,
            req.FeePerTrade,
            req.FeePerShare,
            req.SlippageBps);

        if (result.Success)
        {
            priceTicker.Reset(result.Data!);
        }

        return FromResult(result);
    }
}

