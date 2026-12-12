using DoAnLTW.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace DoAnLTW.Services;

public record VietnamHoliday(DateOnly Date, string Name);

public interface IVietnamHolidayService
{
    Task<IReadOnlyList<VietnamHoliday>> GetAsync(int year, CancellationToken ct = default);
}

/// <summary>Đọc lịch ngày lễ Việt Nam từ bảng cache CSDL (có lớp IMemoryCache mỏng phía trên), không gọi mạng khi mở trang.</summary>
public class VietnamHolidayService(DbContext_TuiXach db, IMemoryCache cache, ILogger<VietnamHolidayService>? logger = null) : IVietnamHolidayService
{
    public const int MinYear = 2026;
    public const int MaxYear = 2030;

    internal static string CacheKey(int year) => $"vietnam-holidays-{year}";

    public async Task<IReadOnlyList<VietnamHoliday>> GetAsync(int year, CancellationToken ct = default)
    {
        // Chỉ hỗ trợ phạm vi năm 2026–2030 theo dữ liệu nguồn Tallyfy.
        if (year is < MinYear or > MaxYear) return [];

        var key = CacheKey(year);
        if (cache.TryGetValue(key, out IReadOnlyList<VietnamHoliday>? cached) && cached != null)
            return cached;

        IReadOnlyList<VietnamHoliday> holidays;
        var commercial = CommercialHolidays.ForYear(year);
        try
        {
            var stored = await db.NgayLes
            .AsNoTracking()
            .Where(x => x.Nam == year)
            .OrderBy(x => x.Ngay)
            .ThenBy(x => x.Ten)
            .Select(x => new VietnamHoliday(x.Ngay, x.Ten))
                .ToArrayAsync(ct);
            holidays = Merge(stored, commercial);
        }
        catch (Exception ex) when (ex is not OperationCanceledException && !ct.IsCancellationRequested)
        {
            // Bảng cache có thể chưa được tạo; ngày tính tại chỗ vẫn dùng được và truy vấn lại DB sau 30 giây.
            logger?.LogWarning(ex, "Không đọc được lịch ngày lễ năm {Year} từ CSDL, tạm dùng ngày lễ tính tại chỗ.", year);
            cache.Set(key, commercial, TimeSpan.FromSeconds(30));
            return commercial;
        }

        // Cache ngắn trong RAM để giảm truy vấn DB lặp lại; khi DB đang trống thì hết hạn sớm hơn để nhận dữ liệu mới đồng bộ.
        var ttl = holidays.Count > commercial.Count ? TimeSpan.FromMinutes(5) : TimeSpan.FromSeconds(30);
        cache.Set(key, holidays, ttl);
        return holidays;
    }

    private static IReadOnlyList<VietnamHoliday> Merge(IEnumerable<VietnamHoliday> stored,
        IReadOnlyList<VietnamHoliday> commercial)
    {
        var result = stored.ToList();
        var existing = result.Select(x => (x.Date, Key: BannerImageService.KeyFor(x.Name))).ToHashSet();
        foreach (var holiday in commercial)
            if (existing.Add((holiday.Date, BannerImageService.KeyFor(holiday.Name)))) result.Add(holiday);
        return result.OrderBy(x => x.Date).ThenBy(x => x.Name, StringComparer.Ordinal).ToArray();
    }
}
