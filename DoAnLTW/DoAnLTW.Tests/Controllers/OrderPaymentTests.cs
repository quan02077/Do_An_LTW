using DoAnLTW.Constants;
using DoAnLTW.Controllers;
using DoAnLTW.Models;
using DoAnLTW.Services;
using DoAnLTW.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace DoAnLTW.Tests;

public class OrderPaymentTests
{
    [Fact]
    public async Task ReopeningQrOrPostingWithoutConfirmation_KeepsOrderUnpaidUntilReported()
    {
        using var db = LegacyTestHelpers.CreateInMemoryDbContext();
        db.DonHangs.Add(new DonHang
        {
            maDH = 8, maKH = 2, tongTien = 120000,
            phuongThucThanhToan = PaymentMethod.ChuyenKhoan, trangThai = OrderStatus.ChoDuyet
        });
        await db.SaveChangesAsync();

        var notifications = new Mock<INotificationService>();
        var orders = new OrderService(db, new ProductPricingService(), notifications.Object,
            Mock.Of<IOrderEmailQueue>(), NullLogger<OrderService>.Instance);
        var ct = CancellationToken.None;
        var customer = new Mock<ICurrentCustomerService>();
        customer.Setup(x => x.GetRequiredCustomerIdAsync(ct)).ReturnsAsync(2);
        var controller = new OrdersController(Mock.Of<ICartService>(), orders, customer.Object);
        LegacyTestHelpers.SetupMockControllerContext(controller);

        Assert.IsType<ViewResult>(await controller.Payment(8, ct));
        await controller.History(ct);
        await controller.ConfirmTransferred(8, false, ct);
        var reopened = Assert.IsType<ViewResult>(await controller.Payment(8, ct));
        Assert.Equal("BASAU DH08", Assert.IsType<PaymentViewModel>(reopened.Model).NoiDung);
        db.ChangeTracker.Clear();
        Assert.Equal(PaymentStatus.ChuaThanhToan, db.DonHangs.Single().trangThaiThanhToan);
        notifications.VerifyNoOtherCalls();

        await controller.ConfirmTransferred(8, true, ct);
        db.ChangeTracker.Clear();
        var reported = db.DonHangs.Single();
        Assert.Equal(PaymentStatus.ChoXacNhan, reported.trangThaiThanhToan);
        Assert.Null(reported.ngayThanhToan);
        Assert.IsType<NotFoundResult>(await controller.Payment(8, ct));
    }
}
