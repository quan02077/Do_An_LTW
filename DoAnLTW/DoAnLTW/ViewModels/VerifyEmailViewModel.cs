using System.ComponentModel.DataAnnotations;

namespace DoAnLTW.ViewModels;

public class VerifyEmailViewModel
{
    [Required(ErrorMessage = "Thiếu tên đăng nhập."), StringLength(50)] public string User { get; set; } = string.Empty;
    [Required(ErrorMessage = "Vui lòng nhập mã 6 số."), RegularExpression(@"^\d{6}$", ErrorMessage = "Mã gồm đúng 6 chữ số.")] public string Code { get; set; } = string.Empty;
}
