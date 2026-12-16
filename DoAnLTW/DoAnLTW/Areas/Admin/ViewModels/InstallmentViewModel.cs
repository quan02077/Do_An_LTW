using System.ComponentModel.DataAnnotations;
using DoAnLTW.Models;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace DoAnLTW.Areas.Admin.ViewModels;

public sealed class InstallmentFormViewModel : IValidatableObject
{
    [Required(ErrorMessage = "Vui lòng chọn số tháng.")]
    [Range(3, 12, ErrorMessage = "Chỉ hỗ trợ gói 3, 6 hoặc 12 tháng.")]
    [Display(Name = "Số tháng")]
    public int? SoThang { get; set; } = 3;

    [Required(ErrorMessage = "Vui lòng nhập lãi suất năm.")]
    [Range(typeof(decimal), "0", "100", ErrorMessage = "Lãi suất phải từ 0 đến 100%/năm.")]
    [Display(Name = "Lãi suất năm (%)")]
    public decimal? LaiSuat { get; set; } = 0m;

    [Required(ErrorMessage = "Vui lòng nhập phí trả góp.")]
    [Range(typeof(decimal), "0", "20", ErrorMessage = "Phí phải từ 0 đến 20%.")]
    [Display(Name = "Phí (%)")]
    public decimal? Phi { get; set; } = 0m;

    [Display(Name = "Kích hoạt")]
    public bool KichHoat { get; set; } = true;

    [BindNever]
    public List<GoiTraGop> Plans { get; set; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (SoThang.HasValue && !GoiTraGop.AllowedMonths.Contains(SoThang.Value))
        {
            yield return new ValidationResult("Chỉ hỗ trợ gói 3, 6 hoặc 12 tháng.", new[] { nameof(SoThang) });
        }
    }
}
