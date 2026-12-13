using System.ComponentModel.DataAnnotations;
using DoAnLTW.Constants;
using DoAnLTW.Services;

namespace DoAnLTW.ViewModels;

public class CheckoutViewModel
{
    // tùy chọn khi chọn mua: chỉ thanh toán những sản phẩm được tick trong giỏ
    [MinLength(1, ErrorMessage = "Vui lòng chọn ít nhất một sản phẩm để thanh toán.")]
    public List<int> SelectedMaTui { get; set; } = new();

    [Required(ErrorMessage = "Vui lòng nhập tên người nhận.")]
    [StringLength(100, ErrorMessage = "Tên người nhận không quá 100 ký tự.")]
    [Display(Name = "Tên người nhận")]
    public string TenNguoiNhan { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập số điện thoại người nhận.")]
    [RegularExpression(@"^0\d{9}$", ErrorMessage = "Số điện thoại phải gồm 10 chữ số và bắt đầu bằng số 0.")]
    [Display(Name = "Số điện thoại")]
    public string SdtNguoiNhan { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập địa chỉ nhận hàng.")]
    [StringLength(255, ErrorMessage = "Địa chỉ không quá 255 ký tự.")]
    [Display(Name = "Địa chỉ nhận hàng")]
    public string DiaChiNhan { get; set; } = string.Empty;

    // tùy chọn khi đặt hàng: giá trị hợp lệ được service kiểm tra lại bằng PaymentMethod.IsValid
    [Required(ErrorMessage = "Vui lòng chọn phương thức thanh toán.")]
    [Display(Name = "Phương thức thanh toán")]
    public string PhuongThucThanhToan { get; set; } = "COD";

    [StringLength(500, ErrorMessage = "Ghi chú không quá 500 ký tự.")]
    [Display(Name = "Ghi chú cho người bán")]
    public string? GhiChu { get; set; }

    [StringLength(30, ErrorMessage = "Mã giảm giá không quá 30 ký tự.")]
    [Display(Name = "Mã giảm giá")]
    public string? MaGiamGia { get; set; }

    [Display(Name = "Đặt làm quà tặng")]
    public bool LaQuaTang { get; set; }

    [StringLength(100, ErrorMessage = "Tên người nhận quà không quá 100 ký tự.")]
    [Display(Name = "Tên người nhận quà")]
    public string? TenNguoiNhanQua { get; set; }

    [RegularExpression(@"^$|^(0\d{9})$", ErrorMessage = "Số điện thoại người nhận quà phải gồm 10 chữ số và bắt đầu bằng số 0.")]
    [Display(Name = "SĐT người nhận quà")]
    public string? SdtNguoiNhanQua { get; set; }

    [StringLength(255, ErrorMessage = "Địa chỉ nhận quà không quá 255 ký tự.")]
    [Display(Name = "Địa chỉ nhận quà")]
    public string? DiaChiNhanQua { get; set; }

    [Display(Name = "Gói quà cao cấp")]
    public bool GoiQua { get; set; }

    [Display(Name = "Ẩn giá trên phiếu giao hàng")]
    public bool AnGiaTrenPhieu { get; set; }

    [StringLength(200, ErrorMessage = "Lời nhắn thiệp không quá 200 ký tự.")]
    [Display(Name = "Lời nhắn thiệp")]
    public string? LoiNhanThiep { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Ngày hẹn giao")]
    public DateTime? NgayHenGiao { get; set; }

    [StringLength(20)]
    [Display(Name = "Khung giờ giao")]
    public string? KhungGioGiao { get; set; }

    [Display(Name = "Khu vực giao hàng")]
    public int? KhuVucGiaoId { get; set; }

    [StringLength(100)]
    public string? TinhThanhGiao { get; set; }

    [StringLength(100)]
    public string? QuanHuyenGiao { get; set; }

    // khóa chống đặt trùng, sinh ở trang thanh toán: bấm đúp, F5 sau POST, hai tab... chỉ tạo đúng một đơn.
    public Guid? KhoaDatHang { get; set; }

    // tổng tạm tính và ưu đãi VIP khách ĐÃ THẤY trên trang thanh toán. Chỉ dùng để so sánh với giá tính lại trong
    // giao dịch (không bao giờ dùng để tính tiền); lệch thì không đặt và hiện lại trang với số mới.
    public decimal? TongTamTinhDaXem { get; set; }
    public bool? DaXemUuDaiVip { get; set; }
}

public record OrderItemViewModel(
    int MaTui,
    string TenTui,
    string? Anh,
    int SoLuong,
    decimal DonGia,
    decimal ThanhTien)
{
    public string MaHienThi => $"TX{MaTui:D2}";
}

public record OrderTimelineEntry(DateTime Luc, string Loai, string? GhiChu);

public record OrderViewModel(
    int MaDonHang,
    DateTime NgayDat,
    string TrangThai,
    string DiaChiNhan,
    decimal TongTien,
    IReadOnlyCollection<OrderItemViewModel> Items,
    string TenNguoiNhan = "",
    string SdtNguoiNhan = "",
    string PhuongThucThanhToan = "",
    string? GhiChu = null,
    string TrangThaiThanhToan = PaymentStatus.ChuaThanhToan,
    DateTime? GiuHangDen = null,
    bool LaQuaTang = false,
    bool GoiQua = false,
    decimal PhiGoiQua = 0m,
    bool AnGiaTrenPhieu = false,
    string? LoiNhanThiep = null,
    DateTime? NgayHenGiao = null,
    string? KhungGioGiao = null,
    decimal PhiVanChuyen = 0m,
    string? KhuVucGiao = null,
    string? ThoiGianGiaoDuKien = null,
    IReadOnlyList<OrderTimelineEntry>? LichSu = null)
{
    public string MaHienThi => $"DH{MaDonHang:D2}";

    public OrderTrackingResultViewModel ToTrackingResult() => new()
    {
        MaDH = MaDonHang,
        NgayDat = NgayDat,
        TrangThai = TrangThai,
        DiaChiNhan = DiaChiNhan,
        TongTien = TongTien,
        TenNguoiNhan = TenNguoiNhan,
        SdtNguoiNhan = SdtNguoiNhan,
        PhuongThucThanhToan = PhuongThucThanhToan,
        TrangThaiThanhToan = TrangThaiThanhToan,
        GhiChu = GhiChu,
        GiuHangDen = GiuHangDen,
        LaQuaTang = LaQuaTang,
        GoiQua = GoiQua,
        PhiGoiQua = PhiGoiQua,
        AnGiaTrenPhieu = AnGiaTrenPhieu,
        LoiNhanThiep = LoiNhanThiep,
        NgayHenGiao = NgayHenGiao,
        KhungGioGiao = KhungGioGiao,
        PhiVanChuyen = PhiVanChuyen,
        KhuVucGiao = KhuVucGiao,
        ThoiGianGiaoDuKien = ThoiGianGiaoDuKien,
        LichSu = LichSu?.ToList() ?? [],
        ChiTietDonHangs = Items.Select(i => new OrderTrackingItemViewModel
        {
            MaTui = i.MaTui,
            TenTui = i.TenTui,
            HinhAnh = i.Anh,
            SoLuong = i.SoLuong,
            DonGia = i.DonGia,
            ThanhTien = i.ThanhTien
        }).ToList()
    };
}

public record CheckoutPageViewModel(
    CartViewModel Cart,
    CheckoutViewModel Checkout,
    bool IsVip = false,
    decimal GiftWrapFee = StoreSettingKeys.DefaultGiftWrapFee,
    IReadOnlyList<ShippingZoneDto>? ShippingZones = null,
    decimal FreeShippingThreshold = StoreSettingKeys.DefaultFreeShippingThreshold);

public record PaymentViewModel(int MaDH, decimal TongTien, DateTime? GiuHangDen = null)
{
    public string MaHienThi => $"DH{MaDH:D2}";
    public string NoiDung => $"BASAU {MaHienThi}";

    public static bool SoTienHopLe(decimal amount) =>
        amount > 0 && amount <= 9_999_999_999_999m && amount == decimal.Truncate(amount);
}

public sealed record OrderPaymentStatusDto(
    int MaDH,
    string MaHienThi,
    string TrangThai,
    string TrangThaiThanhToan,
    string TrangThaiThanhToanNhan,
    DateTime? NgayThanhToan,
    bool DaThanhToan);
