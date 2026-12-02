using DoAnLTW.Services;
using Microsoft.AspNetCore.Mvc;

namespace DoAnLTW.Controllers;

[ApiController]
[Route("api/promotions/banner")]
public class PromotionBannerApiController(IPromotionBannerService service) : ControllerBase
{
    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<ActionResult<PromotionBanner>> Get(CancellationToken ct) => await service.GetAsync(ct);
}
