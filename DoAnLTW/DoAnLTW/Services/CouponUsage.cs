using DoAnLTW.Data;
using DoAnLTW.Models;
using Microsoft.EntityFrameworkCore;

namespace DoAnLTW.Services;

/// <summary>Hoàn lượt dùng mã (mã thu cũ, lượt khuyến mãi) khi đơn bị hủy; gọi trong cùng giao tác với việc hoàn kho.</summary>
public static class CouponUsage
{
    public static async Task ReleaseAsync(DbContext_TuiXach db, int maDh, CancellationToken ct)
    {
        db.KhuyenMaiSuDungs.RemoveRange(await db.KhuyenMaiSuDungs.Where(x => x.MaDH == maDh).ToListAsync(ct));
        var vouchers = await db.YeuCauThuCus.Where(x => x.MaDHSuDung == maDh).ToListAsync(ct);
        foreach (var voucher in vouchers)
        {
            voucher.MaDHSuDung = null;
            voucher.TrangThai = YeuCauThuCu.TrangThaiDaDuyet;
            voucher.CapNhatLuc = DateTime.UtcNow;
        }
    }
}
