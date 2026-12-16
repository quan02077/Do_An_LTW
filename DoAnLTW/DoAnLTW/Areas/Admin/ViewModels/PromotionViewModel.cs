using System.ComponentModel.DataAnnotations;

namespace DoAnLTW.Areas.Admin.ViewModels
{
    public class PromotionIndexViewModel
    {
        public List<PromotionViewModel> KhuyenMais { get; set; } = new();
        public string? Keyword { get; set; }
    }
    public class PromotionViewModel
    {
        public int MaKM { get; set; }
        [Display(Name = "Mã khuyến mãi")]
        public string MaHienThi => $"KM{MaKM:D2}";

        [Display(Name = "Tên khuyến mãi")]
        public string TenKM { get; set; } = string.Empty;
        public string? MaGiamGia { get; set; }

        [Display(Name = "Phần trăm giảm")]
        public int PhanTramGiam { get; set; }

        [Display(Name = "Ngày bắt đầu")]
        public DateTime NgayBatDau { get; set; }

        [Display(Name = "Ngày kết thúc")]
        public DateTime NgayKetThuc { get; set; }

        [Display(Name = "Trạng thái")]
        public string TrangThai { get; set; } = string.Empty;

        [Display(Name = "Số sản phẩm áp dụng")]
        public int SoSanPham { get; set; }
    }

    public class PromotionFormViewModel : IValidatableObject
    {
        public int MaKM { get; set; }
        [Display(Name = "Mã khuyến mãi")]
        public string MaHienThi => $"KM{MaKM:D2}";
        [Required(ErrorMessage = "Vui lòng nhập tên khuyến mãi.")]
        [StringLength(100, ErrorMessage = "Tên khuyến mãi không được vượt quá 100 ký tự.")]
        [Display(Name = "Tên khuyến mãi")]
        public string TenKM { get; set; } = string.Empty;

        [StringLength(30, ErrorMessage = "Mã giảm giá không quá 30 ký tự.")]
        [RegularExpression(@"^[A-Za-z0-9-]+$", ErrorMessage = "Mã chỉ gồm chữ không dấu, số và dấu gạch ngang.")]
        [Display(Name = "Mã giảm giá toàn đơn")]
        public string? MaGiamGia { get; set; }
        [Required(ErrorMessage = "Vui lòng nhập phần trăm giảm.")]
        [Range(1, 100, ErrorMessage = "Phần trăm giảm phải từ 1 đến 100.")]
        [Display(Name = "Phần trăm giảm")]
        public int PhanTramGiam { get; set; }
        [Required(ErrorMessage = "Vui lòng chọn ngày bắt đầu.")]
        [Display(Name = "Ngày bắt đầu")]
        public DateTime NgayBatDau { get; set; }
        [Required(ErrorMessage = "Vui lòng chọn ngày kết thúc.")]
        [Display(Name = "Ngày kết thúc")]
        public DateTime NgayKetThuc { get; set; }
        [Display(Name = "Trạng thái")]
        public bool TrangThai { get; set; } = true;

        [Range(1, 100, ErrorMessage = "Giới hạn mỗi khách phải từ 1 đến 100 lần.")]
        [Display(Name = "Số lần tối đa mỗi khách")]
        public int GioiHanMoiNguoi { get; set; } = 1;

        [Range(1, 10000000, ErrorMessage = "Tổng lượt dùng tối đa phải từ 1 đến 10.000.000.")]
        [Display(Name = "Tổng lượt dùng tối đa")]
        public int? TongLuotToiDa { get; set; }

        [Range(typeof(decimal), "0", "1000000000", ErrorMessage = "Đơn tối thiểu phải từ 0 đến 1.000.000.000 đ.")]
        [Display(Name = "Đơn tối thiểu (₫)")]
        public decimal? DonToiThieu { get; set; }

        // mã các túi xách được tick checkbox để áp dụng khuyến mãi này
        [Display(Name = "Sản phẩm áp dụng")]
        public List<int> SelectedMaTui { get; set; } = new();

        // danh sách hiển thị checkbox (không gửi từ form, service nạp lại mỗi lần hiển thị)
        public List<PromotionProductOption> SanPhamOptions { get; set; } = new();

        // ngày hợp lý: chặn năm 0001 (cũng là giá trị mặc định khi bỏ trống) hoặc 9999: hợp lệ với kiểu DateTime nhưng vô nghĩa với một đợt khuyến mãi
        private static readonly DateTime NgayNhoNhat = new(2000, 1, 1);
        private static readonly DateTime NgayLonNhat = new(2100, 12, 31);

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (!string.IsNullOrWhiteSpace(MaGiamGia) && SelectedMaTui.Count > 0)
                yield return new ValidationResult("Chiến dịch dùng mã toàn đơn không chọn sản phẩm riêng.", new[] { nameof(MaGiamGia), nameof(SelectedMaTui) });
            if (NgayBatDau < NgayNhoNhat || NgayBatDau > NgayLonNhat)
            {
                yield return new ValidationResult("Ngày bắt đầu phải nằm trong khoảng năm 2000 đến 2100.", new[] { nameof(NgayBatDau) });
            }

            if (NgayKetThuc < NgayNhoNhat || NgayKetThuc > NgayLonNhat)
            {
                yield return new ValidationResult("Ngày kết thúc phải nằm trong khoảng năm 2000 đến 2100.", new[] { nameof(NgayKetThuc) });
            }

            if (NgayKetThuc < NgayBatDau)
            {
                yield return new ValidationResult("Ngày kết thúc phải lớn hơn hoặc bằng ngày bắt đầu.", new[] { nameof(NgayKetThuc) });
            }

            if (TongLuotToiDa.HasValue && TongLuotToiDa.Value < GioiHanMoiNguoi)
            {
                yield return new ValidationResult("Tổng lượt dùng tối đa phải lớn hơn hoặc bằng số lần tối đa mỗi khách.", new[] { nameof(TongLuotToiDa) });
            }
        }
    }

    // một dòng trong danh sách checkbox chọn sản phẩm
    public class PromotionProductOption
    {
        public int MaTui { get; set; }
        public string MaHienThi => $"TX{MaTui:D2}";
        public string TenTui { get; set; } = string.Empty;
        public decimal DonGia { get; set; }
        public string? HinhAnh { get; set; }

        // khuyến mãi mà túi đang thuộc (null = chưa có khuyến mãi)
        public int? MaKMHienTai { get; set; }
        public string? TenKMHienTai { get; set; }
    }
}
