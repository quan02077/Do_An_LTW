using DoAnLTW.Services;
using Microsoft.AspNetCore.Mvc;

namespace DoAnLTW.Controllers;

[ApiController]
[Route("api/promotions/sale-cards")]
public class SaleCalendarApiController(ISaleCalendarService service) : ControllerBase
{
    /// <summary>Lấy các thẻ sự kiện giảm giá.</summary>
    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<SaleCalendarCard>>> Get(CancellationToken ct) =>
        Ok(await service.GetAsync(ct));
}
