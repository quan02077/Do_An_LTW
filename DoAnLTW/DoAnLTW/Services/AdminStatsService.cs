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

    public async Task<AdminStatsViewModel> GetAsync(int days, CancellationToken ct = default)
    {
        days = days is 7 or 30 or 90 ? days : 30;
        var today = Now.Date;
        var tomorrow = today.AddDays(1);
        var start = today.AddDays(1 - days);
        var monthStart = new DateTime(today.Year, today.Month, 1);
        var nextMonthStart = monthStart.AddMonths(1);
        var yearStart = monthStart.AddMonths(-11);
        var paidOrders = db.DonHangs.AsNoTracking().Where(d => d.trangThai == OrderStatus.HoanTat &&
            (d.phuongThucThanhToan != PaymentMethod.ChuyenKhoan || d.trangThaiThanhToan == PaymentStatus.DaThanhToan));
        var rawThreshold = await db.CauHinhCuaHangs.AsNoTracking().Where(x => x.Khoa == StoreSettingKeys.LowStockThreshold)
            .Select(x => x.GiaTri).FirstOrDefaultAsync(ct);
        var lowThreshold = int.TryParse(rawThreshold, out var configuredThreshold) && configuredThreshold is >= 1 and <= 1000
            ? configuredThreshold : 5;
        var summary = await db.DonHangs.AsNoTracking().GroupBy(_ => 1).Select(g => new
        {
            Revenue = g.Sum(d => d.trangThai == OrderStatus.HoanTat &&
                (d.phuongThucThanhToan != PaymentMethod.ChuyenKhoan || d.trangThaiThanhToan == PaymentStatus.DaThanhToan)
                ? (decimal?)d.tongTien : 0m) ?? 0m,
            Today = g.Sum(d => d.ngayDat >= today && d.ngayDat < tomorrow ? 1 : 0),
            Month = g.Sum(d => d.ngayDat >= monthStart && d.ngayDat < nextMonthStart ? 1 : 0),
            Pending = g.Sum(d => d.trangThai == OrderStatus.ChoDuyet ? 1 : 0),
            Shipping = g.Sum(d => d.trangThai == OrderStatus.DangGiao ? 1 : 0),
            Completed = g.Sum(d => d.trangThai == OrderStatus.HoanTat ? 1 : 0),
            Cancelled = g.Sum(d => d.trangThai == OrderStatus.DaHuy ? 1 : 0)
        }).FirstOrDefaultAsync(ct);
        var stock = await db.TuiXachs.AsNoTracking().GroupBy(_ => 1).Select(g => new
        {
            Low = g.Sum(p => p.soLuong > 0 && p.soLuong <= lowThreshold ? 1 : 0),
            Empty = g.Sum(p => p.soLuong <= 0 ? 1 : 0)
        }).FirstOrDefaultAsync(ct);
        var daily = await paidOrders.Where(d => d.ngayDat >= start && d.ngayDat < tomorrow)
            .GroupBy(d => d.ngayDat.Date)
            .Select(g => new { Date = g.Key, Revenue = g.Sum(d => d.tongTien) }).ToListAsync(ct);
        var monthly = await paidOrders.Where(d => d.ngayDat >= yearStart && d.ngayDat < nextMonthStart)
            .GroupBy(d => new { d.ngayDat.Year, d.ngayDat.Month })
            .Select(g => new { g.Key.Year, g.Key.Month, Revenue = g.Sum(d => d.tongTien) }).ToListAsync(ct);
        var lowStock = await db.TuiXachs.AsNoTracking().Where(p => p.soLuong > 0 && p.soLuong <= lowThreshold)
            .OrderBy(p => p.soLuong).ThenBy(p => p.maTui).Take(10)
            .Select(p => new { p.maTui, p.tenTui, p.soLuong }).ToListAsync(ct);
        var model = new AdminStatsViewModel
        {
            Days = days,
            TotalRevenue = summary?.Revenue ?? 0,
            OrdersToday = summary?.Today ?? 0,
            OrdersThisMonth = summary?.Month ?? 0,
            Pending = summary?.Pending ?? 0,
            Shipping = summary?.Shipping ?? 0,
            Completed = summary?.Completed ?? 0,
            Cancelled = summary?.Cancelled ?? 0,
            CustomerCount = await db.KhachHangs.AsNoTracking().CountAsync(ct),
            LowStockCount = stock?.Low ?? 0,
            OutOfStockCount = stock?.Empty ?? 0,
            LowStockProducts = lowStock.Select(p => new LowStockProduct(p.maTui, p.tenTui, p.soLuong)).ToList()
        };
        var dailyByDate = daily.ToDictionary(x => x.Date, x => x.Revenue);
        model.DailyRevenue = Enumerable.Range(0, days).Select(i => start.AddDays(i))
            .Select(date => new RevenuePoint(date, dailyByDate.GetValueOrDefault(date))).ToList();
        var monthlyByDate = monthly.ToDictionary(x => (x.Year, x.Month), x => x.Revenue);
        model.MonthlyRevenue = Enumerable.Range(0, 12).Select(i => yearStart.AddMonths(i))
            .Select(date => new RevenuePoint(date, monthlyByDate.GetValueOrDefault((date.Year, date.Month)))).ToList();
        var topProducts = await db.ChiTietDonHangs.AsNoTracking()
            .Where(d => d.DonHang != null && d.DonHang.trangThai != OrderStatus.DaHuy)
            .GroupBy(d => new { d.maTui, Name = d.TuiXach != null && d.TuiXach.tenTui != null ? d.TuiXach.tenTui : "Sản phẩm" })
            .Select(g => new { g.Key.maTui, g.Key.Name, Quantity = g.Sum(d => d.soLuong) })
            .OrderByDescending(p => p.Quantity).ThenBy(p => p.maTui).Take(5).ToListAsync(ct);
        model.TopProducts = topProducts.Select(p => new RankedProduct(p.maTui, p.Name, p.Quantity)).ToList();
        var topCustomers = await paidOrders
            .GroupBy(d => new { d.maKH, Name = d.KhachHang != null && d.KhachHang.hoTen != null ? d.KhachHang.hoTen : "Khách hàng" })
            .Select(g => new { g.Key.maKH, g.Key.Name, Spending = g.Sum(d => d.tongTien) })
            .OrderByDescending(c => c.Spending).ThenBy(c => c.maKH).Take(5).ToListAsync(ct);
        model.TopCustomers = topCustomers.Select(c => new RankedCustomer(c.maKH, c.Name, c.Spending)).ToList();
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
        static string Cell(string? value)
        {
            value ??= "";
            var trimmedSpaces = value.TrimStart(' ');
            var trimmed = value.TrimStart();
            if (trimmedSpaces.Length > 0 && "=+-@\t\r\n".Contains(trimmedSpaces[0]) ||
                trimmed.Length > 0 && "=+-@".Contains(trimmed[0])) value = "'" + value;
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }
        var csv = new StringBuilder("Mã đơn,Ngày đặt,Khách hàng,Doanh thu\r\n");
        foreach (var row in rows)
            csv.Append(Cell($"DH{row.maDH:D2}")).Append(',').Append(Cell(row.ngayDat.ToString("dd/MM/yyyy"))).Append(',')
                .Append(Cell(row.Name)).Append(',').Append(row.tongTien.ToString(System.Globalization.CultureInfo.InvariantCulture)).Append("\r\n");
        // GetBytes không tự thêm BOM: ghép preamble để Excel nhận đúng UTF-8 (dấu tiếng Việt).
        var utf8 = new UTF8Encoding(true);
        return utf8.GetPreamble().Concat(utf8.GetBytes(csv.ToString())).ToArray();
    }
}
