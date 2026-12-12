using System.ComponentModel.DataAnnotations;

namespace DoAnLTW.Models;

public class DanhGia
{
    [Key] public int maDG { get; set; }
    public int maTui { get; set; }
    public TuiXach? TuiXach { get; set; }
    public int maKH { get; set; }
    public KhachHang? KhachHang { get; set; }
    [Range(1, 5)] public int soSao { get; set; }
    [StringLength(1000)] public string? noiDung { get; set; }
    public DateTime ngayTao { get; set; } = VietnamTime.Now;
}
