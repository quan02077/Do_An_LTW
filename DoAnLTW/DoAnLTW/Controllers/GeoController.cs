using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using DoAnLTW.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace DoAnLTW.Controllers;

[ApiController]
[Route("api/geo")]
public class GeoController(
    IGeoProxyService geoProxy,
    IOptions<GeoProxyOptions> options) : ControllerBase
{
    /// <summary>Tra địa chỉ từ tọa độ (proxy Nominatim có lưu cache DB và giới hạn tốc độ).</summary>
    [HttpGet("reverse")]
    [Authorize]
    [EnableRateLimiting("geo-reverse")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Reverse([FromQuery] string? lat, [FromQuery] string? lon, CancellationToken ct)
    {
        if (!TryParseCoordinate(lat, out var latVal) || !TryParseCoordinate(lon, out var lonVal))
            return JsonStatus(StatusCodes.Status400BadRequest, new { error = "Tọa độ không hợp lệ." });

        var cfg = options.Value;
        if (latVal < cfg.MinLat || latVal > cfg.MaxLat || lonVal < cfg.MinLon || lonVal > cfg.MaxLon)
            return JsonStatus(StatusCodes.Status400BadRequest, new { error = "Tọa độ nằm ngoài phạm vi Việt Nam." });

        var result = await geoProxy.ReverseGeocodeAsync(latVal, lonVal, ct);
        if (result is null)
        {
            return JsonStatus(StatusCodes.Status503ServiceUnavailable,
                new { error = "Không tự lấy được địa chỉ lúc này. Bạn vẫn có thể nhập địa chỉ trực tiếp." });
        }

        Response.Headers["X-Cache"] = result.FromCache ? (result.IsStale ? "STALE" : "HIT") : "MISS";
        return JsonStatus(StatusCodes.Status200OK, new { display_name = result.DisplayName, cached = result.FromCache, stale = result.IsStale });
    }

    /// <summary>Lấy ô ảnh bản đồ OpenStreetMap theo tọa độ z/x/y (proxy tải theo nhu cầu có lưu cache DB).</summary>
    [HttpGet("tile/{z}/{x}/{y}.png")]
    [EnableRateLimiting("geo-tile")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status304NotModified)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Tile(string z, string x, string y, CancellationToken ct)
    {
        var cfg = options.Value;
        if (!int.TryParse(z, NumberStyles.None, CultureInfo.InvariantCulture, out var zInt)
            || !int.TryParse(x, NumberStyles.None, CultureInfo.InvariantCulture, out var xInt)
            || !int.TryParse(y, NumberStyles.None, CultureInfo.InvariantCulture, out var yInt))
        {
            return JsonStatus(StatusCodes.Status400BadRequest, new { error = "Tham số ô bản đồ không hợp lệ." });
        }

        if (zInt < cfg.MinZoom || zInt > cfg.MaxZoom)
            return JsonStatus(StatusCodes.Status400BadRequest, new { error = "Mức phóng đại bản đồ không hợp lệ." });

        var maxCoord = 1 << zInt;
        if (xInt < 0 || xInt >= maxCoord || yInt < 0 || yInt >= maxCoord)
            return JsonStatus(StatusCodes.Status400BadRequest, new { error = "Tọa độ ô bản đồ vượt giới hạn." });

        var item = await geoProxy.GetTileAsync(zInt, xInt, yInt, ct);
        if (item is null)
            return NoContent();

        var hash = Convert.ToHexString(SHA256.HashData(item.Data))[..16].ToLowerInvariant();
        var etag = $"\"osm-{zInt}-{xInt}-{yInt}-{hash}\"";

        Response.Headers.CacheControl = "public, max-age=86400";
        Response.Headers.ETag = etag;
        Response.Headers["X-Cache"] = item.FromCache ? (item.IsStale ? "STALE" : "HIT") : "MISS";

        if (Request.Headers.IfNoneMatch.Any(v => string.Equals(v, etag, StringComparison.Ordinal)))
            return StatusCode(StatusCodes.Status304NotModified);

        return File(item.Data, "image/png");
    }

    private static ContentResult JsonStatus(int statusCode, object payload) => new()
    {
        StatusCode = statusCode,
        ContentType = "application/json; charset=utf-8",
        Content = JsonSerializer.Serialize(payload)
    };

    private static bool TryParseCoordinate(string? raw, out double value)
    {
        value = 0;
        if (string.IsNullOrWhiteSpace(raw) || raw.Length > 24)
            return false;
        if (!string.Equals(raw, raw.Trim(), StringComparison.Ordinal))
            return false;
        if (!double.TryParse(raw, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out value))
            return false;
        return double.IsFinite(value);
    }
}
