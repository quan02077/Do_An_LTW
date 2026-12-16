using DoAnLTW.Areas.Admin.Controllers;
using DoAnLTW.Areas.Admin.Services;
using DoAnLTW.Areas.Admin.ViewModels;
using DoAnLTW.Models;
using DoAnLTW.Services;
using DoAnLTW.Tests.TestHelpers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace DoAnLTW.Tests.Services;

public class StockLedgerCancelSqlServerTests
{
    private static async Task<List<LichSuTonKho>> LedgerForAsync(SqlServerRaceDb env, int maTui)
    {
        await using var ctx = env.NewContext();
        return await ctx.LichSuTonKhos
            .AsNoTracking()
            .Where(x => x.MaTui == maTui)
            .OrderBy(x => x.Id)
            .ToListAsync();
    }

    private static void AssertLedgerInvariants(IReadOnlyList<LichSuTonKho> entries, int initialStock, int currentStock)
    {
        Assert.NotEmpty(entries);
        Assert.Equal("Nhập", entries[0].Loai);
        Assert.Equal(initialStock, entries[0].SoLuongThayDoi);
        Assert.Equal(initialStock, entries[0].TonSau);
        Assert.Null(entries[0].MaDH);
        Assert.Equal(currentStock, entries.Sum(x => x.SoLuongThayDoi));
        Assert.Equal(currentStock - initialStock, entries.Skip(1).Sum(x => x.SoLuongThayDoi));
        Assert.Equal(currentStock, entries[^1].TonSau);
    }

    [SqlServerFact]
    public async Task CustomerCancel_SingleProduct_RecordsSaleAndRefundAndRestoresStock()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();
        var product = await env.AddProductAsync(stock: 10);
        var customer = await env.AddCustomerAsync();
        await env.AddToCartAsync(customer, product, 2);

        var order = (await env.CheckoutAsync(customer, SqlServerRaceDb.Request([product]))).Order!;
        Assert.Equal(8, await env.StockAsync(product));

        await using (var cancelCtx = env.NewContext())
        {
            await env.Orders(cancelCtx).CancelAsync(customer, order.MaDonHang);
        }

        var finalStock = await env.StockAsync(product);
        Assert.Equal(10, finalStock);

        var entries = await LedgerForAsync(env, product);
        Assert.Equal(3, entries.Count);
        AssertLedgerInvariants(entries, initialStock: 10, currentStock: finalStock);

        var sale = entries[1];
        Assert.Equal("Bán", sale.Loai);
        Assert.Equal(-2, sale.SoLuongThayDoi);
        Assert.Equal(8, sale.TonSau);
        Assert.Equal(order.MaDonHang, sale.MaDH);
        Assert.Equal("Đơn hàng", sale.ThamChieu);

