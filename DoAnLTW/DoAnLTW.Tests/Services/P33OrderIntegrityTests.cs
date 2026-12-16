using DoAnLTW.Areas.Admin.Services;
using DoAnLTW.Areas.Admin.ViewModels;
using DoAnLTW.Constants;
using DoAnLTW.Data;
using DoAnLTW.Models;
using DoAnLTW.Services;
using DoAnLTW.Tests.TestHelpers;
using DoAnLTW.ViewModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace DoAnLTW.Tests.Services;

public class P33OrderIntegrityTests
{
    private static readonly DateTimeOffset T0 = new(2026, 12, 13, 3, 0, 0, TimeSpan.Zero);

    private static (DbContext_TuiXach Db, MutableClock Clock, OrderService Service, int Product) Create()
    {
        var db = TestDbContextFactory.Create();
        var clock = new MutableClock(T0);
        var product = new TuiXach { tenTui = "Túi", donGia = 500_000, soLuong = 0, maLoai = 1, maThuongHieu = 1 };
        db.TuiXachs.Add(product);
        db.SaveChanges();
        var service = new OrderService(db, new ProductPricingService(), Mock.Of<INotificationService>(),
            Mock.Of<IOrderEmailQueue>(), NullLogger<OrderService>.Instance, clock, new ConfigurationBuilder().Build());
        return (db, clock, service, product.maTui);
    }

    private static int AddOrder(DbContext_TuiXach db, MutableClock clock, int maTui, string pay, int ageMinutes)
    {
        var order = new DonHang
        {
            maKH = 1, ngayDat = VietnamTime.GetNow(clock).AddMinutes(-ageMinutes), tongTien = 500_000, trangThai = OrderStatus.ChoDuyet,
            trangThaiThanhToan = pay, phuongThucThanhToan = PaymentMethod.ChuyenKhoan, diaChiNhan = "HCM", tenNguoiNhan = "A",
            sdtNguoiNhan = "0901234567"
        };
        order.ChiTietDonHangs.Add(new ChiTietDonHang { maTui = maTui, soLuong = 1, donGia = 500_000, thanhTien = 500_000 });
        db.DonHangs.Add(order);
        db.SaveChanges();
        return order.maDH;
    }

    [Fact]
    public void Price_199990With15Percent_IsWholeDong()
    {
        var now = new DateTime(2026, 6, 15, 10, 0, 0);
        var km = new KhuyenMai { maKM = 1, trangThai = true, phanTramGiam = 15, ngayBatDau = now.AddDays(-1), ngayKetThuc = now.AddDays(1) };
        var product = new TuiXach { maTui = 1, donGia = 199_990m, KhuyenMai = km, maKM = 1 };

        var price = new ProductPricingService().GetPrice(product, now);

        Assert.Equal(29_999m, price.SoTienGiam); // 29.998,5 làm tròn ra xa số 0
        Assert.Equal(169_991m, price.DonGiaApDung);
        Assert.True(PaymentViewModel.SoTienHopLe(price.DonGiaApDung));
    }

    [SqlServerFact]
    public async Task BankTransferCheckout_WithFractionalDiscount_Succeeds()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();
        var customer = await env.AddCustomerAsync();
        var product = await env.AddProductAsync(5, 199_990m);
        await using (var db = env.NewContext())
        {
            var km = new KhuyenMai { tenKM = "15", phanTramGiam = 15, ngayBatDau = VietnamTime.Now.Date.AddDays(-1), ngayKetThuc = VietnamTime.Now.Date.AddDays(5), trangThai = true };
            db.KhuyenMais.Add(km);
            await db.SaveChangesAsync();
            (await db.TuiXachs.SingleAsync(x => x.maTui == product)).maKM = km.maKM;
            await db.SaveChangesAsync();
        }
        await env.AddToCartAsync(customer, product);

        var result = await env.CheckoutAsync(customer, SqlServerRaceDb.Request([product], PaymentMethod.ChuyenKhoan));

