using DoAnLTW.Data;
using DoAnLTW.Models;
using DoAnLTW.Constants;
using DoAnLTW.Services;
using DoAnLTW.Tests.TestHelpers;
using DoAnLTW.ViewModels;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace DoAnLTW.Tests.Services;

public class OrderTests
{
    [Fact]
    public async Task ConfirmReceiverInfo_OnlyOwnerCanCloseLock_AndKeepsOtherFields()
    {
        using var db = TestDbContextFactory.Create();
        db.DonHangs.Add(new DonHang { maDH = 77, maKH = 8, trangThai = OrderStatus.ChoDuyet,
            tenNguoiNhan = "Cũ", sdtNguoiNhan = "0900000001", diaChiNhan = "Địa chỉ cũ",
            tongTien = 123456, khuVucGiao = "Miền Nam", phuongThucThanhToan = PaymentMethod.COD });
        await db.SaveChangesAsync();
        var service = CreateOrderService(db);
        Assert.Equal("Không tìm thấy đơn hàng.", (await service.ConfirmReceiverInfoAsync(9, 77, "A", "0900000002", "B")).Error);
        Assert.False((await service.ConfirmReceiverInfoAsync(8, 77, "A", "bad", "B")).Success);
        Assert.Null(db.DonHangs.Single().XacNhanThongTinLuc);
        Assert.True((await service.ConfirmReceiverInfoAsync(8, 77, "Tên mới", "0900000002", "Địa chỉ mới")).Success);
        var saved = db.DonHangs.Single();
        Assert.NotNull(saved.XacNhanThongTinLuc);
        Assert.Equal("Tên mới", saved.tenNguoiNhan);
        Assert.Equal("0900000002", saved.sdtNguoiNhan);
        Assert.Equal("Địa chỉ mới", saved.diaChiNhan);
        Assert.Equal(123456, saved.tongTien);
        Assert.Equal("Miền Nam", saved.khuVucGiao);
        var timestamp = saved.XacNhanThongTinLuc;
        Assert.False((await service.ConfirmReceiverInfoAsync(8, 77, "Thử lại", "0900000003", "Khác")).Success);
        Assert.Equal(timestamp, saved.XacNhanThongTinLuc);
        Assert.Single(db.DonHangLichSus, x => x.Loai == OrderTimelineEvent.XacNhanThongTin);
    }

    [Fact]
    public async Task AdminCannotApproveUntilReceiverInfoConfirmed_ButCanCancel()
    {
        using var db = TestDbContextFactory.Create();
        db.DonHangs.Add(new DonHang { maDH = 78, maKH = 8, trangThai = OrderStatus.ChoDuyet,
            tenNguoiNhan = "Khách", sdtNguoiNhan = "0900000001", diaChiNhan = "Địa chỉ",
            phuongThucThanhToan = PaymentMethod.COD });
        await db.SaveChangesAsync();
        var admin = new DoAnLTW.Areas.Admin.Services.AdminOrderService(db, _mockNoti.Object);
        Assert.Equal("Khách hàng chưa xác nhận thông tin nhận hàng nên chưa thể duyệt đơn.",
            (await admin.UpdateStatusAsync(78, OrderStatus.DangGiao)).Error);
        Assert.Equal("Khách hàng chưa xác nhận thông tin nhận hàng nên chưa thể duyệt đơn.",
            (await admin.UpdateStatusAsync(78, OrderStatus.HoanTat)).Error);
        Assert.True((await admin.UpdateStatusAsync(78, OrderStatus.DaHuy)).Success);
    }
    private readonly ProductPricingService _pricingService = new();
    private readonly Mock<INotificationService> _mockNoti = new();
    private readonly Mock<IOrderEmailQueue> _mockEmail = new();
    private readonly Mock<ILogger<OrderService>> _mockLogger = new();

    private OrderService CreateOrderService(DbContext_TuiXach db)
    {
        return new OrderService(db, _pricingService, _mockNoti.Object, _mockEmail.Object, _mockLogger.Object);
    }

