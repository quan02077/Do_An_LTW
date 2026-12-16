namespace DoAnLTW.Areas.Admin.ViewModels
{
    public class AdminStatsViewModel
    {
        // 1. Tổng quan đơn hàng và khách hàng
        public int TongDonHang { get; set; }
        public decimal TongDoanhThu { get; set; }
        public int DonHomNay { get; set; }
        public int DonThangNay { get; set; }
        public int TongKhachHang { get; set; }

        // 2. Đơn hàng theo trạng thái
        public int DonChoDuyet { get; set; }
        public int DonDangGiao { get; set; }
        public int DonHoanTat { get; set; }
        public int DonDaHuy { get; set; }
        public decimal TyLeHuy => TongDonHang == 0 ? 0 : 100m * DonDaHuy / TongDonHang;

        // 3. Doanh thu theo ngày và 12 tháng gần nhất
        public int SoNgay { get; set; }
        public List<DoanhThuViewModel> DoanhThuTheoNgay { get; set; } = [];
        public List<DoanhThuViewModel> DoanhThuTheoThang { get; set; } = [];

        // 4. Xếp hạng và tồn kho
        public List<SanPhamThongKeViewModel> SanPhamDatNhieu { get; set; } = [];
        public List<KhachHangThongKeViewModel> KhachHangChiTieuNhieu { get; set; } = [];
        public int SoSanPhamSapHet { get; set; }
        public int SoSanPhamHetHang { get; set; }
        public List<SanPhamThongKeViewModel> SanPhamSapHet { get; set; } = [];
    }

    public class DoanhThuViewModel
    {
        public DateTime Ngay { get; set; }
        public decimal DoanhThu { get; set; }
    }

    public class SanPhamThongKeViewModel
    {
        public int MaTui { get; set; }
        public string TenTui { get; set; } = string.Empty;
        public int SoLuong { get; set; }
    }

    public class KhachHangThongKeViewModel
    {
        public int MaKH { get; set; }
        public string HoTen { get; set; } = string.Empty;
        public decimal TongChiTieu { get; set; }
    }
}
