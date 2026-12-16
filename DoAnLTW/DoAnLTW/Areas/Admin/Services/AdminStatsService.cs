using System.Globalization;
using System.Text;
using DoAnLTW.Areas.Admin.ViewModels;
using DoAnLTW.Constants;
using DoAnLTW.Data;
using DoAnLTW.Infrastructure;
using DoAnLTW.Models;
using DoAnLTW.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace DoAnLTW.Areas.Admin.Services;

public interface IAdminStatsService
{
    Task<AdminStatsViewModel> GetStatsAsync(int days, CancellationToken ct = default);
    Task<byte[]> ExportRevenueCsvAsync(DateTime from, DateTime to, CancellationToken ct = default);
}

public class AdminStatsService(
    DbContext_TuiXach db,
    TimeProvider? timeProvider = null,
    IOptions<StoreSettings>? storeSettings = null) : IAdminStatsService
{
    // Thống kê và CSV cùng tính đơn hoàn tất. Đơn chuyển khoản phải được xác nhận thanh toán.
    private IQueryable<DonHang> RevenueOrders => db.DonHangs.AsNoTracking()
        .Where(d => d.trangThai == OrderStatus.HoanTat &&
            (d.phuongThucThanhToan != PaymentMethod.ChuyenKhoan ||
             d.trangThaiThanhToan == PaymentStatus.DaThanhToan));

    public async Task<AdminStatsViewModel> GetStatsAsync(int days, CancellationToken ct = default)
    {
        days = days is 7 or 30 or 90 ? days : 30;
        var today = VietnamTime.GetNow(timeProvider).Date;
        var tomorrow = today.AddDays(1);
        var start = tomorrow.AddDays(-days);
        var monthStart = new DateTime(today.Year, today.Month, 1);
        var nextMonth = monthStart.AddMonths(1);
        var firstMonth = monthStart.AddMonths(-11);

        // 1. Số đơn và trạng thái tính trên toàn hệ thống, không phụ thuộc bộ lọc ngày.
        var orders = await db.DonHangs.AsNoTracking()
            .GroupBy(_ => 1)
            .Select(g => new
            {
                Total = g.Count(),
                Today = g.Count(d => d.ngayDat >= today && d.ngayDat < tomorrow),
                Month = g.Count(d => d.ngayDat >= monthStart && d.ngayDat < nextMonth),
                Pending = g.Count(d => d.trangThai == OrderStatus.ChoDuyet),
                Shipping = g.Count(d => d.trangThai == OrderStatus.DangGiao),
                Completed = g.Count(d => d.trangThai == OrderStatus.HoanTat),
                Cancelled = g.Count(d => d.trangThai == OrderStatus.DaHuy)
            })
            .SingleOrDefaultAsync(ct);

        // 2. Tổng hợp trong SQL, sau đó bổ sung các ngày và tháng không có doanh thu.
        var dailyRevenue = await RevenueOrders
            .Where(d => d.ngayDat >= start && d.ngayDat < tomorrow)
            .GroupBy(d => d.ngayDat.Date)
            .Select(g => new { Date = g.Key, Revenue = g.Sum(d => d.tongTien) })
            .ToDictionaryAsync(x => x.Date, x => x.Revenue, ct);

        var monthlyRevenue = await RevenueOrders
            .Where(d => d.ngayDat >= firstMonth && d.ngayDat < nextMonth)
            .GroupBy(d => new { d.ngayDat.Year, d.ngayDat.Month })
            .Select(g => new { g.Key.Year, g.Key.Month, Revenue = g.Sum(d => d.tongTien) })
            .ToDictionaryAsync(x => new DateTime(x.Year, x.Month, 1), x => x.Revenue, ct);

        // 3. Xếp hạng sản phẩm theo số lượng đặt trên tất cả đơn chưa hủy.
        var topProducts = await db.ChiTietDonHangs.AsNoTracking()
            .Where(d => d.DonHang != null && d.DonHang.trangThai != OrderStatus.DaHuy)
            .GroupBy(d => new { d.maTui, d.TuiXach!.tenTui })
            .Select(g => new SanPhamThongKeViewModel
            {
                MaTui = g.Key.maTui,
                TenTui = g.Key.tenTui ?? "Sản phẩm",
                SoLuong = g.Sum(d => d.soLuong)
            })
            .OrderByDescending(p => p.SoLuong)
            .ThenBy(p => p.MaTui)
            .Take(5)
            .ToListAsync(ct);

        var topCustomers = await RevenueOrders
            .GroupBy(d => new { d.maKH, d.KhachHang!.hoTen })
            .Select(g => new KhachHangThongKeViewModel
            {
                MaKH = g.Key.maKH,
                HoTen = g.Key.hoTen ?? "Khách hàng",
                TongChiTieu = g.Sum(d => d.tongTien)
            })
            .OrderByDescending(k => k.TongChiTieu)
            .ThenBy(k => k.MaKH)
            .Take(5)
            .ToListAsync(ct);

        // 4. Đếm toàn bộ sản phẩm, chỉ hiển thị 10 sản phẩm còn ít nhất.
        var threshold = (storeSettings?.Value ?? new StoreSettings()).LowStockThreshold;
        var stock = await db.TuiXachs.AsNoTracking()
            .GroupBy(_ => 1)
            .Select(g => new
            {
                Low = g.Count(p => p.soLuong > 0 && p.soLuong <= threshold),
                Empty = g.Count(p => p.soLuong <= 0)
            })
            .SingleOrDefaultAsync(ct);

        var lowStock = await db.TuiXachs.AsNoTracking()
            .Where(p => p.soLuong > 0 && p.soLuong <= threshold)
            .OrderBy(p => p.soLuong)
            .ThenBy(p => p.maTui)
            .Take(10)
            .Select(p => new SanPhamThongKeViewModel
            {
                MaTui = p.maTui,
                TenTui = p.tenTui,
                SoLuong = p.soLuong
            })
            .ToListAsync(ct);

        var model = new AdminStatsViewModel
        {
            TongDonHang = orders?.Total ?? 0,
            TongDoanhThu = await RevenueOrders.SumAsync(d => d.tongTien, ct),
            DonHomNay = orders?.Today ?? 0,
            DonThangNay = orders?.Month ?? 0,
            TongKhachHang = await db.KhachHangs.CountAsync(ct),
            DonChoDuyet = orders?.Pending ?? 0,
            DonDangGiao = orders?.Shipping ?? 0,
            DonHoanTat = orders?.Completed ?? 0,
            DonDaHuy = orders?.Cancelled ?? 0,
            SoNgay = days,
            SanPhamDatNhieu = topProducts,
            KhachHangChiTieuNhieu = topCustomers,
            SoSanPhamSapHet = stock?.Low ?? 0,
            SoSanPhamHetHang = stock?.Empty ?? 0,
            SanPhamSapHet = lowStock
        };

        for (var date = start; date < tomorrow; date = date.AddDays(1))
        {
            model.DoanhThuTheoNgay.Add(new DoanhThuViewModel
            {
                Ngay = date,
                DoanhThu = dailyRevenue.GetValueOrDefault(date)
            });
        }

        for (var month = firstMonth; month < nextMonth; month = month.AddMonths(1))
        {
            model.DoanhThuTheoThang.Add(new DoanhThuViewModel
            {
                Ngay = month,
                DoanhThu = monthlyRevenue.GetValueOrDefault(month)
            });
        }

        return model;
    }

    public async Task<byte[]> ExportRevenueCsvAsync(DateTime from, DateTime to, CancellationToken ct = default)
    {
        if (from > to || (to - from).TotalDays > 366)
            throw new ArgumentOutOfRangeException(nameof(from));

        var end = to.Date.AddDays(1);
        var rows = await RevenueOrders
            .Where(d => d.ngayDat >= from.Date && d.ngayDat < end)
            .OrderBy(d => d.ngayDat)
            .ThenBy(d => d.maDH)
            .Select(d => new
            {
                d.maDH,
                d.ngayDat,
                d.tongTien,
                Name = d.KhachHang != null ? d.KhachHang.hoTen : "Khách hàng"
            })
            .ToListAsync(ct);

        var csv = new StringBuilder("Mã đơn,Ngày đặt,Khách hàng,Doanh thu\r\n");
        foreach (var row in rows)
        {
            csv.Append(CsvCell.Escape($"DH{row.maDH:D2}")).Append(',')
                .Append(CsvCell.Escape(row.ngayDat.ToString("dd/MM/yyyy"))).Append(',')
                .Append(CsvCell.Escape(row.Name)).Append(',')
                .Append(row.tongTien.ToString(CultureInfo.InvariantCulture)).Append("\r\n");
        }

        // Thêm BOM để Excel nhận đúng dấu tiếng Việt.
        var utf8 = new UTF8Encoding(true);
        return utf8.GetPreamble().Concat(utf8.GetBytes(csv.ToString())).ToArray();
    }
}
