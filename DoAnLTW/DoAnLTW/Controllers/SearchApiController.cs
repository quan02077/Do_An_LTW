using DoAnLTW.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace DoAnLTW.Controllers;

[ApiController]
[Route("api/search")]
public class SearchApiController(IBagFinderService finder) : ControllerBase
{
    /// <summary>Gợi ý tên túi khi gõ tìm kiếm (≥2 ký tự, tối đa 8 kết quả, có rate limit và cache 30 giây).</summary>
    [HttpGet("suggest")]
    [EnableRateLimiting("search-suggest")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Suggest([FromQuery] string? q, CancellationToken ct)
    {
        Response.Headers.CacheControl = "private, max-age=15";
        return Ok(await finder.SuggestAsync(q, ct));
    }
}
