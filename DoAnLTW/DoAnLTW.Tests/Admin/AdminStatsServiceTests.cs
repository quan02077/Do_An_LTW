using System.Text;
using DoAnLTW.Areas.Admin.Controllers;
using DoAnLTW.Areas.Admin.Services;
using DoAnLTW.Areas.Admin.ViewModels;
using DoAnLTW.Constants;
using DoAnLTW.Models;
using DoAnLTW.Services;
using DoAnLTW.Tests.TestHelpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Xunit;

namespace DoAnLTW.Tests.Admin;

public class AdminStatsServiceTests
{
    [Fact]
    public void DashboardInheritsBackOfficeAuthorization()
    {
        var attribute = (AuthorizeAttribute?)Attribute.GetCustomAttribute(typeof(HomeController), typeof(AuthorizeAttribute), true);
        Assert.NotNull(attribute);
        Assert.Equal(Roles.BackOffice, attribute.Roles);
    }

    [Fact]
    public async Task EmptyData_ReturnsZeroAndDailyBuckets()
    {
        using var db = TestDbContextFactory.Create();
        var stats = await new AdminStatsService(db).GetAsync(7);
        Assert.Equal(0, stats.TotalRevenue);
        Assert.Equal(7, stats.DailyRevenue.Count);
        Assert.Empty(stats.TopProducts);
    }

    [Fact]
    public async Task RevenueRequiresCompletedPaidTransfer_AndIncludesMidnight()
    {
        using var db = TestDbContextFactory.Create();
        var today = VietnamDate();
        db.KhachHangs.Add(new KhachHang { maKH = 1, hoTen = "Khách" });
        db.DonHangs.AddRange(
            Order(1, today, OrderStatus.HoanTat, PaymentMethod.COD, PaymentStatus.DaThanhToan, 100),
            Order(2, today, OrderStatus.HoanTat, PaymentMethod.ChuyenKhoan, PaymentStatus.ChuaThanhToan, 200),
            Order(3, today, OrderStatus.HoanTat, PaymentMethod.ChuyenKhoan, PaymentStatus.DaThanhToan, 300),
            Order(4, today, OrderStatus.DaHuy, PaymentMethod.COD, PaymentStatus.DaThanhToan, 400));
        await db.SaveChangesAsync();
        var stats = await new AdminStatsService(db).GetAsync(7);
        Assert.Equal(400, stats.TotalRevenue);
        Assert.Equal(400, stats.DailyRevenue.Single(x => x.Date == today).Revenue);
        Assert.Equal(1, stats.Cancelled);
    }

    [Fact]
    public async Task TopProductsAndLowStock_UseCorrectOrderAndThreshold()
    {
        using var db = TestDbContextFactory.Create();
        var today = VietnamDate();
        db.KhachHangs.Add(new KhachHang { maKH = 1, hoTen = "Khách" });
        db.TuiXachs.AddRange(new TuiXach { maTui = 1, tenTui = "Một", soLuong = 5 },
            new TuiXach { maTui = 2, tenTui = "Hai", soLuong = 6 },
            new TuiXach { maTui = 3, tenTui = "Ba", soLuong = 0 });
        db.DonHangs.AddRange(Order(1, today, OrderStatus.HoanTat, PaymentMethod.COD, PaymentStatus.DaThanhToan, 100),
            Order(2, today, OrderStatus.DaHuy, PaymentMethod.COD, PaymentStatus.ChuaThanhToan, 100));
        db.ChiTietDonHangs.AddRange(new ChiTietDonHang { maDH = 1, maTui = 1, soLuong = 2 },
            new ChiTietDonHang { maDH = 1, maTui = 2, soLuong = 4 },
            new ChiTietDonHang { maDH = 2, maTui = 1, soLuong = 100 });
        await db.SaveChangesAsync();
        var stats = await new AdminStatsService(db).GetAsync(30);
        Assert.Equal(2, stats.TopProducts[0].Id);
        Assert.Equal(4, stats.TopProducts[0].Quantity);
        Assert.Equal(1, stats.LowStockCount);
        Assert.Equal(1, stats.OutOfStockCount);
    }

