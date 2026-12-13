using System.ComponentModel.DataAnnotations;

namespace DoAnLTW.Models;

public class SerialTui
{
    [Key] public long Id { get; set; }
    [Required, StringLength(32)] public string MaSerial { get; set; } = string.Empty;
    public int MaTui { get; set; }
    public TuiXach TuiXach { get; set; } = null!;
    public int MaDH { get; set; }
    public DonHang DonHang { get; set; } = null!;
    public int ThuTu { get; set; }
    public DateTime NgayBan { get; set; }
    public DateTime HanBaoHanh { get; set; }
}
