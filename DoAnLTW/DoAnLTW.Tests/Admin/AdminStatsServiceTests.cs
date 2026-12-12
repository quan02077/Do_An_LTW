using System.Text;
using DoAnLTW.Constants;
using DoAnLTW.Areas.Admin.Controllers;
using DoAnLTW.Models;
using DoAnLTW.Services;
using DoAnLTW.Tests.TestHelpers;
using Xunit;
using Microsoft.AspNetCore.Authorization;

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

    [Fact]
    public async Task CsvEscapesFormulaInCustomerName()
    {
        using var db = TestDbContextFactory.Create();
        var today = VietnamDate();
        db.KhachHangs.Add(new KhachHang { maKH = 1, hoTen = "=HYPERLINK(\"x\")" });
        db.DonHangs.Add(Order(1, today, OrderStatus.HoanTat, PaymentMethod.COD, PaymentStatus.DaThanhToan, 10));
        await db.SaveChangesAsync();
        var csv = Encoding.UTF8.GetString(await new AdminStatsService(db).ExportRevenueCsvAsync(today, today));
        Assert.Contains("'=HYPERLINK", csv);
        Assert.DoesNotContain(",\"=HYPERLINK", csv);
    }

    private static DateTime VietnamDate() => TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time")).Date;
    private static DonHang Order(int id, DateTime date, string status, string method, string payment, decimal amount) => new()
    {
        maDH = id, maKH = 1, ngayDat = date, trangThai = status, phuongThucThanhToan = method,
        trangThaiThanhToan = payment, tongTien = amount, diaChiNhan = "A", tenNguoiNhan = "A", sdtNguoiNhan = "0900000000"
    };
}
