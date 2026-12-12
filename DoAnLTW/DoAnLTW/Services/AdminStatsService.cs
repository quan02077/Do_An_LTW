using System.Text;
using DoAnLTW.Data;
using DoAnLTW.Constants;
using DoAnLTW.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace DoAnLTW.Services;

public interface IAdminStatsService
{
    Task<AdminStatsViewModel> GetAsync(int days, CancellationToken ct = default);
    Task<byte[]> ExportRevenueCsvAsync(DateTime from, DateTime to, CancellationToken ct = default);
}

public class AdminStatsService(DbContext_TuiXach db, TimeProvider? timeProvider = null) : IAdminStatsService
{
    private DateTime Now => VietnamTime.GetNow(timeProvider);
    private static bool Eligible(Models.DonHang order) => order.trangThai == OrderStatus.HoanTat &&
        (order.phuongThucThanhToan != PaymentMethod.ChuyenKhoan || order.trangThaiThanhToan == PaymentStatus.DaThanhToan);

    public async Task<AdminStatsViewModel> GetAsync(int days, CancellationToken ct = default)
    {
        days = days is 7 or 30 or 90 ? days : 30;
        var today = Now.Date;
        var start = today.AddDays(1 - days);
        var monthStart = new DateTime(today.Year, today.Month, 1);
        var yearStart = monthStart.AddMonths(-11);
        var orders = await db.DonHangs.AsNoTracking()
            .Select(d => new { d.maDH, d.maKH, d.ngayDat, d.trangThai, d.trangThaiThanhToan, d.phuongThucThanhToan, d.tongTien,
                Customer = d.KhachHang != null ? d.KhachHang.hoTen : "Khách hàng" })
            .ToListAsync(ct);
        var products = await db.TuiXachs.AsNoTracking().Select(p => new { p.maTui, p.tenTui, p.soLuong }).ToListAsync(ct);
        var details = await db.ChiTietDonHangs.AsNoTracking().Select(d => new { d.maDH, d.maTui, d.soLuong }).ToListAsync(ct);
        var model = new AdminStatsViewModel
        {
            Days = days,
            OrdersToday = orders.Count(d => d.ngayDat >= today && d.ngayDat < today.AddDays(1)),
            OrdersThisMonth = orders.Count(d => d.ngayDat >= monthStart && d.ngayDat < monthStart.AddMonths(1)),
            Pending = orders.Count(d => d.trangThai == OrderStatus.ChoDuyet),
            Shipping = orders.Count(d => d.trangThai == OrderStatus.DangGiao),
            Completed = orders.Count(d => d.trangThai == OrderStatus.HoanTat),
            Cancelled = orders.Count(d => d.trangThai == OrderStatus.DaHuy),
            CustomerCount = await db.KhachHangs.AsNoTracking().CountAsync(ct),
            LowStockCount = products.Count(p => p.soLuong > 0 && p.soLuong <= 5),
            OutOfStockCount = products.Count(p => p.soLuong <= 0),
            LowStockProducts = products.Where(p => p.soLuong > 0 && p.soLuong <= 5).OrderBy(p => p.soLuong)
                .ThenBy(p => p.maTui).Take(10).Select(p => new LowStockProduct(p.maTui, p.tenTui, p.soLuong)).ToList()
        };
        var paid = orders.Where(d => d.trangThai == OrderStatus.HoanTat &&
            (d.phuongThucThanhToan != PaymentMethod.ChuyenKhoan || d.trangThaiThanhToan == PaymentStatus.DaThanhToan)).ToList();
        model.TotalRevenue = paid.Sum(d => d.tongTien);
        model.DailyRevenue = Enumerable.Range(0, days).Select(i => start.AddDays(i))
            .Select(date => new RevenuePoint(date, paid.Where(d => d.ngayDat.Date == date).Sum(d => d.tongTien))).ToList();
        model.MonthlyRevenue = Enumerable.Range(0, 12).Select(i => yearStart.AddMonths(i))
            .Select(date => new RevenuePoint(date, paid.Where(d => d.ngayDat.Year == date.Year && d.ngayDat.Month == date.Month).Sum(d => d.tongTien))).ToList();
        var validOrderIds = orders.Where(d => d.trangThai != OrderStatus.DaHuy).Select(d => d.maDH).ToHashSet();
        var productNames = products.ToDictionary(p => p.maTui, p => p.tenTui);
        model.TopProducts = details.Where(d => validOrderIds.Contains(d.maDH)).GroupBy(d => d.maTui)
            .Select(g => new RankedProduct(g.Key, productNames.GetValueOrDefault(g.Key, "Sản phẩm"), g.Sum(d => d.soLuong)))
            .OrderByDescending(p => p.Quantity).ThenBy(p => p.Id).Take(5).ToList();
        model.TopCustomers = paid.GroupBy(d => new { d.maKH, d.Customer })
            .Select(g => new RankedCustomer(g.Key.maKH, g.Key.Customer, g.Sum(d => d.tongTien)))
            .OrderByDescending(c => c.Spending).ThenBy(c => c.Id).Take(5).ToList();
        return model;
    }

    public async Task<byte[]> ExportRevenueCsvAsync(DateTime from, DateTime to, CancellationToken ct = default)
    {
        if (from > to || (to - from).TotalDays > 366) throw new ArgumentOutOfRangeException(nameof(from));
        var end = to.Date.AddDays(1);
        var rows = await db.DonHangs.AsNoTracking().Where(d => d.ngayDat >= from.Date && d.ngayDat < end &&
            d.trangThai == OrderStatus.HoanTat &&
            (d.phuongThucThanhToan != PaymentMethod.ChuyenKhoan || d.trangThaiThanhToan == PaymentStatus.DaThanhToan))
            .Select(d => new { d.maDH, d.ngayDat, d.tongTien, Name = d.KhachHang != null ? d.KhachHang.hoTen : "Khách hàng" })
            .OrderBy(d => d.ngayDat).ThenBy(d => d.maDH).ToListAsync(ct);
        static string Cell(string value)
        {
            if (value.Length > 0 && "=+-@".Contains(value[0])) value = "'" + value;
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }
        var csv = new StringBuilder("Mã đơn,Ngày đặt,Khách hàng,Doanh thu\r\n");
        foreach (var row in rows)
            csv.Append(Cell($"DH{row.maDH:D2}")).Append(',').Append(Cell(row.ngayDat.ToString("dd/MM/yyyy"))).Append(',')
                .Append(Cell(row.Name)).Append(',').Append(row.tongTien.ToString(System.Globalization.CultureInfo.InvariantCulture)).Append("\r\n");
        return new UTF8Encoding(true).GetBytes(csv.ToString());
    }
}