        var refund = entries[2];
        Assert.Equal("Hủy hoàn", refund.Loai);
        Assert.Equal(2, refund.SoLuongThayDoi);
        Assert.Equal(10, refund.TonSau);
        Assert.Equal(order.MaDonHang, refund.MaDH);
        Assert.Equal("Đơn hàng", refund.ThamChieu);
    }

    [SqlServerFact]
    public async Task CustomerCancel_MultipleProducts_RecordsIsolatedPairsPerProduct()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();
        var p1 = await env.AddProductAsync(stock: 10);
        var p2 = await env.AddProductAsync(stock: 7);
        var customer = await env.AddCustomerAsync();
        await env.AddToCartAsync(customer, p1, 2);
        await env.AddToCartAsync(customer, p2, 3);

        var order = (await env.CheckoutAsync(customer, SqlServerRaceDb.Request([p1, p2]))).Order!;
        Assert.Equal(8, await env.StockAsync(p1));
        Assert.Equal(4, await env.StockAsync(p2));

        await using (var cancelCtx = env.NewContext())
        {
            await env.Orders(cancelCtx).CancelAsync(customer, order.MaDonHang);
        }

        Assert.Equal(10, await env.StockAsync(p1));
        Assert.Equal(7, await env.StockAsync(p2));

        var entries1 = await LedgerForAsync(env, p1);
        Assert.Equal(3, entries1.Count);
        AssertLedgerInvariants(entries1, initialStock: 10, currentStock: 10);
        Assert.Equal("Bán", entries1[1].Loai);
        Assert.Equal(-2, entries1[1].SoLuongThayDoi);
        Assert.Equal(8, entries1[1].TonSau);
        Assert.Equal(order.MaDonHang, entries1[1].MaDH);
        Assert.Equal("Hủy hoàn", entries1[2].Loai);
        Assert.Equal(2, entries1[2].SoLuongThayDoi);
        Assert.Equal(10, entries1[2].TonSau);
        Assert.Equal(order.MaDonHang, entries1[2].MaDH);

        var entries2 = await LedgerForAsync(env, p2);
        Assert.Equal(3, entries2.Count);
        AssertLedgerInvariants(entries2, initialStock: 7, currentStock: 7);
        Assert.Equal("Bán", entries2[1].Loai);
        Assert.Equal(-3, entries2[1].SoLuongThayDoi);
        Assert.Equal(4, entries2[1].TonSau);
        Assert.Equal(order.MaDonHang, entries2[1].MaDH);
        Assert.Equal("Hủy hoàn", entries2[2].Loai);
        Assert.Equal(3, entries2[2].SoLuongThayDoi);
        Assert.Equal(7, entries2[2].TonSau);
        Assert.Equal(order.MaDonHang, entries2[2].MaDH);

        await using var verify = env.NewContext();
        Assert.Equal(6, await verify.LichSuTonKhos.CountAsync());
    }

    [SqlServerFact]
    public async Task DoubleCancel_Sequential_RestoresStockAndWritesRefundOnce()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();
        var product = await env.AddProductAsync(stock: 9);
        var customer = await env.AddCustomerAsync();
        await env.AddToCartAsync(customer, product, 2);

        var order = (await env.CheckoutAsync(customer, SqlServerRaceDb.Request([product]))).Order!;

        await using (var firstCtx = env.NewContext())
        {
            await env.Orders(firstCtx).CancelAsync(customer, order.MaDonHang);
        }

        await using (var secondCtx = env.NewContext())
        {
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                env.Orders(secondCtx).CancelAsync(customer, order.MaDonHang));
        }

        var finalStock = await env.StockAsync(product);
        Assert.Equal(9, finalStock);

        var entries = await LedgerForAsync(env, product);
        Assert.Equal(3, entries.Count);
        AssertLedgerInvariants(entries, initialStock: 9, currentStock: finalStock);
        Assert.Single(entries, x => x.Loai == "Bán" && x.MaDH == order.MaDonHang && x.SoLuongThayDoi == -2);
        var refund = Assert.Single(entries, x => x.Loai == "Hủy hoàn");
        Assert.Equal(order.MaDonHang, refund.MaDH);
        Assert.Equal(2, refund.SoLuongThayDoi);
        Assert.Equal(9, refund.TonSau);
    }

    [SqlServerFact]
    public async Task DoubleCancel_ConcurrentRace_RestoresStockAndWritesRefundOnce()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();

        for (var round = 0; round < 5; round++)
        {
            var product = await env.AddProductAsync(stock: 10);
            var customer = await env.AddCustomerAsync();
            await env.AddToCartAsync(customer, product, 2);
            var order = (await env.CheckoutAsync(customer, SqlServerRaceDb.Request([product]))).Order!;

            var results = await SqlServerRaceDb.RaceAsync(
                async () =>
                {
                    await using var ctx = env.NewContext();
                    try { await env.Orders(ctx).CancelAsync(customer, order.MaDonHang); return true; }
                    catch (InvalidOperationException) { return false; }
                },
                async () =>
                {
                    await using var ctx = env.NewContext();
                    try { await env.Orders(ctx).CancelAsync(customer, order.MaDonHang); return true; }
                    catch (InvalidOperationException) { return false; }
                });

            Assert.Single(results, r => r);
            Assert.Single(results, r => !r);

            var finalStock = await env.StockAsync(product);
            Assert.Equal(10, finalStock);

            var entries = await LedgerForAsync(env, product);
            Assert.Equal(3, entries.Count);
            AssertLedgerInvariants(entries, initialStock: 10, currentStock: finalStock);
            var refund = Assert.Single(entries, x => x.Loai == "Hủy hoàn");
            Assert.Equal(order.MaDonHang, refund.MaDH);
            Assert.Equal(2, refund.SoLuongThayDoi);
            Assert.Equal(10, refund.TonSau);
        }

        for (var round = 0; round < 5; round++)
        {
            var product = await env.AddProductAsync(stock: 8);
            var customer = await env.AddCustomerAsync();
            await env.AddToCartAsync(customer, product, 3);
            var order = (await env.CheckoutAsync(customer, SqlServerRaceDb.Request([product]))).Order!;

            var results = await SqlServerRaceDb.RaceAsync(
                async () =>
                {
                    await using var ctx = env.NewContext();
                    try { await env.Orders(ctx).CancelAsync(customer, order.MaDonHang); return true; }
                    catch (InvalidOperationException) { return false; }
                },
                async () =>
                {
                    await using var ctx = env.NewContext();
                    return (await env.AdminOrders(ctx).UpdateStatusAsync(order.MaDonHang, OrderStatus.DaHuy)).Success;
                });

            Assert.Single(results, r => r);
            Assert.Single(results, r => !r);

            var finalStock = await env.StockAsync(product);
            Assert.Equal(8, finalStock);

            var entries = await LedgerForAsync(env, product);
            Assert.Equal(3, entries.Count);
            AssertLedgerInvariants(entries, initialStock: 8, currentStock: finalStock);
            var refund = Assert.Single(entries, x => x.Loai == "Hủy hoàn");
            Assert.Equal(order.MaDonHang, refund.MaDH);
            Assert.Equal(3, refund.SoLuongThayDoi);
            Assert.Equal(8, refund.TonSau);
        }
    }

    [SqlServerFact]
    public async Task TwoOrdersSameProduct_CancelledSequentially_AttachRefundToCorrectOrder()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();
        var product = await env.AddProductAsync(stock: 10);
        var c1 = await env.AddCustomerAsync();
        var c2 = await env.AddCustomerAsync();
        await env.AddToCartAsync(c1, product, 2);
        await env.AddToCartAsync(c2, product, 3);

        var order1 = (await env.CheckoutAsync(c1, SqlServerRaceDb.Request([product]))).Order!;
        var order2 = (await env.CheckoutAsync(c2, SqlServerRaceDb.Request([product]))).Order!;
        Assert.Equal(5, await env.StockAsync(product));

        await using (var ctx1 = env.NewContext())
        {
            await env.Orders(ctx1).CancelAsync(c1, order1.MaDonHang);
        }
        await using (var ctx2 = env.NewContext())
        {
            await env.Orders(ctx2).CancelAsync(c2, order2.MaDonHang);
        }

        var finalStock = await env.StockAsync(product);
        Assert.Equal(10, finalStock);

        var entries = await LedgerForAsync(env, product);
        Assert.Equal(5, entries.Count);
        AssertLedgerInvariants(entries, initialStock: 10, currentStock: finalStock);

        Assert.Equal("Bán", entries[1].Loai);
        Assert.Equal(-2, entries[1].SoLuongThayDoi);
        Assert.Equal(8, entries[1].TonSau);
        Assert.Equal(order1.MaDonHang, entries[1].MaDH);

        Assert.Equal("Bán", entries[2].Loai);
        Assert.Equal(-3, entries[2].SoLuongThayDoi);
        Assert.Equal(5, entries[2].TonSau);
        Assert.Equal(order2.MaDonHang, entries[2].MaDH);

        Assert.Equal("Hủy hoàn", entries[3].Loai);
        Assert.Equal(2, entries[3].SoLuongThayDoi);
        Assert.Equal(7, entries[3].TonSau);
        Assert.Equal(order1.MaDonHang, entries[3].MaDH);

        Assert.Equal("Hủy hoàn", entries[4].Loai);
        Assert.Equal(3, entries[4].SoLuongThayDoi);
        Assert.Equal(10, entries[4].TonSau);
        Assert.Equal(order2.MaDonHang, entries[4].MaDH);
    }

    [SqlServerFact]
    public async Task TwoOrdersSameProduct_CancelledOnSameContext_AttachRefundToCorrectOrder()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();
        var product = await env.AddProductAsync(stock: 10);
        var c1 = await env.AddCustomerAsync();
        var c2 = await env.AddCustomerAsync();
        await env.AddToCartAsync(c1, product, 2);
        await env.AddToCartAsync(c2, product, 3);

        var order1 = (await env.CheckoutAsync(c1, SqlServerRaceDb.Request([product]))).Order!;
        var order2 = (await env.CheckoutAsync(c2, SqlServerRaceDb.Request([product]))).Order!;

        await using (var sharedCtx = env.NewContext())
        {
            var orders = env.Orders(sharedCtx);
            await orders.CancelAsync(c1, order1.MaDonHang);
            await orders.CancelAsync(c2, order2.MaDonHang);
        }

        var finalStock = await env.StockAsync(product);
        Assert.Equal(10, finalStock);

        var entries = await LedgerForAsync(env, product);
        Assert.Equal(5, entries.Count);
        AssertLedgerInvariants(entries, initialStock: 10, currentStock: finalStock);

        Assert.Equal("Hủy hoàn", entries[3].Loai);
        Assert.Equal(2, entries[3].SoLuongThayDoi);
        Assert.Equal(7, entries[3].TonSau);
        Assert.Equal(order1.MaDonHang, entries[3].MaDH);

        Assert.Equal("Hủy hoàn", entries[4].Loai);
        Assert.Equal(3, entries[4].SoLuongThayDoi);
        Assert.Equal(10, entries[4].TonSau);
        Assert.Equal(order2.MaDonHang, entries[4].MaDH);
    }

    [SqlServerFact]
    public async Task AdminCancel_UpdatesStatusToCancelled_RecordsRefundAndRestoresStock()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();
        var product = await env.AddProductAsync(stock: 10);
        var customer = await env.AddCustomerAsync();
        await env.AddToCartAsync(customer, product, 2);

        var order1 = (await env.CheckoutAsync(customer, SqlServerRaceDb.Request([product]))).Order!;
        Assert.Equal(8, await env.StockAsync(product));

        await using (var adminCtx = env.NewContext())
        {
            var result = await env.AdminOrders(adminCtx).UpdateStatusAsync(order1.MaDonHang, OrderStatus.DaHuy);
            Assert.True(result.Success, result.Error);
        }

        Assert.Equal(10, await env.StockAsync(product));

        await env.AddToCartAsync(customer, product, 3);
        var order2 = (await env.CheckoutAsync(customer, SqlServerRaceDb.Request([product]))).Order!;
        Assert.Equal(7, await env.StockAsync(product));

        await using (var confirmationCtx = env.NewContext())
            await confirmationCtx.DonHangs.Where(d => d.maDH == order2.MaDonHang)
                .ExecuteUpdateAsync(set => set.SetProperty(d => d.XacNhanThongTinLuc, DateTime.Now));

        await using (var shippingCtx = env.NewContext())
        {
            var ship = await env.AdminOrders(shippingCtx).UpdateStatusAsync(order2.MaDonHang, OrderStatus.DangGiao);
            Assert.True(ship.Success, ship.Error);
        }
        await using (var cancelCtx = env.NewContext())
        {
            var cancel = await env.AdminOrders(cancelCtx).UpdateStatusAsync(order2.MaDonHang, OrderStatus.DaHuy);
            Assert.True(cancel.Success, cancel.Error);
        }

        var finalStock = await env.StockAsync(product);
        Assert.Equal(10, finalStock);

        var entries = await LedgerForAsync(env, product);
        Assert.Equal(5, entries.Count);
        AssertLedgerInvariants(entries, initialStock: 10, currentStock: finalStock);

        Assert.Equal("Bán", entries[1].Loai);
        Assert.Equal(-2, entries[1].SoLuongThayDoi);
        Assert.Equal(8, entries[1].TonSau);
        Assert.Equal(order1.MaDonHang, entries[1].MaDH);

        Assert.Equal("Hủy hoàn", entries[2].Loai);
        Assert.Equal(2, entries[2].SoLuongThayDoi);
        Assert.Equal(10, entries[2].TonSau);
        Assert.Equal(order1.MaDonHang, entries[2].MaDH);
        Assert.Equal("Đơn hàng", entries[2].ThamChieu);

        Assert.Equal("Bán", entries[3].Loai);
        Assert.Equal(-3, entries[3].SoLuongThayDoi);
        Assert.Equal(7, entries[3].TonSau);
        Assert.Equal(order2.MaDonHang, entries[3].MaDH);

        Assert.Equal("Hủy hoàn", entries[4].Loai);
        Assert.Equal(3, entries[4].SoLuongThayDoi);
        Assert.Equal(10, entries[4].TonSau);
        Assert.Equal(order2.MaDonHang, entries[4].MaDH);
        Assert.Equal("Đơn hàng", entries[4].ThamChieu);
    }

    [SqlServerFact]
    public async Task ReceiveInventory_ThenCancelOrder_PreservesEntryTypesAndLedgerSum()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();
        var product = await env.AddProductAsync(stock: 10);
        var customer = await env.AddCustomerAsync();
        await env.AddToCartAsync(customer, product, 2);

        var order = (await env.CheckoutAsync(customer, SqlServerRaceDb.Request([product]))).Order!;
        Assert.Equal(8, await env.StockAsync(product));

        var receiptKey = Guid.NewGuid().ToString("N");
        await using (var receiveCtx = env.NewContext())
        {
            var controller = new InventoryController(new InventoryService(receiveCtx))
            {
                ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
            };
            var actionResult = await controller.Receive(new ReceiptInput
            {
                RequestKey = receiptKey,
                Lines = [new ReceiptLineInput { ProductId = product, Quantity = 5 }]
            }, default);
            Assert.IsType<RedirectToActionResult>(actionResult);
        }
        Assert.Equal(13, await env.StockAsync(product));

        await using (var cancelCtx = env.NewContext())
        {
            await env.Orders(cancelCtx).CancelAsync(customer, order.MaDonHang);
        }

        var finalStock = await env.StockAsync(product);
        Assert.Equal(15, finalStock);

        var entries = await LedgerForAsync(env, product);
        Assert.Equal(4, entries.Count);
        AssertLedgerInvariants(entries, initialStock: 10, currentStock: finalStock);

        Assert.Equal("Bán", entries[1].Loai);
        Assert.Equal(-2, entries[1].SoLuongThayDoi);
        Assert.Equal(8, entries[1].TonSau);
        Assert.Equal(order.MaDonHang, entries[1].MaDH);
        Assert.Equal("Đơn hàng", entries[1].ThamChieu);

        Assert.Equal("Nhập", entries[2].Loai);
        Assert.Equal(5, entries[2].SoLuongThayDoi);
        Assert.Equal(13, entries[2].TonSau);
        Assert.Null(entries[2].MaDH);
        Assert.Equal("Phiếu " + receiptKey, entries[2].ThamChieu);

        Assert.Equal("Hủy hoàn", entries[3].Loai);
        Assert.Equal(2, entries[3].SoLuongThayDoi);
        Assert.Equal(15, entries[3].TonSau);
        Assert.Equal(order.MaDonHang, entries[3].MaDH);
        Assert.Equal("Đơn hàng", entries[3].ThamChieu);
    }
}
