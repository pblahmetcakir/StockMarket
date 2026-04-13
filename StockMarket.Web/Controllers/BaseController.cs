using Microsoft.AspNetCore.Mvc;
using StockMarket.Types.Shared;

namespace StockMarket.Web.Controllers
{
    public abstract class BaseController : ControllerBase
    {
        protected IActionResult FromResult(Result result)
            => result.Success ? Ok(result) : BadRequest(result);

        protected IActionResult FromResult<TData>(Result<TData> result)
            => result.Success ? Ok(result) : BadRequest(result);
    }
}
