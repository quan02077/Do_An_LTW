using DoAnLTW.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace DoAnLTW.Services;

public interface IProductBadgeService
{
    Task<IReadOnlySet<int>> GetBestSellerIdsAsync(CancellationToken ct = default);
}

public sealed class ProductBadgeService(DbContext_TuiXach db, IMemoryCache cache, TimeProvider? timeProvider = null) : IProductBadgeService
{
    public async Task<IReadOnlySet<int>> GetBestSellerIdsAsync(CancellationToken ct = default)
    {
        if (cache.TryGetValue("products:best-sellers:30d", out HashSet<int>? cached) && cached is not null)
            return cached;

        var since = VietnamTime.GetNow(timeProvider).AddDays(-30);
        var ids = await db.ChiTietDonHangs.AsNoTracking()
            .Where(x => x.DonHang != null && x.DonHang.ngayDat >= since && x.DonHang.trangThai != OrderStatus.DaHuy)
            .GroupBy(x => x.maTui)
            .Select(g => new { Id = g.Key, Sold = g.Sum(x => x.soLuong) })
            .OrderByDescending(x => x.Sold).ThenBy(x => x.Id)
            .Take(5).Select(x => x.Id).ToListAsync(ct);
        var result = ids.ToHashSet();
        cache.Set("products:best-sellers:30d", result, TimeSpan.FromMinutes(2));
        return result;
    }
}
