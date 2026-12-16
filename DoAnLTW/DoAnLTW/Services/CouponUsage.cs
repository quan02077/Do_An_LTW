using DoAnLTW.Data;
using DoAnLTW.Models;
using Microsoft.EntityFrameworkCore;

namespace DoAnLTW.Services;

/// <summary>Hoàn lượt dùng mã (lượt khuyến mãi) khi đơn bị hủy; gọi trong cùng giao tác với việc hoàn kho.</summary>
public static class CouponUsage
{
    public static async Task ReleaseAsync(DbContext_TuiXach db, int maDh, CancellationToken ct)
    {
        db.KhuyenMaiSuDungs.RemoveRange(await db.KhuyenMaiSuDungs.Where(x => x.MaDH == maDh).ToListAsync(ct));
    }
}
