using System.Globalization;
using System.Text.Json;
using DoAnLTW.Data;
using DoAnLTW.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace DoAnLTW.Services;

/// <summary>
/// Tác vụ nền đồng bộ lịch ngày lễ Việt Nam từ API Tallyfy xuống bảng NgayLeCache.
/// Khi khởi động sẽ nạp đủ các năm 2026–2030 chưa có trong CSDL, sau đó lặp lại mỗi ngày một lần cho năm hiện tại và năm kế tiếp.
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
    private static readonly TimeSpan EmptyCacheRetryInterval = TimeSpan.FromMinutes(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            // Nhường luồng khởi động host trước khi gọi mạng đồng bộ lần đầu.
            await Task.Yield();

            // Khi khởi động: nạp đủ các năm 2026–2030 chưa có trong DB; nếu còn năm thiếu thì thử lại sau 5 phút.
            while (!stoppingToken.IsCancellationRequested)
            {
                await SyncMissingYearsAsync(stoppingToken);
                if (!await HasMissingYearAsync(stoppingToken))
                    break;

                await Task.Delay(EmptyCacheRetryInterval, timeProvider, stoppingToken);
            }

            // Các lần đồng bộ hằng ngày chỉ cập nhật năm hiện tại và năm kế tiếp.
            while (!stoppingToken.IsCancellationRequested)
            {
                await Task.Delay(SyncInterval, timeProvider, stoppingToken);
                await SyncCurrentAndNextYearCoreAsync(stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Ứng dụng đang tắt, dừng tác vụ nền gọn gàng.
        }
    }

    /// <summary>Đồng bộ tất cả năm 2026–2030 chưa có dữ liệu trong DB; bỏ qua năm đã có.</summary>
    public async Task<int> SyncMissingYearsAsync(CancellationToken ct = default)
    {
        var cachedYears = await TryGetCachedYearsAsync(ct);
        if (cachedYears is null)
            return 0;

        var totalSynced = 0;
        for (var year = VietnamHolidayService.MinYear; year <= VietnamHolidayService.MaxYear; year++)
        {
            if (cachedYears.Contains(year))
                continue;

            totalSynced += await SyncYearAsync(year, ct);
        }

        return totalSynced;
    }

    /// <summary>Đồng bộ lịch ngày lễ cho năm hiện tại (theo giờ Việt Nam) và năm kế tiếp.</summary>
    public async Task SyncCurrentAndNextYearAsync(CancellationToken ct = default)
    {
        await SyncCurrentAndNextYearCoreAsync(ct);
    }

    private async Task<int> SyncCurrentAndNextYearCoreAsync(CancellationToken ct)
    {
        var currentYear = timeProvider.GetUtcNow().ToOffset(VietnamOffset).Year;
        var currentCount = await SyncYearAsync(currentYear, ct);
        var nextCount = await SyncYearAsync(currentYear + 1, ct);
        return currentCount + nextCount;
    }

    private async Task<bool> HasMissingYearAsync(CancellationToken ct)
    {
        var cachedYears = await TryGetCachedYearsAsync(ct);
        if (cachedYears is null)
            return true;

        for (var year = VietnamHolidayService.MinYear; year <= VietnamHolidayService.MaxYear; year++)
        {
            if (!cachedYears.Contains(year))
                return true;
        }

        return false;
    }

    private async Task<HashSet<int>?> TryGetCachedYearsAsync(CancellationToken ct)
    {
        try
        {
            using var scope = scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<DbContext_TuiXach>();
            var years = await db.NgayLes
                .AsNoTracking()
                .Where(x => x.Nam >= VietnamHolidayService.MinYear && x.Nam <= VietnamHolidayService.MaxYear)
                .Select(x => x.Nam)
                .Distinct()
                .ToListAsync(ct);
            return years.ToHashSet();
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Không kiểm tra được bảng cache ngày lễ; sẽ thử đồng bộ lại sớm.");
            return null;
        }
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
        if (json.RootElement.ValueKind != JsonValueKind.Object
            || !json.RootElement.TryGetProperty("year", out var yearProp)
            || yearProp.ValueKind != JsonValueKind.Number
            || !yearProp.TryGetInt32(out var responseYear)
            || responseYear != year)
            throw new JsonException("Năm trong phản hồi không khớp.");

        if (!json.RootElement.TryGetProperty("holidays", out var holidaysProp)
            || holidaysProp.ValueKind != JsonValueKind.Array)
            throw new JsonException("Thiếu danh sách ngày lễ trong phản hồi.");

        var result = new List<VietnamHoliday>();
        var seen = new HashSet<(DateOnly Date, string Name)>(HolidayKeyComparer.Instance);

        foreach (var item in holidaysProp.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object)
                continue;

            if (!item.TryGetProperty("date", out var dateProp) || dateProp.ValueKind != JsonValueKind.String)
                continue;

            if (!DateOnly.TryParseExact(dateProp.GetString(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
                || date.Year != year)
                continue;

            string? name = null;
            if (item.TryGetProperty("local_name", out var local) && local.ValueKind == JsonValueKind.String)
                name = local.GetString();
            if (string.IsNullOrWhiteSpace(name)
                && item.TryGetProperty("name", out var fallback) && fallback.ValueKind == JsonValueKind.String)
                name = fallback.GetString();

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
        if (holidays.Count == 0)
            return 0;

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
        var kept = new HashSet<NgayLe>();
        foreach (var row in existing)
        {
            existingByKey.TryAdd((row.Ngay, row.Ten), row);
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
                kept.Add(row);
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

        var obsolete = existing.Where(row => !kept.Contains(row)).ToList();
        if (obsolete.Count > 0)
            db.NgayLes.RemoveRange(obsolete);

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
