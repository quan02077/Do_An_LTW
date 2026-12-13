using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DoAnLTW.Models;

public class YeuCauThietKe
{
    [Key] public int Id { get; set; }
    public int MaKH { get; set; }
    public KhachHang KhachHang { get; set; } = null!;
    [Required, StringLength(80)] public string LoaiTui { get; set; } = string.Empty;
    [Required, StringLength(80)] public string MauSac { get; set; } = string.Empty;
    [Required, StringLength(100)] public string ChatLieu { get; set; } = string.Empty;
    [Column(TypeName = "decimal(15,2)")] public decimal NganSach { get; set; }
    [StringLength(1000)] public string? GhiChu { get; set; }
    [Required, StringLength(30)] public string TrangThai { get; set; } = "Mới";
    [Column(TypeName = "decimal(15,2)")] public decimal? GiaBao { get; set; }
    [StringLength(1000)] public string? PhanHoi { get; set; }
    public DateTime TaoLuc { get; set; } = DateTime.UtcNow;
    public DateTime CapNhatLuc { get; set; } = DateTime.UtcNow;
    public ICollection<AnhThamKhaoThietKe> AnhThamKhao { get; set; } = new List<AnhThamKhaoThietKe>();
}

public class AnhThamKhaoThietKe
{
    [Key] public int Id { get; set; }
    public int YeuCauThietKeId { get; set; }
    public YeuCauThietKe YeuCauThietKe { get; set; } = null!;
    [Required, StringLength(80)] public string TenLuu { get; set; } = string.Empty;
    [Required, StringLength(20)] public string LoaiTep { get; set; } = string.Empty;
}
