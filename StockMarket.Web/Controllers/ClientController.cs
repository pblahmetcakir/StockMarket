using Microsoft.AspNetCore.Mvc;
using StockMarket.Backend.Services;

namespace StockMarket.Web.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class ClientController : BaseController
{
    private readonly IAppService appService;

    public ClientController(IAppService appService)
    {
        this.appService = appService;
    }

    [HttpGet]
    public IActionResult Get()
    {
        var result = appService.GetClient();
        return FromResult(result);
    }
}

