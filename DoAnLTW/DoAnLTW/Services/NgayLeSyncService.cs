using System.Text.Json;
using DoAnLTW.Data;
using DoAnLTW.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace DoAnLTW.Services;

/// <summary>
/// Tác vụ nền đồng bộ lịch ngày lễ Việt Nam từ API Tallyfy xuống bảng NgayLeCache.
/// Chạy ngay khi ứng dụng khởi động và lặp lại mỗi ngày một lần cho năm hiện tại và năm kế tiếp.
/// </summary>
public sealed class NgayLeSyncService(
    IHttpClientFactory httpClientFactory,
    IServiceScopeFactory scopeFactory,
    IMemoryCache cache,
    TimeProvider timeProvider,
    ILogger<NgayLeSyncService> logger) : BackgroundService
{
    public const string HttpClientName = "TallyfyHolidays";
    public const string SourceName = "Tallyfy";

    private static readonly TimeSpan VietnamOffset = TimeSpan.FromHours(7);
    private static readonly TimeSpan SyncInterval = TimeSpan.FromDays(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Nhường luồng khởi động host trước khi gọi mạng đồng bộ lần đầu.
        await Task.Yield();
        await SyncCurrentAndNextYearAsync(stoppingToken);

        using var timer = new PeriodicTimer(SyncInterval);
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                await SyncCurrentAndNextYearAsync(stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Ứng dụng đang tắt, dừng tác vụ nền gọn gàng.
        }
    }

    /// <summary>Đồng bộ lịch ngày lễ cho năm hiện tại (theo giờ Việt Nam) và năm kế tiếp.</summary>
    public async Task SyncCurrentAndNextYearAsync(CancellationToken ct = default)
    {
        var currentYear = timeProvider.GetUtcNow().ToOffset(VietnamOffset).Year;
        await SyncYearAsync(currentYear, ct);
        await SyncYearAsync(currentYear + 1, ct);
    }

    /// <summary>
    /// Đồng bộ ngày lễ của một năm cụ thể xuống CSDL (upsert theo cặp Ngay + Ten).
    /// Khi năm ngoài 2026–2030, API lỗi hoặc trả rỗng thì bỏ qua an toàn và giữ nguyên dữ liệu cũ.
    /// </summary>
    public async Task<int> SyncYearAsync(int year, CancellationToken ct = default)
    {
        // Tallyfy hiện chỉ công bố dữ liệu 2026–2030; không gửi năm tùy ý ra ngoài.
        if (year is < VietnamHolidayService.MinYear or > VietnamHolidayService.MaxYear)
            return 0;

        try
        {
            var fetched = await FetchFromApiAsync(year, ct);
            if (fetched.Count == 0)
            {
                logger.LogWarning("API ngày lễ năm {Year} trả về rỗng; giữ nguyên dữ liệu cũ trong CSDL.", year);
                return 0;
            }

            var syncedCount = await UpsertAsync(year, fetched, ct);
            cache.Remove(VietnamHolidayService.CacheKey(year));
            return syncedCount;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Không đồng bộ được lịch ngày lễ Việt Nam năm {Year}; giữ nguyên dữ liệu cũ trong CSDL.", year);
            return 0;
        }
    }

    private async Task<List<VietnamHoliday>> FetchFromApiAsync(int year, CancellationToken ct)
    {
        var http = httpClientFactory.CreateClient(HttpClientName);
        using var response = await http.GetAsync($"national-holidays/api/VN/{year}.json", ct);
        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var json = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
        if (json.RootElement.GetProperty("year").GetInt32() != year)
            throw new JsonException("Năm trong phản hồi không khớp.");

        var result = new List<VietnamHoliday>();
        var seen = new HashSet<(DateOnly Date, string Name)>(HolidayKeyComparer.Instance);

        foreach (var item in json.RootElement.GetProperty("holidays").EnumerateArray())
        {
            if (!DateOnly.TryParseExact(item.GetProperty("date").GetString(), "yyyy-MM-dd", out var date) || date.Year != year)
                continue;

            var name = item.TryGetProperty("local_name", out var local) ? local.GetString() : null;
            if (string.IsNullOrWhiteSpace(name))
                name = item.TryGetProperty("name", out var fallback) ? fallback.GetString() : null;

            name = name?.Trim();
            if (string.IsNullOrWhiteSpace(name))
                continue;

            if (name.Length > NgayLe.MaxTen)
                name = name[..NgayLe.MaxTen];

            if (seen.Add((date, name)))
                result.Add(new VietnamHoliday(date, name));
        }

        return result;
    }

    private async Task<int> UpsertAsync(int year, IReadOnlyList<VietnamHoliday> holidays, CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DbContext_TuiXach>();

        var firstDay = new DateOnly(year, 1, 1);
        var lastDay = new DateOnly(year, 12, 31);
        var existing = await db.NgayLes
            .Where(x => x.Nam == year || (x.Ngay >= firstDay && x.Ngay <= lastDay))
            .ToListAsync(ct);

        var existingByKey = new Dictionary<(DateOnly Date, string Name), NgayLe>(
            existing.Count,
            HolidayKeyComparer.Instance);
        foreach (var row in existing)
        {
            existingByKey[(row.Ngay, row.Ten)] = row;
        }

        var nowUtc = timeProvider.GetUtcNow().UtcDateTime;
        foreach (var holiday in holidays)
        {
            if (existingByKey.TryGetValue((holiday.Date, holiday.Name), out var row))
            {
                row.Ten = holiday.Name;
                row.Nam = year;
                row.NguonDuLieu = SourceName;
                row.CapNhatLuc = nowUtc;
            }
            else
            {
                db.NgayLes.Add(new NgayLe
                {
                    Ngay = holiday.Date,
                    Ten = holiday.Name,
                    Nam = year,
                    NguonDuLieu = SourceName,
                    CapNhatLuc = nowUtc
                });
            }
        }

        await db.SaveChangesAsync(ct);
        return holidays.Count;
    }

    private sealed class HolidayKeyComparer : IEqualityComparer<(DateOnly Date, string Name)>
    {
        public static readonly HolidayKeyComparer Instance = new();

        public bool Equals((DateOnly Date, string Name) x, (DateOnly Date, string Name) y) =>
            x.Date == y.Date && string.Equals(x.Name, y.Name, StringComparison.OrdinalIgnoreCase);

        public int GetHashCode((DateOnly Date, string Name) obj) =>
            HashCode.Combine(obj.Date, StringComparer.OrdinalIgnoreCase.GetHashCode(obj.Name));
    }
}
