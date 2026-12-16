using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;

namespace DoAnLTW.Services;

public record VietnamHoliday(DateOnly Date, string Name);

public interface IVietnamHolidayService
{
    Task<IReadOnlyList<VietnamHoliday>> GetAsync(int year, CancellationToken ct = default);
}

/// <summary>Đọc dữ liệu mới đồng bộ trong bộ nhớ, rồi snapshot Tallyfy đi kèm ứng dụng.</summary>
public class VietnamHolidayService(IMemoryCache cache, ILogger<VietnamHolidayService>? logger = null) : IVietnamHolidayService
{
    public const int MinYear = 2026;
    public const int MaxYear = 2030;
    private const string SnapshotFile = "Data/Fallback/ngay-le-2026-2030.json";
    internal static string CacheKey(int year) => $"vietnam-holidays-{year}";
    internal static string ApiKey(int year) => $"vietnam-holidays-api-{year}";

    public Task<IReadOnlyList<VietnamHoliday>> GetAsync(int year, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        if (year is < MinYear or > MaxYear)
            return Task.FromResult<IReadOnlyList<VietnamHoliday>>([]);
        var key = CacheKey(year);
        if (cache.TryGetValue(key, out IReadOnlyList<VietnamHoliday>? cached) && cached is not null)
            return Task.FromResult(cached);

        var source = cache.TryGetValue(ApiKey(year), out IReadOnlyList<VietnamHoliday>? live) && live is not null
            ? live : ReadSnapshot(year);
        var merged = Merge(source, CommercialHolidays.ForYear(year));
        cache.Set(key, merged, TimeSpan.FromMinutes(5));
        return Task.FromResult(merged);
    }

    private IReadOnlyList<VietnamHoliday> ReadSnapshot(int year)
    {
        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, SnapshotFile)));
            if (!doc.RootElement.TryGetProperty(year.ToString(CultureInfo.InvariantCulture), out var holidays)
                || holidays.ValueKind != JsonValueKind.Array) return [];
            var result = new List<VietnamHoliday>();
            foreach (var item in holidays.EnumerateArray())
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
                if (!string.IsNullOrWhiteSpace(name)) result.Add(new VietnamHoliday(parsed, name.Trim()));
            }
            return result;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            logger?.LogWarning(ex, "Không đọc được snapshot ngày lễ năm {Year}.", year);
            return [];
        }
    }

    private static IReadOnlyList<VietnamHoliday> Merge(IEnumerable<VietnamHoliday> source,
        IReadOnlyList<VietnamHoliday> commercial)
    {
        var result = new List<VietnamHoliday>();
        var seen = new HashSet<(DateOnly Date, string? Name)>();
        foreach (var holiday in source.Concat(commercial))
            if (seen.Add((holiday.Date, BannerImageService.KeyFor(holiday.Name)))) result.Add(holiday);
        return result.OrderBy(x => x.Date).ThenBy(x => x.Name, StringComparer.Ordinal).ToArray();
    }
}
