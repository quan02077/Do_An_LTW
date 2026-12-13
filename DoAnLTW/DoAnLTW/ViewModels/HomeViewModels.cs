namespace DoAnLTW.ViewModels;

public record ProductCardItemViewModel(
    int MaTui,
    string TenTui,
    string TenThuongHieu,
    string TenLoai,
    decimal DonGiaGoc,
    decimal DonGiaHienTai,
    double PhanTramGiam,
    string? HinhAnh,
    int SoLuongTonKho,
    string? Badge = null,
    bool IsBestSeller = false,
    bool IsNew = false)
{
    public string MaHienThi => $"TX{MaTui:D2}";
}

public record BrandItemViewModel(
    int MaThuongHieu,
    string TenThuongHieu,
    int SoLuongSanPham,
    string? MoTa = null,
    string? LogoUrl = null)
{
    public string MaHienThi => $"TH{MaThuongHieu:D2}";
}

public class HomeIndexViewModel
{
    public List<DoAnLTW.Models.DipTang> Occasions { get; set; } = new();
    public List<ProductCardItemViewModel> HotProducts { get; set; } = new();
    public List<BrandItemViewModel> Brands { get; set; } = new();
}
