using System.ComponentModel.DataAnnotations;

namespace DoAnLTW.Models;

public class PhieuNhapKho
{
    [Key] public long Id { get; set; }
    [Required, StringLength(64)] public string MaYeuCau { get; set; } = string.Empty;
    [StringLength(300)] public string? GhiChu { get; set; }
    public DateTime TaoLuc { get; set; } = DateTime.UtcNow;
    public int? NguoiThucHienId { get; set; }
    public TaiKhoan? NguoiThucHien { get; set; }
    public ICollection<DongPhieuNhapKho> DongPhieu { get; set; } = new List<DongPhieuNhapKho>();
}

public class DongPhieuNhapKho
{
    [Key] public long Id { get; set; }
    public long PhieuNhapKhoId { get; set; }
    public PhieuNhapKho PhieuNhapKho { get; set; } = null!;
    public int MaTui { get; set; }
    public TuiXach TuiXach { get; set; } = null!;
    [Range(1, 100000)] public int SoLuong { get; set; }
}