        Assert.Null(result.Error);
        var order = await env.OrderAsync(result.Order!.MaDonHang);
        Assert.Equal(Math.Truncate(order.tongTien), order.tongTien);
        Assert.True(PaymentViewModel.SoTienHopLe(order.tongTien));
    }

    [Fact]
    public async Task AwaitingConfirmationOrder_IsCancelledAfter24Hours_AndPaidIsNever()
    {
        var (db, clock, service, tui) = Create();
        using var _ = db;
        var stale = AddOrder(db, clock, tui, PaymentStatus.ChoXacNhan, 24 * 60 + 5);
        var fresh = AddOrder(db, clock, tui, PaymentStatus.ChoXacNhan, 23 * 60);
        var paid = AddOrder(db, clock, tui, PaymentStatus.DaThanhToan, 48 * 60);

        var count = await service.ExpireUnpaidTransferOrdersAsync(VietnamTime.GetNow(clock));

        Assert.Equal(1, count);
        db.ChangeTracker.Clear();
        Assert.Equal(OrderStatus.DaHuy, db.DonHangs.Single(x => x.maDH == stale).trangThai);
        Assert.Equal(OrderStatus.ChoDuyet, db.DonHangs.Single(x => x.maDH == fresh).trangThai);
        Assert.Equal(OrderStatus.ChoDuyet, db.DonHangs.Single(x => x.maDH == paid).trangThai);
        Assert.Equal(1, db.TuiXachs.Single(x => x.maTui == tui).soLuong);
    }

    [Fact]
    public async Task ConfirmTransferred_AfterHoldWindow_IsRejected_WithinWindowAccepted()
    {
        var (db, clock, service, tui) = Create();
        using var _ = db;
        var late = AddOrder(db, clock, tui, PaymentStatus.ChuaThanhToan, 31);
        var ok = AddOrder(db, clock, tui, PaymentStatus.ChuaThanhToan, 10);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => service.ConfirmTransferredAsync(1, late));
        Assert.Equal(OrderMessages.ExpiredTransferConfirm, ex.Message);
        await service.ConfirmTransferredAsync(1, ok);

        db.ChangeTracker.Clear();
        Assert.Equal(PaymentStatus.ChuaThanhToan, db.DonHangs.Single(x => x.maDH == late).trangThaiThanhToan);
        Assert.Equal(PaymentStatus.ChoXacNhan, db.DonHangs.Single(x => x.maDH == ok).trangThaiThanhToan);
    }

    [Fact]
    public async Task MarkResolved_KeepsOrderFlagWhileAnotherAbnormalTransactionRemains()
    {
        using var db = TestDbContextFactory.Create();
        var order = new DonHang
        {
            maKH = 1, ngayDat = VietnamTime.Now, tongTien = 500_000, trangThai = OrderStatus.DaHuy, canHoanTien = true,
            trangThaiThanhToan = PaymentStatus.ChuaThanhToan, phuongThucThanhToan = PaymentMethod.ChuyenKhoan,
            diaChiNhan = "HCM", tenNguoiNhan = "A", sdtNguoiNhan = "0901234567"
        };
        db.DonHangs.Add(order);
        db.SaveChanges();
        var first = new GiaoDichNganHang { MaGiaoDich = "A", MaDH = order.maDH, SoTien = 1, NoiDung = "x", TrangThaiXuLy = BankTransactionStatus.CanHoanTien };
        var second = new GiaoDichNganHang { MaGiaoDich = "B", MaDH = order.maDH, SoTien = 1, NoiDung = "x", TrangThaiXuLy = BankTransactionStatus.CanHoanTien };
        db.GiaoDichNganHangs.AddRange(first, second);
        db.SaveChanges();
        var service = new BankWebhookService(db, Mock.Of<INotificationService>(), new ConfigurationBuilder().Build(),
            NullLogger<BankWebhookService>.Instance, new MutableClock(T0));

        Assert.True(await service.MarkResolvedAsync(first.Id));
        db.ChangeTracker.Clear();
        Assert.True(db.DonHangs.Single(x => x.maDH == order.maDH).canHoanTien);

        Assert.True(await service.MarkResolvedAsync(second.Id));
        db.ChangeTracker.Clear();
        Assert.False(db.DonHangs.Single(x => x.maDH == order.maDH).canHoanTien);
    }

    [SqlServerFact]
    public async Task AdminDisablingCode_WhileCheckingOut_NeverAppliesDisabledCode_NoDeadlock()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();
        var product = await env.AddProductAsync(50);
        int km;
        await using (var db = env.NewContext())
        {
            var promo = new KhuyenMai { tenKM = "Mã", maGiamGia = "RACE10", phanTramGiam = 10, ngayBatDau = VietnamTime.Now.Date.AddDays(-1),
                ngayKetThuc = VietnamTime.Now.Date.AddDays(5), trangThai = true };
            db.KhuyenMais.Add(promo);
            await db.SaveChangesAsync();
            km = promo.maKM;
        }

        for (var round = 0; round < 4; round++)
        {
            var customer = await env.AddCustomerAsync();
            await env.AddToCartAsync(customer, product);
            var results = await SqlServerRaceDb.RaceAsync<(bool Applied, Exception? Error)>(
                async () =>
                {
                    var r = await env.CheckoutAsync(customer, SqlServerRaceDb.Request([product], code: "RACE10"));
                    return (r.Order is not null, r.Error);
                },
                async () =>
                {
                    await using var db = env.NewContext();
                    var service = new PromotionService(db);
                    await service.UpdateAsync(km, new PromotionFormViewModel
                    {
                        TenKM = "Mã", MaGiamGia = "RACE10", PhanTramGiam = 10, NgayBatDau = VietnamTime.Now.Date.AddDays(-1),
                        NgayKetThuc = VietnamTime.Now.Date.AddDays(5), TrangThai = false, GioiHanMoiNguoi = 1, SelectedMaTui = []
                    });
                    return (false, null);
                });

            Assert.DoesNotContain(results, r => r.Error is Microsoft.Data.SqlClient.SqlException { Number: 1205 });
            await using var verify = env.NewContext();
            var applied = await verify.KhuyenMaiSuDungs.CountAsync(x => x.MaKM == km);
            var disabled = !(await verify.KhuyenMais.SingleAsync(x => x.maKM == km)).trangThai;
            Assert.True(disabled);
            // đơn nào áp mã thì phải được ghi nhận trước khi mã bị tắt; sau khi tắt không có đơn mới nào áp được
            await env.AddToCartAsync(customer, product);
            var after = await env.CheckoutAsync(customer, SqlServerRaceDb.Request([product], code: "RACE10"));
            Assert.Null(after.Order);
            Assert.Equal(applied, await verify.KhuyenMaiSuDungs.CountAsync(x => x.MaKM == km));

            await using var reset = env.NewContext();
            (await reset.KhuyenMais.SingleAsync(x => x.maKM == km)).trangThai = true;
            await reset.SaveChangesAsync();
        }
    }
}
