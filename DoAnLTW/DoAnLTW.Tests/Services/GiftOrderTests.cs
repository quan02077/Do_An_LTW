using DoAnLTW.Constants;
using DoAnLTW.Models;
using DoAnLTW.Services;
using DoAnLTW.Tests.TestHelpers;
using DoAnLTW.ViewModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace DoAnLTW.Tests.Services;

public class GiftOrderTests
{
    private static readonly DateTimeOffset FixedNow = new(2026, 12, 13, 10, 0, 0, TimeSpan.FromHours(7));

    private static (OrderService Service, DoAnLTW.Data.DbContext_TuiXach Db, int MaKh, int MaTui) CreateScenario(decimal giftWrapFee = 20000m, decimal productPrice = 400000m)
    {
        var db = TestDbContextFactory.Create();
        var th = new ThuongHieu { tenThuongHieu = "BrandGift" };
        var lt = new LoaiTui { tenLoai = "ToteGift" };
        db.ThuongHieus.Add(th);
        db.LoaiTuis.Add(lt);
        db.SaveChanges();

        var product = new TuiXach { tenTui = "Túi Quà Tặng", maThuongHieu = th.maThuongHieu, maLoai = lt.maLoai, donGia = productPrice, soLuong = 5 };
        var tk = new TaiKhoan { tenDangNhap = "giftbuyer", matKhau = "x", vaiTro = Roles.Customer };
        db.TuiXachs.Add(product);
        db.TaiKhoans.Add(tk);
        db.SaveChanges();

        var kh = new KhachHang { maTK = tk.maTK, hoTen = "Người Mua", sdt = "0901112222", diaChi = "123 Lê Lợi" };
        db.KhachHangs.Add(kh);
        db.SaveChanges();

        var cart = new GioHang { maKH = kh.maKH };
        db.GioHangs.Add(cart);
        db.SaveChanges();
        db.ChiTietGioHangs.Add(new ChiTietGioHang { maGioHang = cart.maGioHang, maTui = product.maTui, soLuong = 1 });
        db.SaveChanges();

        var settings = Microsoft.Extensions.Options.Options.Create(new DoAnLTW.Infrastructure.StoreSettings { GiftWrapFee = giftWrapFee });

        var service = new OrderService(
            db,
            new ProductPricingService(),
            new Mock<INotificationService>().Object,
            new Mock<IOrderEmailQueue>().Object,
            NullLogger<OrderService>.Instance,
            new MutableClock(FixedNow),
            null,
            settings);

        return (service, db, kh.maKH, product.maTui);
    }

    private static CheckoutViewModel BaseRequest(int maTui) => new()
    {
        SelectedMaTui = [maTui],
        TenNguoiNhan = "Người Mua",
        SdtNguoiNhan = "0901112222",
        DiaChiNhan = "123 Lê Lợi, Q.1, TP.HCM",
        PhuongThucThanhToan = PaymentMethod.COD
    };

    [Theory]
    [InlineData(100000)]
    [InlineData(400000)]
    [InlineData(600000)]
    public async Task NewOrdersHaveNoSeparateShippingFeeAtAnySubtotal(decimal productPrice)
    {
        var (service, db, maKh, maTui) = CreateScenario(productPrice: productPrice);
        using (db)
        {
            var order = await service.CheckoutAsync(maKh, BaseRequest(maTui));
            Assert.Equal(0m, order.PhiVanChuyen);
            Assert.Equal(productPrice, order.TongTien);
            var persisted = await db.DonHangs.SingleAsync(x => x.maDH == order.MaDonHang);
            Assert.Equal(0m, persisted.phiVanChuyen);
        }
    }

    [Fact]
    public async Task NewOrderTotalEqualsItemsPlusGiftMinusDiscountWithoutShipping()
    {
        var (service, db, maKh, maTui) = CreateScenario(giftWrapFee: 20000m, productPrice: 200000m);
        using (db)
        {
            var customer = await db.KhachHangs.SingleAsync(x => x.maKH == maKh);
            customer.isVip = true;
            await db.SaveChangesAsync();

            var req = BaseRequest(maTui);
            req.PhuongThucThanhToan = PaymentMethod.ChuyenKhoan;
            req.LaQuaTang = true;
            req.GoiQua = true;

            var order = await service.CheckoutAsync(maKh, req);
            Assert.Equal(0m, order.PhiVanChuyen);
            Assert.Equal(20000m, order.PhiGoiQua);
            Assert.Equal(210000m, order.TongTien);

            var payment = await service.GetPaymentAsync(maKh, order.MaDonHang);
            Assert.NotNull(payment);
            Assert.Equal(0m, payment!.PhiVanChuyen);
            Assert.Equal(210000m, payment.TongTien);
        }
    }

    [Fact]
    public async Task ExistingOrderRetainsCapturedShippingFee()
    {
        var (service, db, maKh, maTui) = CreateScenario();
        using (db)
        {
            var created = await service.CheckoutAsync(maKh, BaseRequest(maTui));
            var persisted = await db.DonHangs.SingleAsync(x => x.maDH == created.MaDonHang);
            persisted.phiVanChuyen = 25000m;
            persisted.khuVucGiao = "Historical zone";
            persisted.tongTien += 25000m;
            await db.SaveChangesAsync();

            var historical = await service.GetByIdAsync(maKh, created.MaDonHang);
            Assert.NotNull(historical);
            Assert.Equal(25000m, historical.PhiVanChuyen);
            Assert.Equal(425000m, historical.TongTien);
        }
    }