    [Theory]
    [InlineData("=HYPERLINK(\"x\")")]
    [InlineData("+SUM(1,1)")]
    [InlineData("-1+2")]
    [InlineData("@SUM(1,1)")]
    [InlineData("\t=SUM(1,1)")]
    [InlineData("\r@SUM(1,1)")]
    [InlineData("  =SUM(1,1)")]
    [InlineData("  \tKhách")]
    [InlineData("  \rKhách")]
    [InlineData("\tKhách")]
    public async Task CsvEscapesFormulaInCustomerName(string dangerous)
    {
        using var db = TestDbContextFactory.Create();
        var today = VietnamDate();
        db.KhachHangs.Add(new KhachHang { maKH = 1, hoTen = dangerous });
        db.DonHangs.Add(Order(1, today, OrderStatus.HoanTat, PaymentMethod.COD, PaymentStatus.DaThanhToan, 10));
        await db.SaveChangesAsync();
        var csv = Encoding.UTF8.GetString(await new AdminStatsService(db).ExportRevenueCsvAsync(today, today));
        Assert.Contains(",\"'" + dangerous.Replace("\"", "\"\""), csv);
    }

    [Theory]
    [InlineData("Nguyễn Văn A")]
    [InlineData("  Nguyễn Văn A")]
    public async Task CsvDoesNotEscapeSafeCustomerName(string safe)
    {
        using var db = TestDbContextFactory.Create();
        var today = VietnamDate();
        db.KhachHangs.Add(new KhachHang { maKH = 1, hoTen = safe });
        db.DonHangs.Add(Order(1, today, OrderStatus.HoanTat, PaymentMethod.COD, PaymentStatus.DaThanhToan, 10));
        await db.SaveChangesAsync();
        var csv = Encoding.UTF8.GetString(await new AdminStatsService(db).ExportRevenueCsvAsync(today, today));
        Assert.Contains(",\"" + safe + "\"", csv);
        Assert.DoesNotContain(",\"'" + safe + "\"", csv);
    }

    [Fact]
    public async Task RevenueCsvStartsWithUtf8Bom_AndKeepsCsvInjectionGuard()
    {
        using var db = TestDbContextFactory.Create();
        var today = VietnamDate();
        db.KhachHangs.Add(new KhachHang { maKH = 1, hoTen = "=HYPERLINK(\"x\")" });
        db.DonHangs.Add(Order(1, today, OrderStatus.HoanTat, PaymentMethod.COD, PaymentStatus.DaThanhToan, 10));
        await db.SaveChangesAsync();
        var bytes = await new AdminStatsService(db).ExportRevenueCsvAsync(today, today);
        Assert.Equal(new byte[] { 0xEF, 0xBB, 0xBF }, bytes.Take(3).ToArray());
        var text = new UTF8Encoding(false).GetString(bytes, 3, bytes.Length - 3);
        Assert.StartsWith("Mã đơn,Ngày đặt", text);
        Assert.Contains(",\"'=HYPERLINK", text);
    }

