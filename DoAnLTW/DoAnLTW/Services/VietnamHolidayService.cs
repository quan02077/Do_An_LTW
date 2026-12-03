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
        try
        {
            holidays = await db.NgayLes
            .AsNoTracking()
            .Where(x => x.Nam == year)
            .OrderBy(x => x.Ngay)
            .ThenBy(x => x.Ten)
            .Select(x => new VietnamHoliday(x.Ngay, x.Ten))
                .ToArrayAsync(ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException && !ct.IsCancellationRequested)
        {
            // Bảng cache có thể chưa được tạo khi ứng dụng vừa triển khai; ghi log và nhớ kết quả rỗng ngắn để không truy vấn lỗi ở mỗi request.
            logger?.LogWarning(ex, "Không đọc được lịch ngày lễ năm {Year} từ CSDL, tạm dùng danh sách rỗng.", year);
            IReadOnlyList<VietnamHoliday> empty = [];
            cache.Set(key, empty, TimeSpan.FromSeconds(30));
            return empty;
        }

        // Cache ngắn trong RAM để giảm truy vấn DB lặp lại; khi DB đang trống thì hết hạn sớm hơn để nhận dữ liệu mới đồng bộ.
        var ttl = holidays.Count > 0 ? TimeSpan.FromMinutes(5) : TimeSpan.FromSeconds(30);
        cache.Set(key, holidays, ttl);
        return holidays;
    }
}
