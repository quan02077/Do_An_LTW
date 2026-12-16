using DoAnLTW.Data;
using DoAnLTW.Models;
using Microsoft.EntityFrameworkCore;

namespace DoAnLTW.Services;

public sealed record BannerImageInfo(string? Khoa, string NguonAnh, DateTime CapNhatLuc);

public interface IBannerImageStore
{
    Task<IReadOnlyList<BannerImageInfo>> ListAsync(CancellationToken ct = default);
    Task<BannerAnh?> GetAsync(string khoa, CancellationToken ct = default);
    Task SaveUploadAsync(string khoa, byte[] bytes, CancellationToken ct = default);
    /// <summary>Xóa ảnh theo khóa; trả về nguồn ảnh (seed/upload/...) hoặc null nếu không tồn tại.</summary>
    Task<string?> DeleteAsync(string khoa, CancellationToken ct = default);
}

/// <summary>Truy cập bảng BannerAnhCaches cho API ảnh banner.</summary>
public sealed class BannerImageStore(DbContext_TuiXach db) : IBannerImageStore
{
    public async Task<IReadOnlyList<BannerImageInfo>> ListAsync(CancellationToken ct = default) =>
        await db.BannerAnhCaches.AsNoTracking().Where(x => x.Khoa != null)
            .Select(x => new BannerImageInfo(x.Khoa, x.NguonAnh, x.CapNhatLuc)).ToListAsync(ct);

    public Task<BannerAnh?> GetAsync(string khoa, CancellationToken ct = default) =>
        db.BannerAnhCaches.AsNoTracking().FirstOrDefaultAsync(x => x.Khoa == khoa, ct);

    public async Task SaveUploadAsync(string khoa, byte[] bytes, CancellationToken ct = default)
    {
        var row = await db.BannerAnhCaches.FirstOrDefaultAsync(x => x.Khoa == khoa, ct);
        if (row == null)
        {
            row = new BannerAnh { Hash = BannerImageService.HashFor("upload:" + khoa), Khoa = khoa, TuKhoa = khoa };
            db.BannerAnhCaches.Add(row);
        }
        Apply(row, bytes);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ConcurrencyGuard.IsDuplicateKey(ex))
        {
            db.ChangeTracker.Clear();
            row = await db.BannerAnhCaches.SingleAsync(x => x.Khoa == khoa, ct);
            Apply(row, bytes);
            await db.SaveChangesAsync(ct);
        }
    }

    private static void Apply(BannerAnh row, byte[] bytes)
    {
        row.DuLieu = bytes;
        row.CreditUrl = "";
        row.NguonAnh = "upload";
        row.ContentType = "image/jpeg";
        row.CapNhatLuc = DateTime.UtcNow;
    }

    public async Task<string?> DeleteAsync(string khoa, CancellationToken ct = default)
    {
        var row = await db.BannerAnhCaches.FirstOrDefaultAsync(x => x.Khoa == khoa, ct);
        if (row == null) return null;
        db.BannerAnhCaches.Remove(row);
        await db.SaveChangesAsync(ct);
        return row.NguonAnh;
    }
}
