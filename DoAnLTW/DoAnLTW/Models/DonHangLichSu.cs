using System.ComponentModel.DataAnnotations;

namespace DoAnLTW.Models;

/// <summary>Một mốc trong dòng thời gian đơn hàng; ghi cùng giao tác với thay đổi trạng thái.</summary>
public class DonHangLichSu
{
    [Key] public long Id { get; set; }
    public int MaDH { get; set; }
    [Required, StringLength(40)] public string Loai { get; set; } = string.Empty;
    [StringLength(300)] public string? GhiChu { get; set; }
    /// <summary>Tài khoản thực hiện (null nếu do khách hoặc hệ thống/webhook).</summary>
    public int? NguoiThucHienId { get; set; }
    [StringLength(30)] public string NguonThucHien { get; set; } = "Hệ thống";
    public DateTime TaoLuc { get; set; } = DateTime.UtcNow;
}

public static class OrderTimelineEvent
{
    public const string DatHang = "Đặt hàng";
    public const string XacNhanThongTin = "Khách xác nhận thông tin nhận hàng";
    public const string ChoThanhToan = "Chờ thanh toán";
    public const string BaoChuyenKhoan = "Khách báo đã chuyển khoản";
    public const string DaThanhToan = "Đã thanh toán";
    public const string DongGoi = "Đang xử lý";
    public const string DangGiao = "Đang giao";
    public const string HoanTat = "Hoàn tất";
    public const string DaHuy = "Đã hủy";
    public const string HetHan = "Hết hạn giữ hàng";
    public const string CanHoanTien = "Cần hoàn tiền";
}
