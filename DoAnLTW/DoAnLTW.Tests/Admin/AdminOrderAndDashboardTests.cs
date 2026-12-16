using DoAnLTW.Areas.Admin.Services;
using DoAnLTW.Models;
using DoAnLTW.Constants;
using DoAnLTW.Services;
using DoAnLTW.Tests.TestHelpers;
using Moq;
using Xunit;

namespace DoAnLTW.Tests.Admin;

public class AdminOrderAndDashboardTests
{
    private readonly Mock<INotificationService> _mockNoti = new();

    [Fact]
    public async Task AdminOrderService_UpdateStatus_ChangesOrderStatus()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var order = new DonHang
        {
            maDH = 1,
            XacNhanThongTinLuc = DateTime.Now,
            maKH = 1,
            trangThai = OrderStatus.ChoDuyet,
            tongTien = 1_000_000,
            diaChiNhan = "123 Đường A",
            tenNguoiNhan = "Khách A",
            sdtNguoiNhan = "0900000001",
            phuongThucThanhToan = PaymentMethod.COD
        };
        db.DonHangs.Add(order);
        await db.SaveChangesAsync();

        var service = new AdminOrderService(db, _mockNoti.Object);

        // Act: duyệt đơn sang "Đang giao"
        var result = await service.UpdateStatusAsync(order.maDH, OrderStatus.DangGiao);

        // Assert
        Assert.True(result.Success);
        var updated = await db.DonHangs.FindAsync(order.maDH);
        Assert.NotNull(updated);
        Assert.Equal(OrderStatus.DangGiao, updated.trangThai);
        Assert.Equal(PaymentStatus.ChuaThanhToan, updated.trangThaiThanhToan);
        Assert.True((await service.UpdateStatusAsync(order.maDH, OrderStatus.HoanTat)).Success);
        Assert.Equal(PaymentStatus.DaThanhToan, updated.trangThaiThanhToan);
        Assert.NotNull(updated.ngayThanhToan);
    }

    [Theory]
    [InlineData(OrderStatus.ChoDuyet, PaymentStatus.ChoXacNhan, OrderStatus.DangGiao)]
    [InlineData(OrderStatus.ChoDuyet, PaymentStatus.ChuaThanhToan, OrderStatus.DangGiao)]
    [InlineData(OrderStatus.DangGiao, PaymentStatus.ChuaThanhToan, OrderStatus.HoanTat)]
    public async Task BankTransfer_RequiresReconciliation_RecordsVietnamTimeOnce(
        string status, string payment, string next)
    {
        using var db = TestDbContextFactory.Create();
        db.DonHangs.Add(new DonHang { maDH = 9, maKH = 1, XacNhanThongTinLuc = DateTime.Now, phuongThucThanhToan = PaymentMethod.ChuyenKhoan,
            tongTien = 350_000, trangThai = status, trangThaiThanhToan = payment });
        await db.SaveChangesAsync();
        var clock = new Mock<TimeProvider>();
        var utc = new DateTimeOffset(2026, 12, 10, 18, 30, 0, TimeSpan.Zero);
        clock.Setup(c => c.GetUtcNow()).Returns(utc);
        var service = new AdminOrderService(db, _mockNoti.Object, clock.Object);

        Assert.False((await service.UpdateStatusAsync(9, next)).Success);
        Assert.True((await service.ConfirmPaymentAsync(9)).Success);
        clock.Setup(c => c.GetUtcNow()).Returns(utc.AddHours(1));
        Assert.False((await service.ConfirmPaymentAsync(9)).Success);
        db.ChangeTracker.Clear();
        var saved = Assert.Single(db.DonHangs);
        Assert.Equal(status, saved.trangThai);
        Assert.Equal(PaymentStatus.DaThanhToan, saved.trangThaiThanhToan);
        Assert.Equal(new DateTime(2026, 12, 11, 1, 30, 0), saved.ngayThanhToan);
        Assert.True((await service.UpdateStatusAsync(9, next)).Success);
    }

    [Theory]
    [InlineData(PaymentMethod.COD, OrderStatus.ChoDuyet, 1)]
    [InlineData(PaymentMethod.ChuyenKhoan, OrderStatus.DaHuy, 1)]
    [InlineData(PaymentMethod.ChuyenKhoan, OrderStatus.ChoDuyet, 999)]
    public async Task ConfirmPayment_RejectsCodCancelledOrMissingOrder(string method, string status, int id)
    {
        using var db = TestDbContextFactory.Create();
        db.DonHangs.Add(new DonHang { maDH = 1, maKH = 1, phuongThucThanhToan = method, trangThai = status });
        await db.SaveChangesAsync();
        var service = new AdminOrderService(db, _mockNoti.Object);
        Assert.False((await service.ConfirmPaymentAsync(id)).Success);
        Assert.Null(db.DonHangs.Single().ngayThanhToan);
    }

    [Fact]
    public async Task AdminDashboardService_GetStats_CalculatesTotalsCorrectly()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var clock = new MutableClock(new DateTimeOffset(2026, 6, 15, 3, 0, 0, TimeSpan.Zero));
        var now = new DateTime(2026, 6, 15, 10, 0, 0);
        db.DonHangs.AddRange(
            new DonHang
            {
                maDH = 10,
                maKH = 1,
                ngayDat = now,
                trangThai = OrderStatus.HoanTat,
                tongTien = 2_000_000,
                diaChiNhan = "A",
                tenNguoiNhan = "A",
                sdtNguoiNhan = "01",
                phuongThucThanhToan = "COD"
            },
            new DonHang
            {
                maDH = 11,
                maKH = 2,
                ngayDat = now,
                trangThai = OrderStatus.ChoDuyet,
                tongTien = 1_500_000,
                diaChiNhan = "B",
                tenNguoiNhan = "B",
                sdtNguoiNhan = "02",
                phuongThucThanhToan = "COD"
            }
        );
        await db.SaveChangesAsync();

        var service = new AdminDashboardService(db, clock);

        // Act
        var stats = await service.GetStatsAsync(now.Year);

        // Assert: 2 orders in total, completed revenue is 2,000,000
        Assert.NotNull(stats);
        Assert.Equal(2, stats.TongDonHang);
        Assert.Equal(2_000_000, stats.TongDoanhThu);
    }
}
