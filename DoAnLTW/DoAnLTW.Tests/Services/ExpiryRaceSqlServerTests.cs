using DoAnLTW.Constants;
using DoAnLTW.Services;
using DoAnLTW.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace DoAnLTW.Tests.Services;

/// <summary>R2: tự hủy đơn chuyển khoản quá hạn đua với các bên cùng "nhận" đơn (SQL Server thật).</summary>
public class ExpiryRaceSqlServerTests
{
    private const int Rounds = 20;
    private static readonly DateTimeOffset T0 = DateTimeOffset.UtcNow;

    private static async Task<(int Customer, int Product, int OrderId, MutableClock Clock)> ExpiredOrderAsync(SqlServerRaceDb env, int stock = 3)
    {
        var clock = new MutableClock(T0);
        var product = await env.AddProductAsync(stock);
        var customer = await env.AddCustomerAsync();
        await env.AddToCartAsync(customer, product);
        var order = (await env.CheckoutAsync(customer, SqlServerRaceDb.Request([product], PaymentMethod.ChuyenKhoan), clock)).Order!;
        Assert.Equal(stock - 1, await env.StockAsync(product));
        clock.Advance(TimeSpan.FromMinutes(31));
        env.Notifications.Invocations.Clear();
        return (customer, product, order.MaDonHang, clock);
    }

    private static async Task<int> SweepAsync(SqlServerRaceDb env, MutableClock clock)
    {
        await using var ctx = env.NewContext();
        return await env.Orders(ctx, clock).ExpireUnpaidTransferOrdersAsync(VietnamTime.GetNow(clock));
    }

