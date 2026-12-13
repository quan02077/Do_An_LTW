using DoAnLTW.Services;
using Microsoft.AspNetCore.Mvc;

namespace DoAnLTW.Controllers;

[ApiController]
[Route("api/shipping")]
public class ShippingApiController(IShippingFeeService shippingFees) : ControllerBase
{
    [HttpGet("zones")]
    public async Task<IActionResult> Zones(CancellationToken ct) =>
        Ok(await shippingFees.GetActiveZonesAsync(ct));

    [HttpGet("quote")]
    public async Task<IActionResult> Quote([FromQuery] int? zoneId, [FromQuery] string? province, [FromQuery] string? district, [FromQuery] decimal subTotal = 0m, CancellationToken ct = default)
    {
        if (subTotal < 0 || subTotal > 1_000_000_000m)
            return BadRequest(new { error = "Tổng tiền tạm tính không hợp lệ." });
        if (zoneId is <= 0 || province is { Length: > 100 } || district is { Length: > 100 })
            return BadRequest(new { error = "Khu vực vận chuyển không hợp lệ." });

        var quote = await shippingFees.CalculateAsync(zoneId, province, district, subTotal, ct);
        if (quote is null)
            return NotFound(new { error = "Không tìm thấy khu vực vận chuyển phù hợp." });

        return Ok(quote);
    }
}
