using DoAnLTW.Models;
using DoAnLTW.Services;
using DoAnLTW.ViewModels;
using Microsoft.EntityFrameworkCore;
using DoAnLTW.Constants;

namespace DoAnLTW.Tests;

public class CartOrderServiceTests
{
    private static (Data.DbContext_TuiXach Db, CartService Cart, OrderService Orders) Create()
    {
        var db = LegacyTestHelpers.CreateInMemoryDbContext();
        db.TuiXachs.AddRange(
            new TuiXach { maTui = 1, tenTui = "A", maThuongHieu = 1, maLoai = 1, donGia = 100, soLuong = 5 },
            new TuiXach { maTui = 2, tenTui = "B", maThuongHieu = 1, maLoai = 1, donGia = 200, soLuong = 8 });
        db.SaveChanges();
        var pricing = new ProductPricingService();
        return (db, new CartService(db, pricing), new OrderService(db, pricing, Moq.Mock.Of<INotificationService>(), Moq.Mock.Of<IOrderEmailQueue>(), Microsoft.Extensions.Logging.Abstractions.NullLogger<OrderService>.Instance));
    }

    private static CheckoutViewModel Request(params int[] ids) => new()
    {
        SelectedMaTui = ids.ToList(), TenNguoiNhan = "Test", SdtNguoiNhan = "0901234567",
        DiaChiNhan = "HCM", PhuongThucThanhToan = PaymentMethod.COD
    };

    [Fact]
    public async Task Checkout_QuantityAboveCurrentStock_IsRejected()
    {
        var (db, cart, orders) = Create();
        using (db)
        {
            await cart.AddAsync(1, new() { MaTui = 1, SoLuong = 4 });
            (await db.TuiXachs.FindAsync(1))!.soLuong = 3;
            await db.SaveChangesAsync();
            await Assert.ThrowsAsync<InvalidOperationException>(() => orders.CheckoutAsync(1, Request(1)));
            Assert.Empty(db.DonHangs);
            Assert.Equal(3, (await db.TuiXachs.FindAsync(1))!.soLuong);
        }
    }

    [Fact]
    public async Task Checkout_Success_DeductsExactQuantity()
    {
        var (db, cart, orders) = Create();
        using (db)
        {
            await cart.AddAsync(1, new() { MaTui = 1, SoLuong = 3 });
            await orders.CheckoutAsync(1, Request(1));
            Assert.Equal(2, (await db.TuiXachs.FindAsync(1))!.soLuong);
            Assert.Single(db.DonHangs);
        }
    }

    [Fact]
    public async Task Cancel_Success_RestoresExactQuantity()
    {
        var (db, cart, orders) = Create();
        using (db)
        {
            await cart.AddAsync(1, new() { MaTui = 1, SoLuong = 3 });
            var order = await orders.CheckoutAsync(1, Request(1));
            await orders.CancelAsync(1, order.MaDonHang);
            Assert.Equal(5, (await db.TuiXachs.FindAsync(1))!.soLuong);
        }
    }

    [Fact]
    public async Task Cart_AddUpdateRemove_ChangesOnlyRequestedItem()
    {
        var (db, cart, _) = Create(); using (db)
        {
            await cart.AddAsync(1, new() { MaTui = 1, SoLuong = 2 });
            var added = await cart.AddAsync(1, new() { MaTui = 1, SoLuong = 1 });
            Assert.Equal(3, Assert.Single(added.Items).SoLuong);
            Assert.Equal(300, added.TongTien);
            var updated = await cart.UpdateAsync(1, 1, new() { SoLuong = 4 });
            Assert.Equal(4, Assert.Single(updated.Items).SoLuong);
            Assert.Empty((await cart.RemoveAsync(1, 1)).Items);
            Assert.Empty(db.ChiTietGioHangs);
        }
    }

    [Theory]
    [InlineData(0)] [InlineData(-1)] [InlineData(100)] [InlineData(6)]
    public async Task Cart_AddRejectsInvalidOrExcessQuantity(int quantity)
    {
        var (db, cart, _) = Create(); using (db)
        {
            await Assert.ThrowsAsync<InvalidOperationException>(() => cart.AddAsync(1, new() { MaTui = 1, SoLuong = quantity }));
            Assert.Empty(db.ChiTietGioHangs);
        }
    }

