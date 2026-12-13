using DoAnLTW.Models;
using DoAnLTW.Services;
using DoAnLTW.Tests.TestHelpers;
using Xunit;

namespace DoAnLTW.Tests.Services;

public class PromotionLimitTests
{
    private static async Task<(SqlServerRaceDb Env, int Product, int Km)> SetupAsync(int perCustomer, int? total, decimal? minimum, int stock = 20)
    {
        var env = await SqlServerRaceDb.CreateAsync();
        var product = await env.AddProductAsync(stock, 500_000m);
        await using var db = env.NewContext();
        var km = new KhuyenMai { tenKM = "Test", phanTramGiam = 10, ngayBatDau = DateTime.Today.AddDays(-1), ngayKetThuc = DateTime.Today.AddDays(5),
            trangThai = true, maGiamGia = "LIMIT10", GioiHanMoiNguoi = perCustomer, TongLuotToiDa = total, DonToiThieu = minimum };
        db.KhuyenMais.Add(km); await db.SaveChangesAsync();
        return (env, product, km.maKM);
    }

    [SqlServerFact]
    public async Task LastTotalSlot_TwoCustomersAtOnce_OnlyOneOrderGetsIt()
    {
        var (env, product, km) = await SetupAsync(1, 1, null);
        await using var _ = env;
        var a = await env.AddCustomerAsync(); var b = await env.AddCustomerAsync();
        await env.AddToCartAsync(a, product); await env.AddToCartAsync(b, product);
        var results = await SqlServerRaceDb.RaceAsync(
            () => env.CheckoutAsync(a, SqlServerRaceDb.Request([product], code: "LIMIT10")),
            () => env.CheckoutAsync(b, SqlServerRaceDb.Request([product], code: "LIMIT10")));
        Assert.Single(results, x => x.Order is not null);
        await using var verify = env.NewContext();
        Assert.Equal(1, verify.KhuyenMaiSuDungs.Count(x => x.MaKM == km));
    }

    [SqlServerFact]
    public async Task PerCustomerLimit_AllowsNTimes_AndCancelReturnsTheUse()
    {
        var (env, product, km) = await SetupAsync(2, null, null);
        await using var _ = env;
        var c = await env.AddCustomerAsync();
        var orders = new List<int>();
        for (var i = 0; i < 2; i++)
        {
            await env.AddToCartAsync(c, product);
            var r = await env.CheckoutAsync(c, SqlServerRaceDb.Request([product], code: "LIMIT10"));
            Assert.NotNull(r.Order); orders.Add(r.Order!.MaDonHang);
        }
        await env.AddToCartAsync(c, product);
        var third = await env.CheckoutAsync(c, SqlServerRaceDb.Request([product], code: "LIMIT10"));
        Assert.Null(third.Order);
        Assert.Contains("lượt", third.Error!.Message);
        await using (var db = env.NewContext())
            Assert.True((await env.AdminOrders(db).UpdateStatusAsync(orders[0], OrderStatus.DaHuy)).Success);
        var fourth = await env.CheckoutAsync(c, SqlServerRaceDb.Request([product], code: "LIMIT10"));
        Assert.NotNull(fourth.Order);
    }

    [SqlServerFact]
    public async Task MinimumOrder_IsEnforced()
    {
        var (env, product, _) = await SetupAsync(1, null, 600_000m);
        await using var _ = env;
        var c = await env.AddCustomerAsync();
        await env.AddToCartAsync(c, product);
        var r = await env.CheckoutAsync(c, SqlServerRaceDb.Request([product], code: "LIMIT10"));
        Assert.Null(r.Order);
        Assert.Contains("đơn từ", r.Error!.Message);
    }
}
