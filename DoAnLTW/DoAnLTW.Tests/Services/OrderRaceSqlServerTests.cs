using DoAnLTW.Constants;
using DoAnLTW.Models;
using DoAnLTW.Services;
using DoAnLTW.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace DoAnLTW.Tests.Services;

/// <summary>R1: các cuộc đua đặt/hủy/báo chuyển khoản trên SQL Server thật (cần BASAU_TEST_SQLSERVER_MASTER).</summary>
public class OrderRaceSqlServerTests
{
    private const int Rounds = 20;

    [SqlServerFact]
    public async Task TwoCustomersBuyLastItem_ExactlyOneWins_LoserGetsFriendlyMessage()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();
        for (var round = 0; round < Rounds; round++)
        {
            var product = await env.AddProductAsync(stock: 1);
            var a = await env.AddCustomerAsync();
            var b = await env.AddCustomerAsync();
            await env.AddToCartAsync(a, product);
            await env.AddToCartAsync(b, product);

            var results = await SqlServerRaceDb.RaceAsync(
                () => env.CheckoutAsync(a, SqlServerRaceDb.Request([product])),
                () => env.CheckoutAsync(b, SqlServerRaceDb.Request([product])));

            Assert.Single(results, r => r.Order is not null);
            var loser = Assert.Single(results, r => r.Order is null).Error;
            Assert.IsType<InvalidOperationException>(loser);
            Assert.Contains("giỏ hàng", loser!.Message);
            Assert.Equal(0, await env.StockAsync(product));
            await using var ctx = env.NewContext();
            Assert.Equal(1, await ctx.ChiTietDonHangs.CountAsync(x => x.maTui == product));
        }
    }

    [SqlServerFact]
    public async Task TenCustomersBuyThreeItems_ExactlyThreeSucceed_SevenGetOutOfStock()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();
        for (var round = 0; round < 10; round++)
        {
            var product = await env.AddProductAsync(stock: 3);
            var customers = new List<int>();
            for (var i = 0; i < 10; i++)
            {
                var c = await env.AddCustomerAsync();
                await env.AddToCartAsync(c, product);
                customers.Add(c);
            }

            var results = await SqlServerRaceDb.RaceAsync(
                customers.Select(c => (Func<Task<(DoAnLTW.ViewModels.OrderViewModel?, Exception?)>>)(
                    async () => await env.CheckoutAsync(c, SqlServerRaceDb.Request([product])))).ToArray());

            Assert.Equal(3, results.Count(r => r.Item1 is not null));
            var errors = results.Where(r => r.Item1 is null).Select(r => r.Item2).ToList();
            Assert.Equal(7, errors.Count);
            Assert.All(errors, e => Assert.IsType<InvalidOperationException>(e));
            Assert.Equal(0, await env.StockAsync(product));
        }
    }

    [SqlServerFact]
    public async Task DoubleClick_SameCart_CreatesExactlyOneOrder()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();
        for (var round = 0; round < Rounds; round++)
        {
            var product = await env.AddProductAsync(stock: 10);
            var customer = await env.AddCustomerAsync();
            await env.AddToCartAsync(customer, product, 2);

            var results = await SqlServerRaceDb.RaceAsync(
                () => env.CheckoutAsync(customer, SqlServerRaceDb.Request([product])),
                () => env.CheckoutAsync(customer, SqlServerRaceDb.Request([product])));

            Assert.Single(results, r => r.Order is not null);
            Assert.IsType<InvalidOperationException>(Assert.Single(results, r => r.Order is null).Error);
            Assert.Equal(8, await env.StockAsync(product));
            await using var ctx = env.NewContext();
            Assert.Equal(1, await ctx.DonHangs.CountAsync(x => x.maKH == customer));
        }
    }

    [SqlServerFact]
    public async Task OneTimeCodes_TwoTabsSameCustomer_CodeUsedOnce()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();
        var clock = new MutableClock(new DateTimeOffset(2026, 6, 15, 3, 0, 0, TimeSpan.Zero));
        await using (var setup = env.NewContext())
        {
            setup.KhuyenMais.Add(new KhuyenMai
            {
                tenKM = "Mã chiến dịch", phanTramGiam = 10, maGiamGia = "RACE10", trangThai = true,
                ngayBatDau = new DateTime(2026, 6, 1), ngayKetThuc = new DateTime(2026, 6, 30)
            });
            await setup.SaveChangesAsync();
        }

        foreach (var code in new[] { BirthdayOffer.Code, "RACE10" })
        {
            for (var round = 0; round < Rounds; round++)
            {
                var customer = await env.AddCustomerAsync(birthday: new DateTime(1995, 6, 1));
                var p1 = await env.AddProductAsync(stock: 5);
                var p2 = await env.AddProductAsync(stock: 5);
                await env.AddToCartAsync(customer, p1);
                await env.AddToCartAsync(customer, p2);

                // hai tab, mỗi tab đặt một sản phẩm khác nhau trong giỏ nhưng cùng mã dùng một lần
                var results = await SqlServerRaceDb.RaceAsync(
                    () => env.CheckoutAsync(customer, SqlServerRaceDb.Request([p1], code: code), time: clock),
                    () => env.CheckoutAsync(customer, SqlServerRaceDb.Request([p2], code: code), time: clock));

                Assert.Single(results, r => r.Order is not null);
                Assert.IsType<InvalidOperationException>(Assert.Single(results, r => r.Order is null).Error);
                await using var ctx = env.NewContext();
                Assert.Equal(1, await ctx.DonHangs.CountAsync(x => x.maKH == customer && x.maGiamGia == code));
            }
        }
    }

    [SqlServerFact]
    public async Task CustomerCancelAndAdminCancel_RestoreStockExactlyOnce()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();
        for (var round = 0; round < Rounds; round++)
        {
            var product = await env.AddProductAsync(stock: 5);
            var customer = await env.AddCustomerAsync();
            await env.AddToCartAsync(customer, product, 2);
            var order = (await env.CheckoutAsync(customer, SqlServerRaceDb.Request([product]))).Order!;
            Assert.Equal(3, await env.StockAsync(product));
            env.Notifications.Invocations.Clear();

            var results = await SqlServerRaceDb.RaceAsync(
                async () =>
                {
                    await using var ctx = env.NewContext();
                    try { await env.Orders(ctx).CancelAsync(customer, order.MaDonHang); return (true, (string?)null); }
                    catch (Exception e) when (e is InvalidOperationException) { return (false, e.Message); }
                },
                async () =>
                {
                    await using var ctx = env.NewContext();
                    var r = await env.AdminOrders(ctx).UpdateStatusAsync(order.MaDonHang, OrderStatus.DaHuy);
                    return (r.Success, r.Error);
                });

            Assert.Single(results, r => r.Item1);
            Assert.Contains("hủy", Assert.Single(results, r => !r.Item1).Item2!, StringComparison.OrdinalIgnoreCase);
            Assert.Equal(5, await env.StockAsync(product));
            Assert.Equal(OrderStatus.DaHuy, (await env.OrderAsync(order.MaDonHang)).trangThai);
            // đúng một thông báo cho đúng một thay đổi
            Assert.Equal(1,
                env.Notifications.Invocations.Count(i => i.Method.Name is nameof(INotificationService.NotifyOrderCancelledByCustomerAsync)
                    or nameof(INotificationService.NotifyOrderStatusChangedAsync)));
        }
    }

    [SqlServerFact]
    public async Task TransferReportVersusCustomerCancel_ConsistentState()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();
        var cancelled = 0;
        var reported = 0;
        for (var round = 0; round < Rounds; round++)
        {
            var product = await env.AddProductAsync(stock: 4);
            var customer = await env.AddCustomerAsync();
            await env.AddToCartAsync(customer, product);
            var order = (await env.CheckoutAsync(customer, SqlServerRaceDb.Request([product], PaymentMethod.ChuyenKhoan))).Order!;

            var results = await SqlServerRaceDb.RaceAsync(
                async () =>
                {
                    await using var ctx = env.NewContext();
                    try { await env.Orders(ctx).ConfirmTransferredAsync(customer, order.MaDonHang); return (Op: "report", Ok: true); }
                    catch (InvalidOperationException) { return (Op: "report", Ok: false); }
                },
                async () =>
                {
                    await using var ctx = env.NewContext();
                    try { await env.Orders(ctx).CancelAsync(customer, order.MaDonHang); return (Op: "cancel", Ok: true); }
                    catch (InvalidOperationException) { return (Op: "cancel", Ok: false); }
                });

            Assert.Equal(1, results.Count(r => r.Ok));
            var final = await env.OrderAsync(order.MaDonHang);
            if (results.Single(r => r.Ok).Op == "cancel")
            {
                cancelled++;
                Assert.Equal(OrderStatus.DaHuy, final.trangThai);
                Assert.Equal(PaymentStatus.ChuaThanhToan, final.trangThaiThanhToan);
                Assert.Equal(4, await env.StockAsync(product));
            }
            else
            {
                reported++;
                Assert.Equal(OrderStatus.ChoDuyet, final.trangThai);
                Assert.Equal(PaymentStatus.ChoXacNhan, final.trangThaiThanhToan);
                Assert.Equal(3, await env.StockAsync(product));
            }
        }
        Assert.Equal(Rounds, cancelled + reported);
    }
}