    [Theory]
    [InlineData(0)] [InlineData(100)] [InlineData(6)]
    public async Task Cart_UpdateRejectsInvalidOrExcessQuantity(int quantity)
    {
        var (db, cart, _) = Create(); using (db)
        {
            await cart.AddAsync(1, new() { MaTui = 1, SoLuong = 2 });
            await Assert.ThrowsAsync<InvalidOperationException>(() => cart.UpdateAsync(1, 1, new() { SoLuong = quantity }));
            Assert.Equal(2, (await cart.GetAsync(1)).Items.Single().SoLuong);
        }
    }

    [Fact]
    public async Task Cart_AddRejectsCumulativeQuantityAboveStock()
    {
        var (db, cart, _) = Create(); using (db)
        {
            await cart.AddAsync(1, new() { MaTui = 1, SoLuong = 4 });
            await Assert.ThrowsAsync<InvalidOperationException>(() => cart.AddAsync(1, new() { MaTui = 1, SoLuong = 2 }));
            Assert.Equal(4, Assert.Single((await cart.GetAsync(1)).Items).SoLuong);
        }
    }

    [Fact]
    public async Task Checkout_OnlySelected_PreservesOtherCartItemAndPurchasePrice()
    {
        var (db, cart, orders) = Create(); using (db)
        {
            await cart.AddAsync(1, new() { MaTui = 1, SoLuong = 2 });
            await cart.AddAsync(1, new() { MaTui = 2, SoLuong = 1 });
            var order = await orders.CheckoutAsync(1, Request(1, 1));
            Assert.Equal(200, order.TongTien);
            Assert.Equal(2, Assert.Single(order.Items).SoLuong);
            Assert.Equal(3, (await db.TuiXachs.FindAsync(1))!.soLuong);
            Assert.Equal(8, (await db.TuiXachs.FindAsync(2))!.soLuong);
            Assert.Equal(2, Assert.Single((await cart.GetAsync(1)).Items).MaTui);
            Assert.Equal(100, Assert.Single(db.ChiTietDonHangs).donGia);
            (await db.TuiXachs.FindAsync(1))!.donGia = 150;
            await db.SaveChangesAsync();
            Assert.Equal(100, Assert.Single((await orders.GetHistoryAsync(1)).Single().Items).DonGia);
        }
    }

    [Theory]
    [InlineData(0, 0)] [InlineData(1, 2)] [InlineData(2, 1)] [InlineData(3, 1)] [InlineData(4, 1)]
    public async Task Checkout_FailureDoesNotCreateOrderOrReduceStock(int scenario, int selected)
    {
        var (db, cart, orders) = Create(); using (db)
        {
            if (scenario != 0) await cart.AddAsync(1, new() { MaTui = 1, SoLuong = 2 });
            if (scenario == 3) (await db.TuiXachs.FindAsync(1))!.soLuong = 1;
            var request = Request(selected);
            if (scenario == 2) request.PhuongThucThanhToan = "invalid";
            if (scenario == 4) request.SelectedMaTui.Add(2);
            await Assert.ThrowsAsync<InvalidOperationException>(() => orders.CheckoutAsync(1, request));
            Assert.Empty(db.DonHangs);
            Assert.Empty(db.ChiTietDonHangs);
            Assert.Equal(scenario == 3 ? 1 : 5, (await db.TuiXachs.FindAsync(1))!.soLuong);
        }
    }

