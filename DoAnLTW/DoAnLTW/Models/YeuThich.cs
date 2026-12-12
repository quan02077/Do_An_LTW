namespace DoAnLTW.Models;

public class YeuThich
{
    public int maKH { get; set; }
    public KhachHang? KhachHang { get; set; }
    public int maTui { get; set; }
    public TuiXach? TuiXach { get; set; }
    public DateTime ngayThem { get; set; } = VietnamTime.Now;
}
