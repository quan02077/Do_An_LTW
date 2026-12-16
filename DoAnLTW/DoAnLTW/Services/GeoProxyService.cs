using System.Globalization;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace DoAnLTW.Services;

public sealed class GeoProxyOptions
{
    public const string SectionName = "GeoProxy";

    public string NominatimBaseUrl { get; set; } = "https://nominatim.openstreetmap.org/";
    public string OsmTileBaseUrl { get; set; } = "https://tile.openstreetmap.org/";
    public string UserAgent { get; set; } = "BaSauBags/1.0 (+https://basaubags.local)";

    public TimeSpan NominatimTtl { get; set; } = TimeSpan.FromDays(30);
    public TimeSpan OsmTileTtl { get; set; } = TimeSpan.FromDays(14);
    public TimeSpan NominatimMinInterval { get; set; } = TimeSpan.FromMilliseconds(1100);

    public int MinZoom { get; set; } = 5;
    public int MaxZoom { get; set; } = 18;
    public double MinLat { get; set; } = 8.0;
    public double MaxLat { get; set; } = 23.5;
    public double MinLon { get; set; } = 102.0;
    public double MaxLon { get; set; } = 110.0;
    public int CoordRoundingDecimals { get; set; } = 4;
    public int MaxTileBytes { get; set; } = 512 * 1024;
    public int ReversePerUserPerMinute { get; set; } = 20;
    public int TilePerUserPerMinute { get; set; } = 120;
}

public sealed class NominatimRateGate(TimeProvider timeProvider, IOptions<GeoProxyOptions> options)
{
    private readonly SemaphoreSlim _semaphore = new(1, 1);
    private DateTimeOffset _lastUpstreamCallUtc = DateTimeOffset.MinValue;

    public async Task WaitTurnAsync(CancellationToken ct)
    {
        await _semaphore.WaitAsync(ct);
        try
        {
            var minInterval = options.Value.NominatimMinInterval;
            if (minInterval > TimeSpan.Zero && _lastUpstreamCallUtc != DateTimeOffset.MinValue)
            {
                var elapsed = timeProvider.GetUtcNow() - _lastUpstreamCallUtc;
                var remaining = minInterval - elapsed;
                if (remaining > TimeSpan.Zero)
                    await Task.Delay(remaining, timeProvider, ct);
            }

            _lastUpstreamCallUtc = timeProvider.GetUtcNow();
        }
        finally
        {
            _semaphore.Release();
        }
    }
}

public record GeoReverseResult(string DisplayName, bool FromCache, bool IsStale);

public interface IGeoProxyService
{
    Task<GeoReverseResult?> ReverseGeocodeAsync(double lat, double lon, CancellationToken ct = default);
    Task<ApiCacheItem?> GetTileAsync(int z, int x, int y, CancellationToken ct = default);
}

