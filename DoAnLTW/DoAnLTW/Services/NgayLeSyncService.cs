using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace DoAnLTW.Services;

/// <summary>Đồng bộ năm hiện tại và năm kế tiếp từ Tallyfy vào bộ nhớ; snapshot luôn dùng được khi mạng lỗi.</summary>
public sealed class NgayLeSyncService(
    IHttpClientFactory httpClientFactory,
    IMemoryCache cache,
    TimeProvider timeProvider,
    IOptions<ExternalApiOptions> externalOptions,
    ILogger<NgayLeSyncService> logger) : BackgroundService
{
    public const string HttpClientName = "TallyfyHolidays";
    public const string SourceName = "Tallyfy";
    private static readonly TimeSpan VietnamOffset = TimeSpan.FromHours(7);
    private static readonly TimeSpan[] Backoffs =
        [TimeSpan.FromMinutes(5), TimeSpan.FromMinutes(10), TimeSpan.FromMinutes(20), TimeSpan.FromHours(1)];
    internal static TimeSpan RetryDelay(int consecutiveFailures) =>
        Backoffs[Math.Clamp(consecutiveFailures - 1, 0, Backoffs.Length - 1)];

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Yield();
        var retry = 0;
        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                var count = await SyncCurrentAndNextYearCoreAsync(stoppingToken);
                retry = count > 0 ? 0 : Math.Min(retry + 1, Backoffs.Length - 1);
                var delay = count > 0 ? TimeSpan.FromDays(1) : RetryDelay(retry);
                await Task.Delay(delay, timeProvider, stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
    }

    public async Task<int> SyncMissingYearsAsync(CancellationToken ct = default)
    {
        var count = 0;
        for (var year = VietnamHolidayService.MinYear; year <= VietnamHolidayService.MaxYear; year++)
            if (!cache.TryGetValue(VietnamHolidayService.ApiKey(year), out _))
                count += await SyncYearAsync(year, ct);
        return count;
    }

    public Task SyncCurrentAndNextYearAsync(CancellationToken ct = default) =>
        SyncCurrentAndNextYearCoreAsync(ct);

    private async Task<int> SyncCurrentAndNextYearCoreAsync(CancellationToken ct)
    {
        var year = timeProvider.GetUtcNow().ToOffset(VietnamOffset).Year;
        return await SyncYearAsync(year, ct) + await SyncYearAsync(year + 1, ct);
    }

    public async Task<int> SyncYearAsync(int year, CancellationToken ct = default)
    {
        if (year is < VietnamHolidayService.MinYear or > VietnamHolidayService.MaxYear
            || externalOptions.Value.OfflineMode) return 0;
        try
        {
            var http = httpClientFactory.CreateClient(HttpClientName);
            using var response = await http.GetAsync($"national-holidays/api/VN/{year}.json", ct);
            response.EnsureSuccessStatusCode();
            await using var stream = await response.Content.ReadAsStreamAsync(ct);
            using var json = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
            var holidays = Parse(json.RootElement, year);
            if (holidays.Count == 0) return 0;
            cache.Set(VietnamHolidayService.ApiKey(year), holidays);
            cache.Remove(VietnamHolidayService.CacheKey(year));
            return holidays.Count;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Không đồng bộ được ngày lễ năm {Year}; giữ dữ liệu cũ hoặc snapshot.", year);
            return 0;
        }
    }

    internal static IReadOnlyList<VietnamHoliday> Parse(JsonElement root, int year)
    {
        if (root.ValueKind != JsonValueKind.Object
            || !root.TryGetProperty("year", out var responseYear)
            || !responseYear.TryGetInt32(out var parsedYear) || parsedYear != year
            || !root.TryGetProperty("holidays", out var items) || items.ValueKind != JsonValueKind.Array)
            throw new JsonException("Phản hồi Tallyfy không hợp lệ.");
        var result = new List<VietnamHoliday>();
        var seen = new HashSet<(DateOnly, string)>();
        foreach (var item in items.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object
                || !item.TryGetProperty("date", out var date) || date.ValueKind != JsonValueKind.String
                || !DateOnly.TryParseExact(date.GetString(), "yyyy-MM-dd", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var parsed) || parsed.Year != year) continue;
            string? name = null;
            if (item.TryGetProperty("local_name", out var local) && local.ValueKind == JsonValueKind.String)
                name = local.GetString();
            if (string.IsNullOrWhiteSpace(name)
                && item.TryGetProperty("name", out var fallback) && fallback.ValueKind == JsonValueKind.String)
                name = fallback.GetString();
            name = name?.Trim();
            if (string.IsNullOrWhiteSpace(name)) continue;
            if (name.Length > 200) name = name[..200];
            if (seen.Add((parsed, name.ToUpperInvariant()))) result.Add(new VietnamHoliday(parsed, name));
        }
        return result;
    }
}
