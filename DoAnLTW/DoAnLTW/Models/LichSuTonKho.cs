using System.ComponentModel.DataAnnotations;

namespace DoAnLTW.Models;

public class LichSuTonKho
{
    [Key] public long Id { get; set; }
    public int MaTui { get; set; }
    public TuiXach TuiXach { get; set; } = null!;
    [Required, StringLength(30)] public string Loai { get; set; } = string.Empty;
    public int SoLuongThayDoi { get; set; }
    public int TonSau { get; set; }
    public int? MaDH { get; set; }
    public DonHang? DonHang { get; set; }
    [StringLength(80)] public string? ThamChieu { get; set; }
    public int? NguoiThucHienId { get; set; }
    public TaiKhoan? NguoiThucHien { get; set; }
    public DateTime TaoLuc { get; set; } = DateTime.UtcNow;
}