    [Fact]
    public void FavoriteButton_UsesAccessibleColorsInAllStates()
    {
        static double Lum(string hex)
        {
            double C(int i) { var v = Convert.ToInt32(hex.Substring(i, 2), 16) / 255.0; return v <= 0.03928 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4); }
            return 0.2126 * C(0) + 0.7152 * C(2) + 0.0722 * C(4);
        }
        static double Ratio(string a, string b) { var x = Lum(a); var y = Lum(b); return (Math.Max(x, y) + 0.05) / (Math.Min(x, y) + 0.05); }
        Assert.True(Ratio("a71d2a", "ffffff") >= 4.5);  // thường
        Assert.True(Ratio("ffffff", "a71d2a") >= 4.5);  // hover / đã thích
        Assert.True(Ratio("ffffff", "8c1722") >= 4.5);  // nhấn
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "DoAnLTW", "DoAnLTW", "DoAnLTW.csproj"))) dir = dir.Parent;
        var root = Path.Combine(dir!.FullName, "DoAnLTW", "DoAnLTW");
        var css = File.ReadAllText(Path.Combine(root, "wwwroot", "css", "site.css"));
        var view = File.ReadAllText(Path.Combine(root, "Views", "Catalog", "Detail.cshtml"));
        Assert.Contains(".btn-favorite", css);
        Assert.Contains("#a71d2a", css);
        Assert.Contains("btn-favorite", view);
    }

    [Fact]
    public async Task VietnamTimeUsedAtUtcYearAndDayBoundary()
    {
        // 2026-12-31 18:00 UTC = 2027-01-01 01:00 giờ Việt Nam (UTC+7).
        var clock = new FixedTimeProvider(new DateTimeOffset(2026, 12, 31, 18, 0, 0, TimeSpan.Zero));
        using var db = TestDbContextFactory.Create();
        var dashboard = await new AdminDashboardService(db, clock).GetStatsAsync(null);
        Assert.Equal(2027, dashboard.NamDuocChon);

        var promoService = new Mock<IPromotionService>();
        var holidayService = new Mock<IVietnamHolidayService>();
        var controller = new PromotionController(promoService.Object, holidayService.Object, clock);
        var result = Assert.IsType<ViewResult>(await controller.Add(CancellationToken.None));
        var form = Assert.IsType<PromotionFormViewModel>(result.Model);
        Assert.Equal(new DateTime(2027, 1, 1), form.NgayBatDau);
        Assert.Equal(new DateTime(2027, 2, 1), form.NgayKetThuc);

        var stats = await new AdminStatsService(db, clock).GetAsync(7);
        Assert.Equal(new DateTime(2027, 1, 1), stats.DailyRevenue.Last().Date);
    }

    [Fact]
    public async Task AggregationsMatchStatusesTopProductsAndTopCustomers()
    {
        var clock = new FixedTimeProvider(new DateTimeOffset(2026, 12, 13, 3, 0, 0, TimeSpan.Zero)); // 2026-12-13 10:00 VN
        var today = new DateTime(2026, 12, 13);
        using var db = TestDbContextFactory.Create();
        db.KhachHangs.AddRange(
            new KhachHang { maKH = 1, hoTen = "An" },
            new KhachHang { maKH = 2, hoTen = "Bình" });
        db.TuiXachs.AddRange(
            new TuiXach { maTui = 1, tenTui = "Túi A", soLuong = 3 },
            new TuiXach { maTui = 2, tenTui = "Túi B", soLuong = 0 },
            new TuiXach { maTui = 3, tenTui = "Túi C", soLuong = 10 });
        db.DonHangs.AddRange(
            new DonHang { maDH = 1, maKH = 1, ngayDat = today.AddHours(9), trangThai = OrderStatus.HoanTat, phuongThucThanhToan = PaymentMethod.COD, trangThaiThanhToan = PaymentStatus.DaThanhToan, tongTien = 500, diaChiNhan = "A", tenNguoiNhan = "An", sdtNguoiNhan = "0900000001" },
            new DonHang { maDH = 2, maKH = 2, ngayDat = today.AddDays(-2), trangThai = OrderStatus.HoanTat, phuongThucThanhToan = PaymentMethod.ChuyenKhoan, trangThaiThanhToan = PaymentStatus.DaThanhToan, tongTien = 800, diaChiNhan = "B", tenNguoiNhan = "Bình", sdtNguoiNhan = "0900000002" },
            new DonHang { maDH = 3, maKH = 1, ngayDat = today.AddDays(-1), trangThai = OrderStatus.HoanTat, phuongThucThanhToan = PaymentMethod.ChuyenKhoan, trangThaiThanhToan = PaymentStatus.ChuaThanhToan, tongTien = 999, diaChiNhan = "A", tenNguoiNhan = "An", sdtNguoiNhan = "0900000001" },
            new DonHang { maDH = 4, maKH = 1, ngayDat = today.AddHours(8), trangThai = OrderStatus.ChoDuyet, phuongThucThanhToan = PaymentMethod.COD, trangThaiThanhToan = PaymentStatus.ChuaThanhToan, tongTien = 300, diaChiNhan = "A", tenNguoiNhan = "An", sdtNguoiNhan = "0900000001" },
            new DonHang { maDH = 5, maKH = 2, ngayDat = today.AddMonths(-1), trangThai = OrderStatus.DangGiao, phuongThucThanhToan = PaymentMethod.COD, trangThaiThanhToan = PaymentStatus.ChuaThanhToan, tongTien = 200, diaChiNhan = "B", tenNguoiNhan = "Bình", sdtNguoiNhan = "0900000002" },
            new DonHang { maDH = 6, maKH = 1, ngayDat = today.AddDays(-3), trangThai = OrderStatus.DaHuy, phuongThucThanhToan = PaymentMethod.COD, trangThaiThanhToan = PaymentStatus.ChuaThanhToan, tongTien = 400, diaChiNhan = "A", tenNguoiNhan = "An", sdtNguoiNhan = "0900000001" });
        db.ChiTietDonHangs.AddRange(
            new ChiTietDonHang { maDH = 1, maTui = 1, soLuong = 2 },
            new ChiTietDonHang { maDH = 4, maTui = 1, soLuong = 3 }, // Chờ duyệt vẫn tính trong TopProducts (đơn không hủy)
            new ChiTietDonHang { maDH = 5, maTui = 3, soLuong = 4 }, // Đang giao vẫn tính trong TopProducts
            new ChiTietDonHang { maDH = 6, maTui = 2, soLuong = 99 }); // Đã hủy bị loại khỏi TopProducts
        await db.SaveChangesAsync();

        var stats = await new AdminStatsService(db, clock).GetAsync(7);
        Assert.Equal(1300m, stats.TotalRevenue);
        Assert.Equal(2, stats.OrdersToday);
        Assert.Equal(5, stats.OrdersThisMonth);
        Assert.Equal(1, stats.Pending);
        Assert.Equal(1, stats.Shipping);
        Assert.Equal(3, stats.Completed);
        Assert.Equal(1, stats.Cancelled);
        Assert.Equal(2, stats.CustomerCount);
        Assert.Equal(1, stats.LowStockCount);
        Assert.Equal(1, stats.OutOfStockCount);
        Assert.Equal(500m, stats.DailyRevenue.Single(x => x.Date == today).Revenue);
        Assert.Equal(800m, stats.DailyRevenue.Single(x => x.Date == today.AddDays(-2)).Revenue);
        Assert.Equal(1300m, stats.MonthlyRevenue.Single(x => x.Date == new DateTime(2026, 12, 1)).Revenue);
        Assert.Equal(2, stats.TopProducts.Count);
        Assert.Equal((1, "Túi A", 5), (stats.TopProducts[0].Id, stats.TopProducts[0].Name, stats.TopProducts[0].Quantity));
        Assert.Equal((3, "Túi C", 4), (stats.TopProducts[1].Id, stats.TopProducts[1].Name, stats.TopProducts[1].Quantity));
        Assert.Equal(2, stats.TopCustomers.Count);
        Assert.Equal((2, "Bình", 800m), (stats.TopCustomers[0].Id, stats.TopCustomers[0].Name, stats.TopCustomers[0].Spending));
        Assert.Equal((1, "An", 500m), (stats.TopCustomers[1].Id, stats.TopCustomers[1].Name, stats.TopCustomers[1].Spending));
    }

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }

    private static DateTime VietnamDate() => TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time")).Date;
    private static DonHang Order(int id, DateTime date, string status, string method, string payment, decimal amount) => new()
    {
        maDH = id, maKH = 1, ngayDat = date, trangThai = status, phuongThucThanhToan = method,
        trangThaiThanhToan = payment, tongTien = amount, diaChiNhan = "A", tenNguoiNhan = "A", sdtNguoiNhan = "0900000000"
    };
}
