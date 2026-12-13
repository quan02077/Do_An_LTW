using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DoAnLTW.Models;

/// <summary>Gói trả góp tham khảo (không lưu thanh toán trả góp thật): số tháng, lãi suất năm và phí trả trước theo phần trăm giá.</summary>
public class GoiTraGop
{
    public static readonly int[] AllowedMonths = [3, 6, 12];

    [Key] public int Id { get; set; }
    public int SoThang { get; set; }
    [Column(TypeName = "decimal(5,2)")] public decimal LaiSuatNamPhanTram { get; set; }
    [Column(TypeName = "decimal(5,2)")] public decimal PhiPhanTram { get; set; }
    public bool KichHoat { get; set; } = true;
    public DateTime CapNhatLuc { get; set; } = DateTime.UtcNow;
}
