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
        YeuThich? added = null;
        if (item == null)
        {
            added = new YeuThich { maKH = maKH, maTui = maTui, ngayThem = VietnamTime.Now };
            db.YeuThichs.Add(added);
        }
        else db.YeuThichs.Remove(item);
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException ex) when (ConcurrencyGuard.IsForeignKeyViolation(ex))
        {
            db.ChangeTracker.Clear();
            return ServiceResult<WishlistToggle>.Fail("Sản phẩm không tồn tại.");
        }
        catch (DbUpdateException) when (added != null)
        {
            db.Entry(added).State = EntityState.Detached;
            if (!await db.YeuThichs.AsNoTracking().AnyAsync(x => x.maKH == maKH && x.maTui == maTui, ct)) throw;
            return ServiceResult<WishlistToggle>.Ok(new(true, await CountAsync(maKH, ct)));
        }
        catch (DbUpdateConcurrencyException) when (item != null)
        {
            db.Entry(item).State = EntityState.Detached;
            if (await db.YeuThichs.AsNoTracking().AnyAsync(x => x.maKH == maKH && x.maTui == maTui, ct)) throw;
            return ServiceResult<WishlistToggle>.Ok(new(false, await CountAsync(maKH, ct)));
        }
        return ServiceResult<WishlistToggle>.Ok(new(item == null, await CountAsync(maKH, ct)));
    }
    public async Task<IReadOnlyList<YeuThich>> GetListAsync(int maKH, CancellationToken ct = default) =>
        await db.YeuThichs.AsNoTracking().Include(x => x.TuiXach).ThenInclude(x => x!.HinhAnhTuis)
            .Include(x => x.TuiXach).ThenInclude(x => x!.KhuyenMai)
            .Where(x => x.maKH == maKH).OrderByDescending(x => x.ngayThem).ToListAsync(ct);
    public Task<bool> IsFavoriteAsync(int maKH, int maTui, CancellationToken ct = default) =>
        db.YeuThichs.AnyAsync(x => x.maKH == maKH && x.maTui == maTui, ct);
    public Task<int> CountAsync(int maKH, CancellationToken ct = default) => db.YeuThichs.CountAsync(x => x.maKH == maKH, ct);
}
