using DoAnLTW.Services;
using Microsoft.AspNetCore.Mvc;

namespace DoAnLTW.Controllers;

[ApiController]
[Route("api/promotions/banner")]
public class PromotionBannerApiController(IPromotionBannerService service) : ControllerBase
{
    /// <summary>Lấy banner khuyến mãi hiện tại.</summary>
    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<PromotionBanner>> Get(CancellationToken ct) => await service.GetAsync(ct);
}
