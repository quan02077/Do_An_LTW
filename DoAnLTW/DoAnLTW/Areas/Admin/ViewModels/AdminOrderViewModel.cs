using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using DoAnLTW.Constants;

namespace DoAnLTW.Areas.Admin.ViewModels
{
    // 1. Dung cho trang danh sach don hang
    public class AdminOrderIndexViewModel
    {
        public List<AdminOrderViewModel> DonHangs { get; set; } = new();
        public int TotalResults { get; set; }
        public int Page { get; set; } = 1;
        public int TotalPages => Math.Max(1, (TotalResults + 14) / 15);
        public string? Keyword { get; set; }
        public string? SelectedTrangThai { get; set; }
        public List<SelectListItem> TrangThaiOptions { get; set; } = new();
    }

    // 2. Hien thi tung don hang tren bang danh sach
    public class AdminOrderViewModel
    {
        public bool DaXacNhanThongTin { get; set; }
        public DateTime? XacNhanThongTinLuc { get; set; }
        public string TrangThaiThanhToan { get; set; } = PaymentStatus.ChuaThanhToan;

        public int MaDH { get; set; }
        [Display(Name = "Mã đơn hàng")]
        public string MaHienThi => $"DH{MaDH:D2}";

        public int MaKH { get; set; }
        [Display(Name = "Mã khách hàng")]
        public string MaKHDisplay => $"KH{MaKH:D2}";

        [Display(Name = "Tên khách hàng")]
        public string TenKH { get; set; } = string.Empty;

        [Display(Name = "Email")]
        public string Email { get; set; } = string.Empty;

        [Display(Name = "SĐT")]
        public string SDT { get; set; } = string.Empty;

        [Display(Name = "Ngày đặt")]
        public DateTime NgayDat { get; set; }

        [Display(Name = "Tổng tiền")]
        public decimal TongTien { get; set; }

        [Display(Name = "Trạng thái")]
        public string TrangThai { get; set; } = string.Empty;

        [Display(Name = "Địa chỉ nhận")]
        public string DiaChiNhan { get; set; } = string.Empty;

        public bool LaQuaTang { get; set; }
        public DateTime? NgayHenGiao { get; set; }
        public string? KhungGioGiao { get; set; }
        public bool CanHoanTien { get; set; }
        public bool CanXuLyThanhToan { get; set; }
    }

    // 3. Dung cho trang xem chi tiet va cap nhat trang thai
    public class AdminOrderFormViewModel
    {
        public bool DaXacNhanThongTin { get; set; }
        public DateTime? XacNhanThongTinLuc { get; set; }
        public string PhuongThucThanhToan { get; set; } = string.Empty;
        public string TrangThaiThanhToan { get; set; } = PaymentStatus.ChuaThanhToan;
        public DateTime? NgayThanhToan { get; set; }

        public int MaDH { get; set; }
        [Display(Name = "Mã đơn hàng")]
        public string MaHienThi => $"DH{MaDH:D2}";

        public int MaKH { get; set; }
        [Display(Name = "Mã khách hàng")]
        public string MaKHDisplay => $"KH{MaKH:D2}";

        [Display(Name = "Tên khách hàng")]
        public string TenKH { get; set; } = string.Empty;

        [Display(Name = "Email")]
        public string Email { get; set; } = string.Empty;

        [Display(Name = "SĐT")]
        public string SDT { get; set; } = string.Empty;

        [Display(Name = "Ngày đặt")]
        public DateTime NgayDat { get; set; }

        [Display(Name = "Tổng tiền")]
        public decimal TongTien { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn trạng thái.")]
        [Display(Name = "Trạng thái")]
        public string TrangThai { get; set; } = string.Empty;

        [Display(Name = "Địa chỉ nhận")]
        public string DiaChiNhan { get; set; } = string.Empty;

        public string TenNguoiNhan { get; set; } = string.Empty;
        public string SdtNguoiNhan { get; set; } = string.Empty;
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
        public bool CanHoanTien { get; set; }
        public bool CanXuLyThanhToan { get; set; }

        public List<SelectListItem> TrangThaiOptions { get; set; } = new();
        public List<AdminOrderItemViewModel> ChiTietDonHangs { get; set; } = new();
    }

    // 4. Tung dong san pham trong chi tiet don hang
    public class AdminOrderItemViewModel
    {
        public int MaTui { get; set; }
        public string TenTui { get; set; } = string.Empty;
        public string? HinhAnh { get; set; }
        public int SoLuong { get; set; }
        public decimal DonGia { get; set; }
        public decimal ThanhTien => SoLuong * DonGia;
    }
}
