using DoAnLTW.Areas.Admin.Services;
using DoAnLTW.Constants;
using DoAnLTW.Controllers;
using DoAnLTW.Models;
using DoAnLTW.Services;
using DoAnLTW.Tests.TestHelpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Moq;
using Xunit;

namespace DoAnLTW.Tests.Services;

public class WarrantyTests
{
    private static async Task<DoAnLTW.Data.DbContext_TuiXach> SeedAsync(int customerId = 1)
    {
        var db = TestDbContextFactory.Create();
        db.LoaiTuis.Add(new LoaiTui { maLoai = 1, tenLoai = "Túi" });
        db.ThuongHieus.Add(new ThuongHieu { maThuongHieu = 1, tenThuongHieu = "Nhãn" });
        db.TuiXachs.Add(new TuiXach { maTui = 1, tenTui = "Túi tote", maLoai = 1, maThuongHieu = 1, donGia = 1000, soLuong = 5 });
        db.KhachHangs.AddRange(new KhachHang { maKH = 1, hoTen = "A", sdt = "0900000001" }, new KhachHang { maKH = 2, hoTen = "B", sdt = "0900000002" });
        db.DonHangs.Add(new DonHang { maDH = 1, maKH = customerId, trangThai = OrderStatus.DangGiao, tongTien = 2000, tenNguoiNhan = "A", sdtNguoiNhan = "0900000001", diaChiNhan = "x",
            phuongThucThanhToan = PaymentMethod.COD, ChiTietDonHangs = [new ChiTietDonHang { maTui = 1, soLuong = 2, donGia = 1000, thanhTien = 2000 }] });
        await db.SaveChangesAsync();
        return db;
    }

    private static WarrantyController Controller(DoAnLTW.Data.DbContext_TuiXach db, int customerId = 1, TimeProvider? clock = null)
    {
        var current = new Mock<ICurrentCustomerService>();
        current.Setup(x => x.GetRequiredCustomerIdAsync(It.IsAny<CancellationToken>())).ReturnsAsync(customerId);
        return new WarrantyController(new OrderLookupService(db), current.Object, new OrderTrackingService(db, clock),
            Microsoft.Extensions.Options.Options.Create(new DoAnLTW.Infrastructure.StoreSettings()), clock);
    }

    [Fact]
    public async Task MyOrder_OnlyOwnerSeesItems_AndExpiryStartsAtOrderDate()
    {
        using var db = await SeedAsync();
        var clock = new MutableClock(new DateTimeOffset(2026, 10, 3, 3, 0, 0, TimeSpan.Zero));
        var order = await db.DonHangs.SingleAsync();
        order.ngayDat = new DateTime(2026, 6, 15, 10, 0, 0);
        order.trangThai = OrderStatus.HoanTat;
        await db.SaveChangesAsync();
        Assert.IsType<NotFoundResult>(await Controller(db, 2, clock).MyOrder(1, default));
        var result = Assert.IsType<ViewResult>(await Controller(db, 1, clock).MyOrder(1, default));
        var warranty = Assert.IsType<WarrantyController.WarrantyResult>(result.Model);
        Assert.True(warranty.Eligible);
        Assert.Equal(2, warranty.Items.Single().Quantity);
        Assert.Equal(order.ngayDat.AddMonths(12), warranty.Items.Single().Expires);
        Assert.True(warranty.Items.Single().Active);
        Assert.Equal("Còn 8 tháng 12 ngày", warranty.Items.Single().RemainingText);
    }

    [Fact]
    public async Task PublicLookup_UsesOrderAndPhone_WithSameFailureMessage()
    {
        using var db = await SeedAsync();
        var clock = new MutableClock(new DateTimeOffset(2027, 7, 5, 3, 0, 0, TimeSpan.Zero));
        var order = await db.DonHangs.SingleAsync();
        order.ngayDat = new DateTime(2026, 6, 15, 10, 0, 0);
        order.trangThai = OrderStatus.HoanTat;
        await db.SaveChangesAsync();
        var controller = Controller(db, 1, clock);
        var ok = Assert.IsType<ViewResult>(await controller.Index(" dh01 ", " 0900000001 ", default));
        var warranty = Assert.IsType<WarrantyController.WarrantyResult>(ok.Model);
        Assert.True(warranty.Eligible);
        Assert.Equal("T\u00fai tote", warranty.Items.Single().Product);
        Assert.False(warranty.Items.Single().Active);
        Assert.Equal("Hết hạn 20 ngày trước", warranty.Items.Single().RemainingText);
        Assert.DoesNotContain("0900000001", warranty.ToString());
        await controller.Index("DH999", "0900000001", default);
        var wrongOrder = (string)controller.ViewBag.Message;
        await controller.Index("DH1", "0999999999", default);
        Assert.Equal(wrongOrder, (string)controller.ViewBag.Message);
    }

