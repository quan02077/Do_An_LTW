using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace DoAnLTW.ViewModels;

public class ProfileViewModel
{
    [BindNever]
    public int MaKH { get; set; }

    [BindNever]
    [Display(Name = "tên đăng nhập")]
    public string TenDangNhap { get; set; } = string.Empty;

    [BindNever]
    [Display(Name = "vai trò tài khoản")]
    public string VaiTro { get; set; } = string.Empty;

    [Required(ErrorMessage = "vui lòng nhập họ và tên.")]
    [StringLength(100, ErrorMessage = "họ và tên không được vượt quá 100 ký tự.")]
    [Display(Name = "họ và tên")]
    public string HoTen { get; set; } = string.Empty;

    [Required(ErrorMessage = "vui lòng nhập địa chỉ email.")]
    [RegularExpression(EmailRules.Pattern, ErrorMessage = "địa chỉ email không đúng định dạng (vd: example@gmail.com).")]
    [StringLength(100, ErrorMessage = "email không được vượt quá 100 ký tự.")]
    [Display(Name = "địa chỉ email")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "vui lòng nhập số điện thoại.")]
    [RegularExpression(@"^0\d{9}$", ErrorMessage = "số điện thoại phải gồm 10 chữ số và bắt đầu bằng số 0.")]
    [Display(Name = "số điện thoại")]
    public string SoDienThoai { get; set; } = string.Empty;

    [StringLength(255, ErrorMessage = "địa chỉ không vượt quá 255 ký tự.")]
    [Display(Name = "địa chỉ giao hàng")]
    public string? DiaChi { get; set; }

    [BindNever]
    public int SoDonHang { get; set; }

    [BindNever]
    public decimal TongChiTieu { get; set; }

    [BindNever]
    public bool IsVip { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Ngày sinh")]
    public DateTime? NgaySinh { get; set; }
}

public class ChangePasswordViewModel
{
    [Required(ErrorMessage = "vui lòng nhập mật khẩu hiện tại.")]
    [StringLength(100, ErrorMessage = "mật khẩu hiện tại không được vượt quá 100 ký tự.")]
    [DataType(DataType.Password)]
    [Display(Name = "mật khẩu hiện tại")]
    public string MatKhauHienTai { get; set; } = string.Empty;

    [Required(ErrorMessage = "vui lòng nhập mật khẩu mới.")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "mật khẩu mới phải có ít nhất 6 ký tự.")]
    [DataType(DataType.Password)]
    [Display(Name = "mật khẩu mới")]
    public string MatKhauMoi { get; set; } = string.Empty;

    [Required(ErrorMessage = "vui lòng xác nhận lại mật khẩu mới.")]
    [DataType(DataType.Password)]
    [Compare("MatKhauMoi", ErrorMessage = "mật khẩu xác nhận không khớp với mật khẩu mới.")]
    [Display(Name = "xác nhận mật khẩu mới")]
    public string XacNhanMatKhauMoi { get; set; } = string.Empty;
}