    [Fact]
    public void OrderStatus_CanTransition_ValidatesWorkflowCorrectly()
    {
        // ChoDuyet can move to DangGiao or DaHuy
        Assert.True(OrderStatus.CanTransition(OrderStatus.ChoDuyet, OrderStatus.DangGiao));
        Assert.True(OrderStatus.CanTransition(OrderStatus.ChoDuyet, OrderStatus.DaHuy));
        Assert.False(OrderStatus.CanTransition(OrderStatus.ChoDuyet, OrderStatus.HoanTat));

        // DangGiao can move to HoanTat or DaHuy
        Assert.True(OrderStatus.CanTransition(OrderStatus.DangGiao, OrderStatus.HoanTat));
        Assert.True(OrderStatus.CanTransition(OrderStatus.DangGiao, OrderStatus.DaHuy));
        Assert.False(OrderStatus.CanTransition(OrderStatus.DangGiao, OrderStatus.ChoDuyet));

        // HoanTat and DaHuy are terminal states
        Assert.False(OrderStatus.CanTransition(OrderStatus.HoanTat, OrderStatus.DaHuy));
        Assert.False(OrderStatus.CanTransition(OrderStatus.DaHuy, OrderStatus.ChoDuyet));
    }

    [Fact]
    public void PaymentMethod_IsValid_AcceptsOnlyConfiguredMethods()
    {
        Assert.True(PaymentMethod.IsValid(PaymentMethod.COD));
        Assert.True(PaymentMethod.IsValid(PaymentMethod.ChuyenKhoan));
        Assert.False(PaymentMethod.IsValid("Bitcoin"));
        Assert.False(PaymentMethod.IsValid(null));
    }

    [Fact]
    public async Task IsVipAsync_CustomerIsVip_ReturnsTrue()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = new KhachHang { maKH = 101, hoTen = "Khách Hàng VIP", isVip = true };
        db.KhachHangs.Add(customer);
        await db.SaveChangesAsync();

        var service = CreateOrderService(db);

        // Act
        var isVip = await service.IsVipAsync(customer.maKH);

