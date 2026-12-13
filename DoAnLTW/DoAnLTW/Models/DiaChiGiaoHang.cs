using System.ComponentModel.DataAnnotations;

namespace DoAnLTW.Models;

/// <summary>Sổ địa chỉ giao hàng của khách (tối đa 10 địa chỉ, đúng một địa chỉ mặc định).</summary>
public class DiaChiGiaoHang
{
    public const int MaxPerCustomer = 10;
    public static readonly string[] Nhans = ["Nhà", "Công ty", "Khác"];

    [Key] public int Id { get; set; }
    public int MaKH { get; set; }
    [Required, StringLength(20)] public string Nhan { get; set; } = "Nhà";
    [Required, StringLength(100)] public string TenNguoiNhan { get; set; } = string.Empty;
    [Required, StringLength(15)] public string Sdt { get; set; } = string.Empty;
    [Required, StringLength(255)] public string DiaChi { get; set; } = string.Empty;
    [StringLength(100)] public string? TinhThanh { get; set; }
    public bool MacDinh { get; set; }
    public DateTime TaoLuc { get; set; } = DateTime.UtcNow;
}