    [Fact]
    public async Task Cancel_PendingOrderRestoresStockExactlyOnce()
    {
        var (db, cart, orders) = Create(); using (db)
        {
            await cart.AddAsync(1, new() { MaTui = 1, SoLuong = 2 });
            var order = await orders.CheckoutAsync(1, Request(1));
            await orders.CancelAsync(1, order.MaDonHang);
            Assert.Equal(OrderStatus.DaHuy, Assert.Single(db.DonHangs).trangThai);
            Assert.Equal(5, (await db.TuiXachs.FindAsync(1))!.soLuong);
            await Assert.ThrowsAsync<InvalidOperationException>(() => orders.CancelAsync(1, order.MaDonHang));
            Assert.Equal(5, (await db.TuiXachs.FindAsync(1))!.soLuong);
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(99.5)]
    public async Task Checkout_BankTransferRejectsInvalidQrAmount(decimal amount)
    {
        var (db, cart, orders) = Create();
        using (db)
        {
            var product = (await db.TuiXachs.FindAsync(1))!;
            product.donGia = amount;
            await db.SaveChangesAsync();
            await cart.AddAsync(1, new() { MaTui = 1, SoLuong = 1 });
            var request = Request(1);
            request.PhuongThucThanhToan = PaymentMethod.ChuyenKhoan;

            await Assert.ThrowsAsync<InvalidOperationException>(() => orders.CheckoutAsync(1, request));
            db.ChangeTracker.Clear();
            Assert.Empty(db.DonHangs);
            Assert.Equal(5, (await db.TuiXachs.FindAsync(1))!.soLuong);
            Assert.Single(db.ChiTietGioHangs);
        }
    }

    [Fact]
    public async Task Cancel_OtherCustomerOrNonPendingOrderIsRejected()
    {
        var (db, cart, orders) = Create(); using (db)
        {
            await cart.AddAsync(1, new() { MaTui = 1, SoLuong = 1 });
            var order = await orders.CheckoutAsync(1, Request(1));
            await Assert.ThrowsAsync<KeyNotFoundException>(() => orders.CancelAsync(2, order.MaDonHang));
            Assert.Equal(4, (await db.TuiXachs.FindAsync(1))!.soLuong);
            Assert.Equal(OrderStatus.ChoDuyet, Assert.Single(db.DonHangs).trangThai);
            Assert.Empty(await orders.GetHistoryAsync(2));
            Assert.Single(await orders.GetHistoryAsync(1));
            Assert.Single(db.DonHangs).trangThai = OrderStatus.DangGiao;
            await db.SaveChangesAsync();
            await Assert.ThrowsAsync<InvalidOperationException>(() => orders.CancelAsync(1, order.MaDonHang));
            Assert.Equal(4, (await db.TuiXachs.FindAsync(1))!.soLuong);
        }
    }

    [Theory]
    [InlineData(PaymentStatus.ChoXacNhan)]
    [InlineData(PaymentStatus.DaThanhToan)]
    public async Task Cancel_ReportedOrPaidTransfer_PreservesStock(string payment)
    {
        var (db, cart, orders) = Create();
        using (db)
        {
            await cart.AddAsync(1, new() { MaTui = 1, SoLuong = 2 });
            var request = Request(1);
            request.PhuongThucThanhToan = PaymentMethod.ChuyenKhoan;
            var order = await orders.CheckoutAsync(1, request);
            db.DonHangs.Single().trangThaiThanhToan = payment;
            await db.SaveChangesAsync();
            await Assert.ThrowsAsync<InvalidOperationException>(() => orders.CancelAsync(1, order.MaDonHang));
            db.ChangeTracker.Clear();
            Assert.Equal(OrderStatus.ChoDuyet, db.DonHangs.Single().trangThai);
            Assert.Equal(3, (await db.TuiXachs.FindAsync(1))!.soLuong);
        }
    }

    [Fact]
    public async Task Checkout_HighSpendingCustomer_DoesNotOverrideRevokedVip()
    {
        var (db, cart, orders) = Create(); using (db)
        {
            db.KhachHangs.Add(new KhachHang { maKH = 1, maTK = 1, hoTen = "Buyer", isVip = false });
            var product = await db.TuiXachs.FindAsync(1);
            product!.donGia = 6_000_000;
            await db.SaveChangesAsync();
            await cart.AddAsync(1, new() { MaTui = 1, SoLuong = 1 });

            var order = await orders.CheckoutAsync(1, Request(1));

            Assert.Equal(6_000_000, order.TongTien);
            Assert.False((await db.KhachHangs.SingleAsync()).isVip);
        }
    }
}
