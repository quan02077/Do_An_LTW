using DoAnLTW.Models;
using DoAnLTW.Services;
using DoAnLTW.Tests.TestHelpers;
using Xunit;

namespace DoAnLTW.Tests.Services;

public class PromotionLimitTests
{
    [SqlServerFact]
    public async Task FormerTradeInPrefix_UsesOrdinaryPromotionRules()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();
        var product = await env.AddProductAsync(5);
        var customer = await env.AddCustomerAsync();
        await using (var db = env.NewContext())
        {
            db.KhuyenMais.Add(new KhuyenMai { tenKM = "Prefix", maGiamGia = "TC-SAVE",
                phanTramGiam = 10, ngayBatDau = DateTime.Today.AddDays(-1),
                ngayKetThuc = DateTime.Today.AddDays(1), trangThai = true,
                GioiHanMoiNguoi = 1 });
            await db.SaveChangesAsync();
        }
        await env.AddToCartAsync(customer, product);
        var valid = await env.CheckoutAsync(customer, SqlServerRaceDb.Request([product], code: "TC-SAVE"));
        Assert.NotNull(valid.Order);
        Assert.Equal(50_000m, (await env.OrderAsync(valid.Order!.MaDonHang)).soTienGiamGia);
        await env.AddToCartAsync(customer, product);
        var limit = await env.CheckoutAsync(customer, SqlServerRaceDb.Request([product], code: "TC-SAVE"));
        Assert.Null(limit.Order);
        Assert.Contains("đã được sử dụng", limit.Error!.Message);
        var unknown = await env.CheckoutAsync(customer, SqlServerRaceDb.Request([product], code: "TC-UNKNOWN"));
        Assert.Null(unknown.Order);
        Assert.Contains("không hợp lệ", unknown.Error!.Message);
    }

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