public sealed class GeoProxyService(
    IHttpClientFactory httpClientFactory,
    IApiCacheService apiCache,
    NominatimRateGate nominatimRateGate,
    IOptions<GeoProxyOptions> options,
    ILogger<GeoProxyService> logger,
    IOptions<ExternalApiOptions>? externalOptions = null) : IGeoProxyService
{
    public const string NominatimClientName = "NominatimProxy";
    public const string OsmTileClientName = "OsmTileProxy";

    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    public async Task<GeoReverseResult?> ReverseGeocodeAsync(double lat, double lon, CancellationToken ct = default)
    {
        var cfg = options.Value;
        var decimals = Math.Clamp(cfg.CoordRoundingDecimals, 3, 6);
        var latR = Math.Round(lat, decimals, MidpointRounding.AwayFromZero);
        var lonR = Math.Round(lon, decimals, MidpointRounding.AwayFromZero);

        var latStr = latR.ToString($"F{decimals}", CultureInfo.InvariantCulture);
        var lonStr = lonR.ToString($"F{decimals}", CultureInfo.InvariantCulture);
        var cacheKey = $"nominatim:rev:{latStr}:{lonStr}";

        var item = await apiCache.GetOrFetchAsync(
            cacheKey,
            ApiCacheSources.Nominatim,
            cfg.NominatimTtl,
            async token =>
            {
                if (externalOptions?.Value.OfflineMode == true) return null;
                await nominatimRateGate.WaitTurnAsync(token);

                var client = httpClientFactory.CreateClient(NominatimClientName);
                var relative = $"reverse?lat={latStr}&lon={lonStr}&format=json&accept-language=vi";
                using var response = await client.GetAsync(relative, token);
                response.EnsureSuccessStatusCode();

                await using var stream = await response.Content.ReadAsStreamAsync(token);
                using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: token);

                if (doc.RootElement.ValueKind != JsonValueKind.Object
                    || !doc.RootElement.TryGetProperty("display_name", out var displayProp)
                    || displayProp.ValueKind != JsonValueKind.String)
                {
                    return null;
                }

                var displayName = displayProp.GetString()?.Trim();
                if (string.IsNullOrWhiteSpace(displayName))
                    return null;

                var payload = JsonSerializer.SerializeToUtf8Bytes(new { display_name = displayName });
                return new ApiCacheFetchResult(payload, "application/json; charset=utf-8");
            },
            ct);

        if (item is null) return null;

        try
        {
            using var doc = JsonDocument.Parse(item.Data);
            if (doc.RootElement.TryGetProperty("display_name", out var prop) && prop.ValueKind == JsonValueKind.String)
            {
                var name = prop.GetString()?.Trim();
                if (!string.IsNullOrWhiteSpace(name))
                    return new GeoReverseResult(name, item.FromCache, item.IsStale);
            }
        }
        catch (JsonException ex)
        {
            logger.LogWarning(ex, "Dữ liệu Nominatim cache bị hỏng cho khóa {Khoa}.", cacheKey);
        }

        return null;
    }

    public async Task<ApiCacheItem?> GetTileAsync(int z, int x, int y, CancellationToken ct = default)
    {
        var cfg = options.Value;
        var cacheKey = $"osm:tile:{z}/{x}/{y}";

        return await apiCache.GetOrFetchAsync(
            cacheKey,
            ApiCacheSources.OsmTile,
            cfg.OsmTileTtl,
            async token =>
            {
                if (externalOptions?.Value.OfflineMode == true) return null;
                var client = httpClientFactory.CreateClient(OsmTileClientName);
                var relative = $"{z}/{x}/{y}.png";
                using var response = await client.GetAsync(relative, HttpCompletionOption.ResponseHeadersRead, token);
                if (!response.IsSuccessStatusCode)
                    return null;

                if (response.Content.Headers.ContentLength > cfg.MaxTileBytes)
                    return null;

                var bytes = await ReadBoundedAsync(response.Content, cfg.MaxTileBytes, token);
                if (bytes is null || !IsValidPng(bytes))
                    return null;

                return new ApiCacheFetchResult(bytes, "image/png");
            },
            ct);
    }

    private static async Task<byte[]?> ReadBoundedAsync(HttpContent content, int maxBytes, CancellationToken ct)
    {
        await using var stream = await content.ReadAsStreamAsync(ct);
        using var ms = new MemoryStream();
        var buffer = new byte[8192];
        int read;
        while ((read = await stream.ReadAsync(buffer, ct)) > 0)
        {
            if (ms.Length + read > maxBytes)
                return null;
            ms.Write(buffer, 0, read);
        }
        return ms.Length > 0 ? ms.ToArray() : null;
    }

    internal static bool IsValidPng(byte[] bytes)
    {
        if (bytes.Length < PngSignature.Length) return false;
        for (var i = 0; i < PngSignature.Length; i++)
        {
            if (bytes[i] != PngSignature[i]) return false;
        }
        return true;
    }
}
