using DoAnLTW.Services;
using Microsoft.AspNetCore.Mvc;

namespace DoAnLTW.Controllers;

[ApiController]
[Route("api/promotions/sale-cards")]
public class SaleCalendarApiController(ISaleCalendarService service) : ControllerBase
{
    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<ActionResult<IReadOnlyList<SaleCalendarCard>>> Get(CancellationToken ct) =>
        Ok(await service.GetAsync(ct));
}
