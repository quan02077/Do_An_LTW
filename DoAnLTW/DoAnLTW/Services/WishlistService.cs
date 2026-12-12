using DoAnLTW.Data;
using DoAnLTW.Models;
using Microsoft.EntityFrameworkCore;

namespace DoAnLTW.Services;

public record WishlistToggle(bool IsFavorite, int Count);
public interface IWishlistService
{
    Task<ServiceResult<WishlistToggle>> ToggleAsync(int maKH, int maTui, CancellationToken ct = default);
    Task<IReadOnlyList<YeuThich>> GetListAsync(int maKH, CancellationToken ct = default);
    Task<bool> IsFavoriteAsync(int maKH, int maTui, CancellationToken ct = default);
    Task<int> CountAsync(int maKH, CancellationToken ct = default);
}

public class WishlistService(DbContext_TuiXach db) : IWishlistService
{
    public async Task<ServiceResult<WishlistToggle>> ToggleAsync(int maKH, int maTui, CancellationToken ct = default)
    {
        if (!await db.TuiXachs.AnyAsync(x => x.maTui == maTui, ct)) return ServiceResult<WishlistToggle>.Fail("Sản phẩm không tồn tại.");
        var item = await db.YeuThichs.FindAsync([maKH, maTui], ct);
        if (item == null) db.YeuThichs.Add(new YeuThich { maKH = maKH, maTui = maTui, ngayThem = VietnamTime.Now });
        else db.YeuThichs.Remove(item);
        await db.SaveChangesAsync(ct);
        return ServiceResult<WishlistToggle>.Ok(new(item == null, await CountAsync(maKH, ct)));
    }
    public async Task<IReadOnlyList<YeuThich>> GetListAsync(int maKH, CancellationToken ct = default) =>
        await db.YeuThichs.AsNoTracking().Include(x => x.TuiXach).ThenInclude(x => x!.HinhAnhTuis)
            .Where(x => x.maKH == maKH).OrderByDescending(x => x.ngayThem).ToListAsync(ct);
    public Task<bool> IsFavoriteAsync(int maKH, int maTui, CancellationToken ct = default) =>
        db.YeuThichs.AnyAsync(x => x.maKH == maKH && x.maTui == maTui, ct);
    public Task<int> CountAsync(int maKH, CancellationToken ct = default) => db.YeuThichs.CountAsync(x => x.maKH == maKH, ct);
}