    [Theory]
    [InlineData(OrderStatus.DaHuy)]
    [InlineData(OrderStatus.ChoDuyet)]
    [InlineData(OrderStatus.DangGiao)]
    public async Task IneligibleOrder_HidesItems(string status)
    {
        using var db = await SeedAsync();
        (await db.DonHangs.SingleAsync()).trangThai = status;
        await db.SaveChangesAsync();
        var myOrderResult = Assert.IsType<ViewResult>(await Controller(db).MyOrder(1, default));
        var myWarranty = Assert.IsType<WarrantyController.WarrantyResult>(myOrderResult.Model);
        Assert.False(myWarranty.Eligible);
        Assert.Empty(myWarranty.Items);
        Assert.Equal(status, myWarranty.OrderStatus);

        var publicResult = Assert.IsType<ViewResult>(await Controller(db).Index("DH01", "0900 000 001", default));
        var publicWarranty = Assert.IsType<WarrantyController.WarrantyResult>(publicResult.Model);
        Assert.False(publicWarranty.Eligible);
        Assert.Empty(publicWarranty.Items);
        Assert.Equal(status, publicWarranty.OrderStatus);
    }

    [Theory]
    [InlineData("0900 000 001")]
    [InlineData("0900.000.001")]
    [InlineData("0900-000-001")]
    [InlineData("+84900000001")]
    [InlineData("84900000001")]
    public async Task PublicLookup_AcceptsFormattedPhoneAndDoesNotLeakPii(string phone)
    {
        using var db = await SeedAsync();
        var clock = new MutableClock(new DateTimeOffset(2026, 10, 3, 3, 0, 0, TimeSpan.Zero));
        var order = await db.DonHangs.SingleAsync();
        order.ngayDat = new DateTime(2026, 6, 15, 10, 0, 0);
        order.trangThai = OrderStatus.HoanTat;
        order.tenNguoiNhan = "Nguyễn Bảo Mật";
        order.diaChiNhan = "99 Đường Riêng Tư, TP.HCM";
        await db.SaveChangesAsync();

        var controller = Controller(db, 1, clock);
        var result = Assert.IsType<ViewResult>(await controller.Index("DH01", phone, default));
        var warranty = Assert.IsType<WarrantyController.WarrantyResult>(result.Model);

        Assert.True(warranty.Eligible);
        Assert.Equal(OrderStatus.HoanTat, warranty.OrderStatus);
        Assert.Equal("Còn 8 tháng 12 ngày", warranty.Items.Single().RemainingText);
        Assert.DoesNotContain("Nguyễn Bảo Mật", warranty.ToString());
        Assert.DoesNotContain("99 Đường Riêng Tư", warranty.ToString());
        Assert.DoesNotContain("0900000001", warranty.ToString());
    }

    [Theory]
    [InlineData(OrderStatus.ChoDuyet)]
    [InlineData(OrderStatus.DangGiao)]
    [InlineData(OrderStatus.DaHuy)]
    public void WarrantyDuration_NonCompletedOrder_ReturnsNull(string status)
    {
        var result = WarrantyDuration.Calculate(new DateTime(2026, 6, 15, 10, 0, 0), 12, status, new DateTime(2026, 7, 1, 10, 0, 0));
        Assert.Null(result);
    }

    [Fact]
    public void WarrantyDuration_ExactExpiryDay_IsStillActiveAndSaysToday()
    {
        var ordered = new DateTime(2025, 6, 15, 8, 30, 0);
        var sameDayLater = new DateTime(2026, 6, 15, 22, 45, 0);
        var result = WarrantyDuration.Calculate(ordered, 12, OrderStatus.HoanTat, sameDayLater);
        Assert.NotNull(result);
        Assert.True(result.Active);
        Assert.Equal(0, result.Months);
        Assert.Equal(0, result.Days);
        Assert.Equal("Hết hạn hôm nay", result.RemainingText);
    }

