using DoAnLTW.Constants;
using DoAnLTW.Models;
using DoAnLTW.Services;
using DoAnLTW.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace DoAnLTW.Tests.Services;

public class BankWebhookSqlServerRaceTests
{
    private static IConfiguration BuildConfig() =>
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            [BankWebhookService.SecretConfigKey] = "race-secret-key"
        }).Build();

    [SqlServerFact]
    public async Task TwoIdenticalWebhooksInParallel_OnlyOneRecordsAndConfirmsOrder()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();
        for (var round = 0; round < 10; round++)
        {
            var product = await env.AddProductAsync(stock: 5, price: 300000m);
            var customer = await env.AddCustomerAsync();
            await env.AddToCartAsync(customer, product, 1);
            var (order, _) = await env.CheckoutAsync(customer, new DoAnLTW.ViewModels.CheckoutViewModel
            {
                SelectedMaTui = [product],
                TenNguoiNhan = "Race User",
                SdtNguoiNhan = "0901234567",
                DiaChiNhan = "TP.HCM",
                PhuongThucThanhToan = PaymentMethod.ChuyenKhoan
            });
            Assert.NotNull(order);

            var payload = new BankWebhookPayload($"TX-SAME-{round}", order!.TongTien, $"BASAU {order.MaHienThi}");

            var results = await SqlServerRaceDb.RaceAsync(
                async () =>
                {
                    await using var ctx = env.NewContext();
                    var svc = new BankWebhookService(ctx, new Mock<INotificationService>().Object, BuildConfig(), NullLogger<BankWebhookService>.Instance);
                    return await svc.ProcessPayloadAsync(payload);
                },
                async () =>
                {
                    await using var ctx = env.NewContext();
                    var svc = new BankWebhookService(ctx, new Mock<INotificationService>().Object, BuildConfig(), NullLogger<BankWebhookService>.Instance);
                    return await svc.ProcessPayloadAsync(payload);
                });

            Assert.Single(results, r => r.Outcome == "matched");
            Assert.Single(results, r => r.Outcome == "duplicate");

            await using var verify = env.NewContext();
            var dbOrder = await verify.DonHangs.AsNoTracking().SingleAsync(x => x.maDH == order.MaDonHang);
            Assert.Equal(PaymentStatus.DaThanhToan, dbOrder.trangThaiThanhToan);
            Assert.Equal(1, await verify.GiaoDichNganHangs.CountAsync(x => x.MaGiaoDich == payload.TransactionId));
        }
    }

    [SqlServerFact]
    public async Task TwoDifferentWebhooksForSameOrderInParallel_OneMatchesOtherFlagsRefund()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();
        for (var round = 0; round < 10; round++)
        {
            var product = await env.AddProductAsync(stock: 5, price: 300000m);
            var customer = await env.AddCustomerAsync();
            await env.AddToCartAsync(customer, product, 1);
            var (order, _) = await env.CheckoutAsync(customer, new DoAnLTW.ViewModels.CheckoutViewModel
            {
                SelectedMaTui = [product],
                TenNguoiNhan = "Race User",
                SdtNguoiNhan = "0901234567",
                DiaChiNhan = "TP.HCM",
                PhuongThucThanhToan = PaymentMethod.ChuyenKhoan
            });
            Assert.NotNull(order);

            var p1 = new BankWebhookPayload($"TX-DIFF-A-{round}", order!.TongTien, $"BASAU {order.MaHienThi}");
            var p2 = new BankWebhookPayload($"TX-DIFF-B-{round}", order.TongTien, $"BASAU {order.MaHienThi}");

            var results = await SqlServerRaceDb.RaceAsync(
                async () =>
                {
                    await using var ctx = env.NewContext();
                    var svc = new BankWebhookService(ctx, new Mock<INotificationService>().Object, BuildConfig(), NullLogger<BankWebhookService>.Instance);
                    return await svc.ProcessPayloadAsync(p1);
                },
                async () =>
                {
                    await using var ctx = env.NewContext();
                    var svc = new BankWebhookService(ctx, new Mock<INotificationService>().Object, BuildConfig(), NullLogger<BankWebhookService>.Instance);
                    return await svc.ProcessPayloadAsync(p2);
                });

            Assert.Single(results, r => r.Outcome == "matched");
            Assert.Single(results, r => r.Outcome == "refund_required");

            await using var verify = env.NewContext();
            var dbOrder = await verify.DonHangs.AsNoTracking().SingleAsync(x => x.maDH == order.MaDonHang);
            Assert.Equal(PaymentStatus.DaThanhToan, dbOrder.trangThaiThanhToan);
            Assert.True(dbOrder.canHoanTien);
        }
    }

    [SqlServerFact]
    public async Task WebhookRacingCustomerCancel_AlwaysConsistentNeverLosesMoneyOrStock()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();
        for (var round = 0; round < 10; round++)
        {
            var product = await env.AddProductAsync(stock: 2, price: 400000m);
            var customer = await env.AddCustomerAsync();
            await env.AddToCartAsync(customer, product, 1);
            var (order, _) = await env.CheckoutAsync(customer, new DoAnLTW.ViewModels.CheckoutViewModel
            {
                SelectedMaTui = [product],
                TenNguoiNhan = "Race Cancel",
                SdtNguoiNhan = "0901234567",
                DiaChiNhan = "TP.HCM",
                PhuongThucThanhToan = PaymentMethod.ChuyenKhoan
            });
            Assert.NotNull(order);

            var payload = new BankWebhookPayload($"TX-RACE-CANCEL-{round}", order!.TongTien, $"BASAU {order.MaHienThi}");

            var results = await SqlServerRaceDb.RaceAsync(
                async () =>
                {
                    await using var ctx = env.NewContext();
                    var svc = new BankWebhookService(ctx, new Mock<INotificationService>().Object, BuildConfig(), NullLogger<BankWebhookService>.Instance);
                    var r = await svc.ProcessPayloadAsync(payload);
                    return r.Outcome;
                },
                async () =>
                {
                    try
                    {
                        await using var ctx = env.NewContext();
                        var orderSvc = new OrderService(ctx, new ProductPricingService(), new Mock<INotificationService>().Object,
                            new Mock<IOrderEmailQueue>().Object, NullLogger<OrderService>.Instance);
                        await orderSvc.CancelAsync(customer, order.MaDonHang);
                        return "cancelled";
                    }
                    catch (InvalidOperationException)
                    {
                        return "cancel_rejected";
                    }
                });

            await using var verify = env.NewContext();
            var dbOrder = await verify.DonHangs.AsNoTracking().SingleAsync(x => x.maDH == order.MaDonHang);
            var stock = await env.StockAsync(product);

            if (dbOrder.trangThai == OrderStatus.DaHuy)
            {
                Assert.Equal(2, stock);
                Assert.True(dbOrder.canHoanTien);
                Assert.Equal(PaymentStatus.ChuaThanhToan, dbOrder.trangThaiThanhToan);
            }
            else
            {
                Assert.Equal(1, stock);
                Assert.Equal(PaymentStatus.DaThanhToan, dbOrder.trangThaiThanhToan);
            }
        }
    }
}
