using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DoAnLTW.Models;

public class PhiVanChuyenKhuVuc
{
    [Key]
    public int Id { get; set; }

    [Required]
    [StringLength(40)]
    public string MaKhuVuc { get; set; } = string.Empty;

    [Required]
    [StringLength(120)]
    public string TenKhuVuc { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string TinhThanh { get; set; } = string.Empty;

    [StringLength(100)]
    public string? QuanHuyen { get; set; }

    [Column(TypeName = "decimal(15,2)")]
    public decimal PhiShip { get; set; }

    [Column(TypeName = "decimal(15,2)")]
    public decimal? NguongMienPhi { get; set; }

    [Required]
    [StringLength(60)]
    public string ThoiGianGiaoDuKien { get; set; } = "1 – 2 ngày";

    public bool HoatDong { get; set; } = true;

    public int ThuTu { get; set; }
}