    [Theory]
    [InlineData("2026-01-31", 1, "2026-01-31", true, "Còn 1 tháng")]
    [InlineData("2026-01-31", 1, "2026-02-27", true, "Còn 1 ngày")]
    [InlineData("2026-01-30", 1, "2026-01-30", true, "Còn 1 tháng")]
    [InlineData("2026-03-31", 1, "2026-03-31", true, "Còn 1 tháng")]
    [InlineData("2026-03-31", 1, "2026-04-01", true, "Còn 29 ngày")]
    [InlineData("2026-01-31", 3, "2026-01-31", true, "Còn 3 tháng")]
    [InlineData("2026-01-31", 3, "2026-02-01", true, "Còn 2 tháng 29 ngày")]
    [InlineData("2026-01-31", 2, "2026-02-28", true, "Còn 1 tháng 3 ngày")]
    public void WarrantyDuration_EndOfMonth29_30_31_Boundaries(string orderedIso, int months, string nowIso, bool expectedActive, string expectedText)
    {
        var result = WarrantyDuration.Calculate(DateTime.Parse(orderedIso), months, OrderStatus.HoanTat, DateTime.Parse(nowIso));
        Assert.NotNull(result);
        Assert.Equal(expectedActive, result.Active);
        Assert.Equal(expectedText, result.RemainingText);
    }

    [Theory]
    [InlineData("2024-02-29", 12, "2024-02-29", true, "Còn 12 tháng")]
    [InlineData("2024-02-29", 12, "2025-02-28", true, "Hết hạn hôm nay")]
    [InlineData("2024-02-29", 12, "2025-03-01", false, "Hết hạn 1 ngày trước")]
    [InlineData("2023-03-01", 12, "2024-02-29", true, "Còn 1 ngày")]
    [InlineData("2024-01-31", 1, "2024-01-31", true, "Còn 1 tháng")]
    [InlineData("2024-01-31", 1, "2024-02-28", true, "Còn 1 ngày")]
    [InlineData("2027-02-28", 12, "2028-02-28", true, "Hết hạn hôm nay")]
    [InlineData("2027-02-28", 12, "2028-02-29", false, "Hết hạn 1 ngày trước")]
    public void WarrantyDuration_LeapYear_Boundaries(string orderedIso, int months, string nowIso, bool expectedActive, string expectedText)
    {
        var result = WarrantyDuration.Calculate(DateTime.Parse(orderedIso), months, OrderStatus.HoanTat, DateTime.Parse(nowIso));
        Assert.NotNull(result);
        Assert.Equal(expectedActive, result.Active);
        Assert.Equal(expectedText, result.RemainingText);
    }

    [Theory]
    [InlineData("2025-06-15", 12, "2026-07-05", "Hết hạn 20 ngày trước")]
    [InlineData("2025-06-15", 12, "2026-08-20", "Hết hạn 2 tháng 5 ngày trước")]
    [InlineData("2025-06-15", 12, "2026-09-15", "Hết hạn 3 tháng trước")]
    public void WarrantyDuration_Expired_FormatsElapsedDuration(string orderedIso, int months, string nowIso, string expectedText)
    {
        var result = WarrantyDuration.Calculate(DateTime.Parse(orderedIso), months, OrderStatus.HoanTat, DateTime.Parse(nowIso));
        Assert.NotNull(result);
        Assert.False(result.Active);
        Assert.Equal(expectedText, result.RemainingText);
    }

    [Fact]
    public void WarrantyDuration_UsesVietnamMidnightFromTimeProvider()
    {
        var ordered = new DateTime(2025, 6, 15, 10, 0, 0);
        var beforeMidnightVn = new MutableClock(new DateTimeOffset(2026, 6, 15, 16, 59, 0, TimeSpan.Zero));
        var afterMidnightVn = new MutableClock(new DateTimeOffset(2026, 6, 15, 17, 0, 0, TimeSpan.Zero));

        var onExpiry = WarrantyDuration.Calculate(ordered, 12, OrderStatus.HoanTat, beforeMidnightVn);
        var afterExpiry = WarrantyDuration.Calculate(ordered, 12, OrderStatus.HoanTat, afterMidnightVn);

        Assert.NotNull(onExpiry);
        Assert.True(onExpiry.Active);
        Assert.Equal("Hết hạn hôm nay", onExpiry.RemainingText);

        Assert.NotNull(afterExpiry);
        Assert.False(afterExpiry.Active);
        Assert.Equal("Hết hạn 1 ngày trước", afterExpiry.RemainingText);
    }
}