        // Assert
        Assert.True(isVip);
    }

    [Fact]
    public async Task IsVipAsync_CustomerIsRegular_ReturnsFalse()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = new KhachHang { maKH = 102, hoTen = "Khách Hàng Thường", isVip = false };
        db.KhachHangs.Add(customer);
        await db.SaveChangesAsync();

        var service = CreateOrderService(db);

        // Act
        var isVip = await service.IsVipAsync(customer.maKH);

        // Assert
        Assert.False(isVip);
    }

    [Fact]
    public async Task CheckoutAsync_RegularCustomer_CalculatesNormalTotal()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = new KhachHang { maKH = 201, hoTen = "Khach Thuong", isVip = false, email = "test@example.com" };
        var product = new TuiXach { maTui = 10, tenTui = "Túi Tote Da", donGia = 1_000_000, soLuong = 10 };
        var cart = new GioHang { maKH = customer.maKH, maGioHang = 201 };
        cart.ChiTietGioHangs.Add(new ChiTietGioHang { maGioHang = cart.maGioHang, maTui = product.maTui, soLuong = 2 });

        db.KhachHangs.Add(customer);
        db.TuiXachs.Add(product);
        db.GioHangs.Add(cart);
        await db.SaveChangesAsync();

        var service = CreateOrderService(db);
        var checkoutReq = new CheckoutViewModel
        {
            DiaChiNhan = "123 Le Loi, Q1",
            TenNguoiNhan = "Khach Thuong",
            SdtNguoiNhan = "0901234567",
            PhuongThucThanhToan = PaymentMethod.COD,
            SelectedMaTui = [product.maTui]
        };

        // Act
        var order = await service.CheckoutAsync(customer.maKH, checkoutReq);

        // Assert: 2 x 1,000,000 = 2,000,000 (No VIP discount)
        Assert.NotNull(order);
        Assert.Equal(2_000_000, order.TongTien);
        Assert.Equal(OrderStatus.ChoDuyet, order.TrangThai);
        Assert.Equal(PaymentStatus.ChuaThanhToan, order.TrangThaiThanhToan);
        Assert.Null(db.DonHangs.Single().ngayThanhToan);
        Assert.Null(await service.GetPaymentAsync(customer.maKH, order.MaDonHang));
    }

    [Fact]
    public async Task CheckoutAsync_VipCustomer_AppliesFivePercentDiscount()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = new KhachHang { maKH = 202, hoTen = "Khach VIP", isVip = true, email = "vip@example.com" };
        var product = new TuiXach { maTui = 11, tenTui = "Túi Xách Sang Trọng", donGia = 2_000_000, soLuong = 5 };
        var cart = new GioHang { maKH = customer.maKH, maGioHang = 202 };
        cart.ChiTietGioHangs.Add(new ChiTietGioHang { maGioHang = cart.maGioHang, maTui = product.maTui, soLuong = 1 });

        db.KhachHangs.Add(customer);
        db.TuiXachs.Add(product);
        db.GioHangs.Add(cart);
        await db.SaveChangesAsync();

        var service = CreateOrderService(db);
        var checkoutReq = new CheckoutViewModel
        {
            DiaChiNhan = "456 Nguyen Hue, Q1",
            TenNguoiNhan = "Khach VIP",
            SdtNguoiNhan = "0909999888",
            PhuongThucThanhToan = PaymentMethod.ChuyenKhoan,
            SelectedMaTui = [product.maTui]
        };

        // Act
        var order = await service.CheckoutAsync(customer.maKH, checkoutReq);

        // Assert: 2,000,000 * 0.95 = 1,900,000
        Assert.NotNull(order);
        Assert.Equal(1_900_000, order.TongTien);
        Assert.Equal(100_000m, db.DonHangs.Select(x => x.soTienGiamGia).Single());
        Assert.Equal(PaymentStatus.ChuaThanhToan, order.TrangThaiThanhToan);
        Assert.Null(db.DonHangs.Single().ngayThanhToan);
        var qr = await service.GetPaymentAsync(customer.maKH, order.MaDonHang);
        Assert.NotNull(qr);
        Assert.Equal(order.TongTien, qr.TongTien);
    }

    [Fact]
    public async Task ConfirmTransferred_UpdatesOnlyTheOwnersSelectedOrder_AndNotifiesOnce()
    {
        using var db = TestDbContextFactory.Create();
        foreach (var id in new[] { 7, 123 })
            db.DonHangs.Add(new DonHang
            {
                maDH = id, maKH = 1, tongTien = id * 1000m,
                phuongThucThanhToan = PaymentMethod.ChuyenKhoan, trangThai = OrderStatus.ChoDuyet
            });
        await db.SaveChangesAsync();
        var service = CreateOrderService(db);

        var payment = (await service.GetPaymentAsync(1, 123))!;
        Assert.Equal(123, payment.MaDH);
        Assert.Equal(123000m, payment.TongTien);
        Assert.NotNull(payment.GiuHangDen);
        Assert.Equal("BASAU DH123", (await service.GetPaymentAsync(1, 123))!.NoiDung);
        Assert.Equal("BASAU DH07", (await service.GetPaymentAsync(1, 7))!.NoiDung);
        Assert.Null(await service.GetPaymentAsync(2, 7));
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.ConfirmTransferredAsync(2, 7));

        await service.ConfirmTransferredAsync(1, 7);
        db.ChangeTracker.Clear();
        var saved = db.DonHangs.Single(d => d.maDH == 7);
        Assert.Equal(PaymentStatus.ChoXacNhan, saved.trangThaiThanhToan);
        Assert.Equal(OrderStatus.ChoDuyet, saved.trangThai);
        Assert.Null(saved.ngayThanhToan);
        var history = await service.GetHistoryAsync(1);
        Assert.Equal(PaymentStatus.ChoXacNhan, history.Single(d => d.MaDonHang == 7).ToTrackingResult().TrangThaiThanhToan);
        Assert.Equal(PaymentStatus.ChuaThanhToan, history.Single(d => d.MaDonHang == 123).TrangThaiThanhToan);
        Assert.Null(await service.GetPaymentAsync(1, 7));
        Assert.Null(await service.GetPaymentAsync(2, 7));
        Assert.NotNull(await service.GetPaymentAsync(1, 123));
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.ConfirmTransferredAsync(1, 7));
        _mockNoti.Verify(n => n.NotifyTransferReportedAsync(
            It.Is<OrderNotification>(o => o.MaDh == 7), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(PaymentMethod.COD, OrderStatus.ChoDuyet, PaymentStatus.ChuaThanhToan)]
    [InlineData(PaymentMethod.ChuyenKhoan, OrderStatus.DangGiao, PaymentStatus.ChuaThanhToan)]
    [InlineData(PaymentMethod.ChuyenKhoan, OrderStatus.DaHuy, PaymentStatus.ChuaThanhToan)]
    [InlineData(PaymentMethod.ChuyenKhoan, OrderStatus.ChoDuyet, PaymentStatus.DaThanhToan)]
    public async Task ConfirmTransferred_RejectsIneligibleOrders(string method, string status, string payment)
    {
        using var db = TestDbContextFactory.Create();
        db.DonHangs.Add(new DonHang { maDH = 1, maKH = 1, tongTien = 100, phuongThucThanhToan = method,
            trangThai = status, trangThaiThanhToan = payment });
        await db.SaveChangesAsync();
        var service = CreateOrderService(db);

        Assert.Null(await service.GetPaymentAsync(1, 1));
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.ConfirmTransferredAsync(1, 1));
        Assert.Equal(payment, db.DonHangs.Single().trangThaiThanhToan);
        _mockNoti.Verify(n => n.NotifyTransferReportedAsync(
            It.IsAny<OrderNotification>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public void EWarranty_Calculation_ValidatesTwelveMonthsPeriod()
    {
        // Arrange
        var now = new DateTime(2026, 6, 15, 10, 0, 0);
        var orderDate = now.AddMonths(-3);
        var ngayHetHan = orderDate.AddMonths(12);

        // Act
        var conHan = now <= ngayHetHan;
        var soNgayConLai = (ngayHetHan - now).Days;

        // Assert: Order placed 3 months ago still has approx 9 months left
        Assert.True(conHan);
        Assert.True(soNgayConLai > 250);

        // Expired order placed 14 months ago
        var expiredOrderDate = now.AddMonths(-14);
        var expiredNgayHetHan = expiredOrderDate.AddMonths(12);
        Assert.False(now <= expiredNgayHetHan);
    }

    [Fact]
    public async Task GetCheckoutDefaultsAsync_PrefillsFromCustomerProfile_AndCheckoutDoesNotOverwriteProfile()
    {
        using var db = TestDbContextFactory.Create();
        var customer = new KhachHang
        {
            maKH = 301,
            hoTen = "Nguyễn Văn A",
            sdt = "0901234567",
            diaChi = "140 Lê Trọng Tấn, Tân Phú, TP.HCM",
            email = "a@example.com"
        };
        var customerWithoutAddress = new KhachHang { maKH = 302, hoTen = "Trần Thị B", sdt = "0912345678", diaChi = null };
        var product = new TuiXach { maTui = 30, tenTui = "Túi Đeo Vai", donGia = 500_000, soLuong = 5 };
        var cart = new GioHang { maKH = 301, maGioHang = 301 };
        cart.ChiTietGioHangs.Add(new ChiTietGioHang { maGioHang = 301, maTui = 30, soLuong = 1 });
        db.KhachHangs.AddRange(customer, customerWithoutAddress);
        db.TuiXachs.Add(product);
        db.GioHangs.Add(cart);
        await db.SaveChangesAsync();

        var service = CreateOrderService(db);

        var defaults = await service.GetCheckoutDefaultsAsync(301, [30]);
        Assert.Equal("Nguyễn Văn A", defaults.TenNguoiNhan);
        Assert.Equal("0901234567", defaults.SdtNguoiNhan);
        Assert.Equal("140 Lê Trọng Tấn, Tân Phú, TP.HCM", defaults.DiaChiNhan);

        var emptyAddrDefaults = await service.GetCheckoutDefaultsAsync(302, [30]);
        Assert.Equal("Trần Thị B", emptyAddrDefaults.TenNguoiNhan);
        Assert.Equal("0912345678", emptyAddrDefaults.SdtNguoiNhan);
        Assert.Equal(string.Empty, emptyAddrDefaults.DiaChiNhan);

        defaults.DiaChiNhan = "99 Nguyễn Huệ, Quận 1, TP.HCM";
        defaults.KhoaDatHang = Guid.NewGuid();
        defaults.TongTamTinhDaXem = 500_000;
        var order = await service.CheckoutAsync(301, defaults);
        Assert.Equal("99 Nguyễn Huệ, Quận 1, TP.HCM", order.DiaChiNhan);

        db.ChangeTracker.Clear();
        var reloadedCustomer = db.KhachHangs.Single(x => x.maKH == 301);
        Assert.Equal("140 Lê Trọng Tấn, Tân Phú, TP.HCM", reloadedCustomer.diaChi);
    }
}
