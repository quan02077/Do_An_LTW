using System.ComponentModel.DataAnnotations;
using DoAnLTW.Services;
using DoAnLTW.Constants;

namespace DoAnLTW.ViewModels;

/// <summary>
/// Model nhận dữ liệu tìm kiếm từ form tra cứu
/// </summary>
public class OrderTrackingSearchViewModel
{
    [Required(ErrorMessage = "Vui lòng nhập mã đơn hàng (Ví dụ: DH01 hoặc 1).")]
    [StringLength(20, ErrorMessage = "Mã đơn hàng không được vượt quá 20 ký tự.")]
    [RegularExpression(@"^(?:[dD][hH])?[0-9]{1,10}$", ErrorMessage = "Mã đơn hàng không hợp lệ.")]
    [Display(Name = "Mã đơn hàng")]
    public string MaDonHang { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập số điện thoại đặt hàng.")]
    [RegularExpression(@"^0[35789][0-9]{8}$", ErrorMessage = "Số điện thoại không đúng định dạng (10 chữ số).")]
    [Display(Name = "Số điện thoại")]
    public string SoDienThoai { get; set; } = string.Empty;
}

/// <summary>
/// Chi tiết từng sản phẩm trong đơn hàng tra cứu
/// </summary>
public class OrderTrackingItemViewModel
{
    public int MaTui { get; set; }
    public string MaHienThi => $"TX{MaTui:D2}";
    public string TenTui { get; set; } = string.Empty;
    public int SoLuong { get; set; }
    public decimal DonGia { get; set; }
    public decimal ThanhTien { get; set; }
    public string? HinhAnh { get; set; }
}

/// <summary>
/// Kết quả thông tin đơn hàng sau khi tra cứu thành công
/// </summary>
public class OrderTrackingResultViewModel
{
    public int MaDH { get; set; }
    public string MaHienThi => $"DH{MaDH:D2}";
    public DateTime NgayDat { get; set; }
    public string TrangThai { get; set; } = string.Empty;
    public string TenNguoiNhan { get; set; } = string.Empty;
    public string SdtNguoiNhan { get; set; } = string.Empty;
    public string DiaChiNhan { get; set; } = string.Empty;
    public string PhuongThucThanhToan { get; set; } = string.Empty;
    public string TrangThaiThanhToan { get; set; } = PaymentStatus.ChuaThanhToan;
    public string PhuongThucThanhToanHienThi => PaymentMethod.GetLabel(PhuongThucThanhToan);
    public decimal TongTien { get; set; }
    public string? GhiChu { get; set; }
    public bool LaQuaTang { get; set; }
    public bool GoiQua { get; set; }
    public decimal PhiGoiQua { get; set; }
    public bool AnGiaTrenPhieu { get; set; }
    public string? LoiNhanThiep { get; set; }
    public DateTime? NgayHenGiao { get; set; }
    public string? KhungGioGiao { get; set; }
    public string KhungGioGiaoHienThi => DeliverySchedule.GetSlotLabel(KhungGioGiao);
    public decimal PhiVanChuyen { get; set; }
    public string? KhuVucGiao { get; set; }
    public string? ThoiGianGiaoDuKien { get; set; }

    /// <summary>Hạn giữ hàng của đơn chuyển khoản chưa thanh toán (giờ Việt Nam); null nếu không áp dụng.</summary>
    public DateTime? GiuHangDen { get; set; }

    public List<OrderTrackingItemViewModel> ChiTietDonHangs { get; set; } = [];

    /// <summary>Dòng thời gian (giờ Việt Nam), cũ nhất trước.</summary>
    public List<OrderTimelineEntry> LichSu { get; set; } = [];

    // Thông tin phục vụ Stepper trạng thái đơn hàng
    public int StepIndex => TrangThai switch
    {
        OrderStatus.ChoDuyet => 1,
        OrderStatus.DangGiao => 2,
        OrderStatus.HoanTat => 3,
        _ => 0 // Đã hủy
    };

    public bool IsCancelled => TrangThai == OrderStatus.DaHuy;
    public bool IsCompleted => TrangThai == OrderStatus.HoanTat;

    internal DateTime? NowOverride { get; set; }
    private DateTime CurrentTime => NowOverride ?? VietnamTime.Now;

    // Thông tin thẻ bảo hành điện tử (cho đơn hàng đã hoàn tất)
    public bool CoBaoHanh => IsCompleted;
    public DateTime? NgayHetHanBaoHanh => DoAnLTW.Constants.ShopInfo.WarrantyUntil(NgayDat);
    public bool ConHanBaoHanh => CoBaoHanh && CurrentTime <= NgayHetHanBaoHanh;
    public int SoNgayConLai => NgayHetHanBaoHanh.HasValue ? Math.Max(0, (NgayHetHanBaoHanh.Value - CurrentTime).Days) : 0;
}

/// <summary>
/// ViewModel tổng hợp cho trang Tra cứu đơn hàng
/// </summary>
public class OrderTrackingIndexViewModel
{
    public OrderTrackingSearchViewModel Form { get; set; } = new();
    public OrderTrackingResultViewModel? Result { get; set; }
    public bool HasSearched { get; set; }
    public string? ErrorMessage { get; set; }
}
