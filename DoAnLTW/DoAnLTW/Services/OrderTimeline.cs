using DoAnLTW.Data;
using DoAnLTW.Models;

namespace DoAnLTW.Services;

public static class OrderTimeline
{
    /// <summary>Thêm một mốc vào ngữ cảnh đang theo dõi; được lưu cùng SaveChanges của giao tác thay đổi trạng thái.</summary>
    public static void Add(DbContext_TuiXach db, int maDh, string loai, string? ghiChu = null, string source = "Hệ thống", int? actorId = null) =>
        db.DonHangLichSus.Add(new DonHangLichSu { MaDH = maDh, Loai = loai, GhiChu = ghiChu, NguonThucHien = source, NguoiThucHienId = actorId });
}
