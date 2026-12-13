using DoAnLTW.Constants;
using DoAnLTW.Tests.TestHelpers;
using DoAnLTW.Services;
using Microsoft.EntityFrameworkCore;

namespace DoAnLTW.Tests.Services;

public class WarrantySerialSqlServerTests
{
    [SqlServerFact]
    public async Task CompletingOrderTwice_IssuesOneSerialPerBag()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();
        var product = await env.AddProductAsync(5);
        var customer = await env.AddCustomerAsync();
        await env.AddToCartAsync(customer, product, 2);
        var (order, error) = await env.CheckoutAsync(customer, SqlServerRaceDb.Request([product]));
        Assert.Null(error);
        Assert.NotNull(order);
        await using (var db = env.NewContext())
            Assert.True((await env.AdminOrders(db).UpdateStatusAsync(order.MaDonHang, OrderStatus.DangGiao)).Success);
        var results = await SqlServerRaceDb.RaceAsync(
            async () => { await using var db = env.NewContext(); return await env.AdminOrders(db).UpdateStatusAsync(order.MaDonHang, OrderStatus.HoanTat); },
            async () => { await using var db = env.NewContext(); return await env.AdminOrders(db).UpdateStatusAsync(order.MaDonHang, OrderStatus.HoanTat); });
        Assert.Single(results, x => x.Success);
        await using var verify = env.NewContext();
        var serials = await verify.SerialTuis.Where(x => x.MaDH == order.MaDonHang).ToListAsync();
        Assert.Equal(2, serials.Count);
        Assert.Equal(2, serials.Select(x => x.MaSerial).Distinct().Count());
    }
}