    [Fact]
    public async Task GiftCheckout_WithWrapAndSeparateRecipient_AddsConfiguredFeeAndSavesFields()
    {
        var (service, db, maKh, maTui) = CreateScenario(giftWrapFee: 35000m);
        using var _ = db;

        var req = BaseRequest(maTui);
        req.LaQuaTang = true;
        req.TenNguoiNhanQua = "Mẹ Yêu";
        req.SdtNguoiNhanQua = "0987654321";
        req.DiaChiNhanQua = "456 Nguyễn Huệ, Q.1, TP.HCM";
        req.GoiQua = true;
        req.AnGiaTrenPhieu = true;
        req.LoiNhanThiep = "Chúc mừng sinh nhật mẹ! <script>alert(1)</script>";
        req.NgayHenGiao = FixedNow.Date.AddDays(2);
        req.KhungGioGiao = DeliverySchedule.Morning;

        var order = await service.CheckoutAsync(maKh, req);

        Assert.True(order.LaQuaTang);
        Assert.True(order.GoiQua);
        Assert.Equal(35000m, order.PhiGoiQua);
        Assert.True(order.AnGiaTrenPhieu);
        Assert.Equal("Mẹ Yêu", order.TenNguoiNhan);
        Assert.Equal("0987654321", order.SdtNguoiNhan);
        Assert.Equal("456 Nguyễn Huệ, Q.1, TP.HCM", order.DiaChiNhan);
        Assert.Equal(435000m, order.TongTien);
        Assert.Equal(FixedNow.Date.AddDays(2), order.NgayHenGiao);
        Assert.Equal(DeliverySchedule.Morning, order.KhungGioGiao);
    }

    [Fact]
    public async Task NonGiftCheckout_IgnoresForgedGiftWrapAndHidePrice()
    {
        var (service, db, maKh, maTui) = CreateScenario(giftWrapFee: 20000m);
        using var _ = db;

        var req = BaseRequest(maTui);
        req.LaQuaTang = false;
        req.GoiQua = true;
        req.AnGiaTrenPhieu = true;
        req.LoiNhanThiep = "Forged";

        var order = await service.CheckoutAsync(maKh, req);

        Assert.False(order.LaQuaTang);
        Assert.False(order.GoiQua);
        Assert.Equal(0m, order.PhiGoiQua);
        Assert.False(order.AnGiaTrenPhieu);
        Assert.Null(order.LoiNhanThiep);
        Assert.Equal(400000m, order.TongTien);
    }

    [Theory]
    [InlineData(-1, "08-12")]
    [InlineData(0, "08-12")]
    [InlineData(31, "08-12")]
    [InlineData(2, "")]
    [InlineData(2, "22-24")]
    public async Task ScheduledDelivery_InvalidDateOrSlot_Throws(int daysOffset, string slot)
    {
        var (service, db, maKh, maTui) = CreateScenario();
        using var _ = db;

        var req = BaseRequest(maTui);
        req.NgayHenGiao = FixedNow.Date.AddDays(daysOffset);
        req.KhungGioGiao = slot;

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.CheckoutAsync(maKh, req));
    }

    [Fact]
    public async Task GiftMessage_Exceeding200Chars_Throws()
    {
        var (service, db, maKh, maTui) = CreateScenario();
        using var _ = db;

        var req = BaseRequest(maTui);
        req.LaQuaTang = true;
        req.LoiNhanThiep = new string('a', 201);

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.CheckoutAsync(maKh, req));
    }

    [Fact]
    public async Task CancelGiftOrder_PreservesGiftFeeAndMetadata_AndRestoresStock()
    {
        var (service, db, maKh, maTui) = CreateScenario(giftWrapFee: 20000m);
        using var _ = db;

        var req = BaseRequest(maTui);
        req.LaQuaTang = true;
        req.GoiQua = true;
        req.AnGiaTrenPhieu = true;
        req.LoiNhanThiep = "Tặng bạn";
        req.NgayHenGiao = FixedNow.Date.AddDays(1);
        req.KhungGioGiao = DeliverySchedule.Evening;

        var order = await service.CheckoutAsync(maKh, req);
        await service.CancelAsync(maKh, order.MaDonHang);

        var reloaded = await db.DonHangs.AsNoTracking().SingleAsync(x => x.maDH == order.MaDonHang);
        Assert.Equal(OrderStatus.DaHuy, reloaded.trangThai);
        Assert.True(reloaded.laQuaTang);
        Assert.True(reloaded.goiQua);
        Assert.Equal(20000m, reloaded.phiGoiQua);
        Assert.Equal(420000m, reloaded.tongTien);
        Assert.Equal("Tặng bạn", reloaded.loiNhanThiep);
        Assert.Equal(5, (await db.TuiXachs.SingleAsync(x => x.maTui == maTui)).soLuong);
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsNullForOtherCustomer_AntiIdor()
    {
        var (service, db, maKh, maTui) = CreateScenario();
        using var _ = db;

        var order = await service.CheckoutAsync(maKh, BaseRequest(maTui));
        Assert.NotNull(await service.GetByIdAsync(maKh, order.MaDonHang));
        Assert.Null(await service.GetByIdAsync(maKh + 999, order.MaDonHang));
    }
}
