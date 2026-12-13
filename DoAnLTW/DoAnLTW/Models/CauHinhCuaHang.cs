using System.ComponentModel.DataAnnotations;

namespace DoAnLTW.Models;

public class CauHinhCuaHang
{
    [Key]
    [StringLength(64)]
    public string Khoa { get; set; } = string.Empty;

    [Required]
    [StringLength(500)]
    public string GiaTri { get; set; } = string.Empty;

    [Required]
    [StringLength(20)]
    public string KieuDuLieu { get; set; } = "string";

    [StringLength(200)]
    public string? MoTa { get; set; }

    public DateTime CapNhatLuc { get; set; } = VietnamTime.Now;

    public int? CapNhatBoi { get; set; }
    public TaiKhoan? NguoiCapNhat { get; set; }
}

public class NhatKyCauHinh
{
    [Key]
    public int Id { get; set; }

    [Required]
    [StringLength(64)]
    public string Khoa { get; set; } = string.Empty;

    [StringLength(500)]
    public string? GiaTriCu { get; set; }

    [StringLength(500)]
    public string? GiaTriMoi { get; set; }

    public int? NguoiSuaId { get; set; }
    public TaiKhoan? NguoiSua { get; set; }

    [Required]
    [StringLength(100)]
    public string NguoiSuaTen { get; set; } = string.Empty;

    public DateTime SuaLuc { get; set; } = VietnamTime.Now;
}