    [SqlServerFact]
    public async Task TwoSweepsAtOnce_CancelAndRestoreEachOrderOnce()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();
        for (var round = 0; round < Rounds; round++)
        {
            var (_, product, orderId, clock) = await ExpiredOrderAsync(env);
            var counts = await SqlServerRaceDb.RaceAsync(() => SweepAsync(env, clock), () => SweepAsync(env, clock), () => SweepAsync(env, clock));

            Assert.Equal(1, counts.Sum());
            Assert.Equal(3, await env.StockAsync(product));
            Assert.Equal(OrderStatus.DaHuy, (await env.OrderAsync(orderId)).trangThai);
            env.Notifications.Verify(n => n.NotifyOrderStatusChangedAsync(It.IsAny<DoAnLTW.Services.OrderNotification>(), It.IsAny<CancellationToken>()), Times.Once);
        }
    }

    [SqlServerFact]
    public async Task SweepVersusCustomerCancel_ExactlyOneWins_StockRestoredOnce()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();
        for (var round = 0; round < Rounds; round++)
        {
            var (customer, product, orderId, clock) = await ExpiredOrderAsync(env);
            var results = await SqlServerRaceDb.RaceAsync(
                async () => await SweepAsync(env, clock) == 1,
                async () =>
                {
                    await using var ctx = env.NewContext();
                    try { await env.Orders(ctx).CancelAsync(customer, orderId); return true; }
                    catch (InvalidOperationException) { return false; }
                });

            Assert.Equal(1, results.Count(x => x));
            Assert.Equal(3, await env.StockAsync(product));
            Assert.Equal(OrderStatus.DaHuy, (await env.OrderAsync(orderId)).trangThai);
        }
    }

    [SqlServerFact]
    public async Task SweepVersusTransferReport_ConsistentWinner()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();
        var sweepWins = 0;
        for (var round = 0; round < Rounds; round++)
        {
            var (customer, product, orderId, clock) = await ExpiredOrderAsync(env);
            var results = await SqlServerRaceDb.RaceAsync(
                async () => (Op: "sweep", Ok: await SweepAsync(env, clock) == 1),
                async () =>
                {
                    await using var ctx = env.NewContext();
                    try { await env.Orders(ctx).ConfirmTransferredAsync(customer, orderId); return (Op: "report", Ok: true); }
                    catch (InvalidOperationException) { return (Op: "report", Ok: false); }
                });

            Assert.Equal(1, results.Count(x => x.Ok));
            var order = await env.OrderAsync(orderId);
            if (results.Single(x => x.Ok).Op == "sweep")
            {
                sweepWins++;
                Assert.Equal(OrderStatus.DaHuy, order.trangThai);
                Assert.Equal(PaymentStatus.ChuaThanhToan, order.trangThaiThanhToan);
                Assert.Equal(3, await env.StockAsync(product));
            }
            else
            {
                Assert.Equal(OrderStatus.ChoDuyet, order.trangThai);
                Assert.Equal(PaymentStatus.ChoXacNhan, order.trangThaiThanhToan);
                Assert.Equal(2, await env.StockAsync(product));
            }
        }
        Assert.InRange(sweepWins, 0, Rounds);
    }

    [SqlServerFact]
    public async Task SweepVersusAdminConfirmPayment_NeverCancelledAndPaid()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();
        for (var round = 0; round < Rounds; round++)
        {
            var (_, product, orderId, clock) = await ExpiredOrderAsync(env);
            var results = await SqlServerRaceDb.RaceAsync(
                async () => (Op: "sweep", Ok: await SweepAsync(env, clock) == 1),
                async () =>
                {
                    await using var ctx = env.NewContext();
                    return (Op: "confirm", Ok: (await env.AdminOrders(ctx, clock).ConfirmPaymentAsync(orderId)).Success);
                });

            Assert.Equal(1, results.Count(x => x.Ok));
            var order = await env.OrderAsync(orderId);
            if (results.Single(x => x.Ok).Op == "sweep")
            {
                Assert.Equal(OrderStatus.DaHuy, order.trangThai);
                Assert.NotEqual(PaymentStatus.DaThanhToan, order.trangThaiThanhToan);
                Assert.Equal(3, await env.StockAsync(product));
            }
            else
            {
                Assert.Equal(OrderStatus.ChoDuyet, order.trangThai);
                Assert.Equal(PaymentStatus.DaThanhToan, order.trangThaiThanhToan);
                Assert.Equal(2, await env.StockAsync(product));
            }
        }
    }

    [SqlServerFact]
    public async Task SweepVersusAdminCancel_StockRestoredOnce()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();
        for (var round = 0; round < Rounds; round++)
        {
            var (_, product, orderId, clock) = await ExpiredOrderAsync(env);
            var results = await SqlServerRaceDb.RaceAsync(
                async () => await SweepAsync(env, clock) == 1,
                async () =>
                {
                    await using var ctx = env.NewContext();
                    return (await env.AdminOrders(ctx, clock).UpdateStatusAsync(orderId, OrderStatus.DaHuy)).Success;
                });

            Assert.Equal(1, results.Count(x => x));
            Assert.Equal(3, await env.StockAsync(product));
        }
    }

    [SqlServerFact]
    public async Task ExpireBatch_ExternalCheckoutBetweenTwoOrders_DoesNotUseStaleTrackedStock()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();
        var clock = new MutableClock(T0);
        var product = await env.AddProductAsync(stock: 10);
        var c1 = await env.AddCustomerAsync();
        var c2 = await env.AddCustomerAsync();
        var c3 = await env.AddCustomerAsync();
        await env.AddToCartAsync(c1, product, 2);
        await env.AddToCartAsync(c2, product, 3);
        await env.AddToCartAsync(c3, product, 1);

        Assert.NotNull((await env.CheckoutAsync(c1, SqlServerRaceDb.Request([product], PaymentMethod.ChuyenKhoan), clock)).Order);
        Assert.NotNull((await env.CheckoutAsync(c2, SqlServerRaceDb.Request([product], PaymentMethod.ChuyenKhoan), clock)).Order);
        Assert.Equal(5, await env.StockAsync(product));

        clock.Advance(TimeSpan.FromMinutes(31));

        var notified = 0;
        var hooks = new Mock<INotificationService>();
        hooks.Setup(n => n.NotifyOrderStatusChangedAsync(It.IsAny<OrderNotification>(), It.IsAny<CancellationToken>()))
            .Returns(async () =>
            {
                if (Interlocked.Increment(ref notified) == 1)
                {
                    var buy = await env.CheckoutAsync(c3, SqlServerRaceDb.Request([product]), clock);
                    Assert.Null(buy.Error);
                }
            });

        await using var ctx = env.NewContext();
        var svc = new OrderService(ctx, new ProductPricingService(), hooks.Object,
            Mock.Of<IOrderEmailQueue>(), Microsoft.Extensions.Logging.Abstractions.NullLogger<OrderService>.Instance, clock);
        var expired = await svc.ExpireUnpaidTransferOrdersAsync(VietnamTime.GetNow(clock));

        Assert.Equal(2, expired);
        Assert.Equal(9, await env.StockAsync(product));
    }
}
