using DoAnLTW.Constants;
using DoAnLTW.Models;
using DoAnLTW.Services;
using DoAnLTW.Services.Chatbot;
using DoAnLTW.Tests.TestHelpers;
using DoAnLTW.ViewModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace DoAnLTW.Tests.Services;

public class ShippingFeeTests
{
    private static Mock<IStoreSettingsService> MockSettings(decimal freeThreshold = 500000m, decimal giftFee = 20000m)
    {
        var mock = new Mock<IStoreSettingsService>();
        mock.Setup(x => x.GetAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new StoreSettingsSnapshot(
            ShopInfo.Hotline, StoreSettingKeys.DefaultAddress, StoreSettingKeys.DefaultOpeningHours, StoreSettingKeys.DefaultEmail,
            "", "", "", giftFee, freeThreshold, true, "", ""));
        return mock;
    }

    [Fact]
    public async Task CalculateAsync_MatchesDistrictAndAppliesFreeShippingThreshold()
    {
        using var db = TestDbContextFactory.Create();
        db.PhiVanChuyenKhuVucs.AddRange(ShippingFeeService.BuildDefaultSeedZones());
        await db.SaveChangesAsync();

        using var cache = new MemoryCache(new MemoryCacheOptions());
        var svc = new ShippingFeeService(db, cache, MockSettings(freeThreshold: 500000m).Object);

        var q1Under = await svc.CalculateAsync(null, "TP. Hồ Chí Minh", "Quận 1", 300000m);
        Assert.NotNull(q1Under);
        Assert.Equal(20000m, q1Under!.PhiApDung);
        Assert.False(q1Under.MienPhi);

        var q1Free = await svc.CalculateAsync(null, "TP. Hồ Chí Minh", "Quận 1", 500000m);
        Assert.NotNull(q1Free);
        Assert.Equal(0m, q1Free!.PhiApDung);
        Assert.True(q1Free.MienPhi);

        var hanoi = await svc.CalculateAsync(null, "Hà Nội", null, 300000m);
        Assert.NotNull(hanoi);
        Assert.Equal(35000m, hanoi!.PhiApDung);
        Assert.Equal("2 – 3 ngày", hanoi.ThoiGianGiaoDuKien);
    }

    [Fact]
    public async Task Checkout_SnapshotsShippingFee_UnchangedAfterAdminEditsZone()
    {
        using var db = TestDbContextFactory.Create();
        var th = new ThuongHieu { tenThuongHieu = "BrandShip" };
        var lt = new LoaiTui { tenLoai = "ToteShip" };
        db.ThuongHieus.Add(th);
        db.LoaiTuis.Add(lt);
        db.PhiVanChuyenKhuVucs.AddRange(ShippingFeeService.BuildDefaultSeedZones());
        await db.SaveChangesAsync();

        var zone = await db.PhiVanChuyenKhuVucs.FirstAsync(x => x.MaKhuVuc == "HCM-Q1");
        var product = new TuiXach { tenTui = "Túi Ship", maThuongHieu = th.maThuongHieu, maLoai = lt.maLoai, donGia = 300000m, soLuong = 5 };
        var tk = new TaiKhoan { tenDangNhap = "shipbuyer", matKhau = "x", vaiTro = Roles.Customer };
        db.TuiXachs.Add(product);
        db.TaiKhoans.Add(tk);
        await db.SaveChangesAsync();

        var kh = new KhachHang { maTK = tk.maTK, hoTen = "Khách Ship", sdt = "0901234567", diaChi = "12 Lê Lợi" };
        db.KhachHangs.Add(kh);
        await db.SaveChangesAsync();
        var cart = new GioHang { maKH = kh.maKH };
        db.GioHangs.Add(cart);
        await db.SaveChangesAsync();
        db.ChiTietGioHangs.Add(new ChiTietGioHang { maGioHang = cart.maGioHang, maTui = product.maTui, soLuong = 1 });
        await db.SaveChangesAsync();

        using var cache = new MemoryCache(new MemoryCacheOptions());
        var settings = MockSettings(freeThreshold: 500000m, giftFee: 20000m).Object;
        var shippingSvc = new ShippingFeeService(db, cache, settings);
        var orderSvc = new OrderService(db, new ProductPricingService(), new Mock<INotificationService>().Object,
            new Mock<IOrderEmailQueue>().Object, NullLogger<OrderService>.Instance, null, null, settings, shippingSvc);

        var order = await orderSvc.CheckoutAsync(kh.maKH, new CheckoutViewModel
        {
            SelectedMaTui = [product.maTui],
            TenNguoiNhan = "Khách Ship",
            SdtNguoiNhan = "0901234567",
            DiaChiNhan = "12 Lê Lợi, Q.1",
            PhuongThucThanhToan = PaymentMethod.COD,
            KhuVucGiaoId = zone.Id,
            LaQuaTang = true,
            GoiQua = true
        });

        Assert.Equal(20000m, order.PhiVanChuyen);
        Assert.Equal(20000m, order.PhiGoiQua);
        Assert.Equal(340000m, order.TongTien);
        Assert.Equal("TP. Hồ Chí Minh - Quận 1", order.KhuVucGiao);

        await shippingSvc.SaveAsync(new ShippingZoneEditModel
        {
            Id = zone.Id,
            MaKhuVuc = zone.MaKhuVuc,
            TenKhuVuc = zone.TenKhuVuc,
            TinhThanh = zone.TinhThanh,
            QuanHuyen = zone.QuanHuyen,
            PhiShip = 99000m,
            ThoiGianGiaoDuKien = "5 ngày",
            HoatDong = true
        });

        var reloaded = await db.DonHangs.AsNoTracking().SingleAsync(x => x.maDH == order.MaDonHang);
        Assert.Equal(20000m, reloaded.phiVanChuyen);
        Assert.Equal(340000m, reloaded.tongTien);
    }

    [Fact]
    public async Task Chatbot_ShippingIntent_AnswersFromDbZones()
    {
        using var db = TestDbContextFactory.Create();
        db.PhiVanChuyenKhuVucs.AddRange(ShippingFeeService.BuildDefaultSeedZones());
        await db.SaveChangesAsync();

        using var cache = new MemoryCache(new MemoryCacheOptions());
        var settings = MockSettings(freeThreshold: 500000m).Object;
        var shippingSvc = new ShippingFeeService(db, cache, settings);

        var current = new Mock<ICurrentCustomerService>();
        current.Setup(x => x.GetCustomerIdAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        var chat = new ChatBusinessService(db, current.Object, new Mock<IOrderService>().Object,
            NullLogger<ChatBusinessService>.Instance, null, null, settings, shippingSvc);

        var routeDistrict = ChatBusinessRouter.Route("phí ship quận 1 bao nhiêu?", []);
        Assert.NotNull(routeDistrict);
        Assert.Equal("shipping", routeDistrict!.Intent);
        var respDistrict = await chat.AnswerAsync(routeDistrict);
        Assert.Contains("20.000đ", respDistrict.Reply);
        Assert.Contains("Quận 1", respDistrict.Reply);

        var routeGeneral = ChatBusinessRouter.Route("phí vận chuyển thế nào?", []);
        var respGeneral = await chat.AnswerAsync(routeGeneral!);
        Assert.Contains("Nội thành TP.HCM", respGeneral.Reply);
        Assert.Contains("500.000đ", respGeneral.Reply);
    }
}
