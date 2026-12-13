using DoAnLTW.Models;
using DoAnLTW.Services;
using DoAnLTW.Tests.TestHelpers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Moq;
using Xunit;

namespace DoAnLTW.Tests.Services;

public class TradeInTests
{
    private static TradeInService Create(DoAnLTW.Data.DbContext_TuiXach db) =>
        new(db, Mock.Of<IWebHostEnvironment>(x => x.ContentRootPath == Path.GetTempPath()));

    private static TradeInInput Input() => new() { LoaiTui = "Tote", ThuongHieu = "Pedro", Hang = "Cao cấp", TinhTrang = "B" };

    [Fact]
    public async Task Create_EstimatesFromPriceTable_AndRejectsUnknownTier()
    {
        using var db = TestDbContextFactory.Create();
        db.BangGiaThuCus.Add(new BangGiaThuCu { Hang = "Cao cấp", TinhTrang = "B", GiaThu = 900000 });
        await db.SaveChangesAsync();
        var service = Create(db);
        Assert.True((await service.CreateAsync(1, Input())).Success);
        var saved = await db.YeuCauThuCus.SingleAsync();
        Assert.Equal(900000, saved.GiaUocTinh);
        Assert.Equal(16, saved.MaTra.Length);
        Assert.False((await service.CreateAsync(1, new TradeInInput { LoaiTui = "x", ThuongHieu = "y", Hang = "Lạ", TinhTrang = "B" })).Success);
        Assert.False((await service.CreateAsync(1, new TradeInInput { LoaiTui = "x", ThuongHieu = "y", Hang = "Phổ thông", TinhTrang = "A" })).Success); // chưa có giá
    }

    [Fact]
    public async Task Create_RejectsFakeImage()
    {
        using var db = TestDbContextFactory.Create();
        db.BangGiaThuCus.Add(new BangGiaThuCu { Hang = "Cao cấp", TinhTrang = "B", GiaThu = 900000 });
        await db.SaveChangesAsync();
        var data = new byte[] { 1, 2, 3, 4 };
        var input = Input();
        input.Anh = [new FormFile(new MemoryStream(data), 0, data.Length, "Anh", "x.png")];
        Assert.False((await Create(db).CreateAsync(1, input)).Success);
        Assert.Empty(db.YeuCauThuCus);
    }

    [Fact]
    public async Task Lookup_OnlyReturnsOwnRequests()
    {
        using var db = TestDbContextFactory.Create();
        db.KhachHangs.Add(new KhachHang { maKH = 1, hoTen = "A", sdt = "0900000001" });
        db.YeuCauThuCus.Add(new YeuCauThuCu { MaTra = "ABCDEF0123456789", MaKH = 1, LoaiTui = "x", ThuongHieu = "y", Hang = "Cao cấp", TinhTrang = "A" });
        await db.SaveChangesAsync();
        var service = Create(db);
        Assert.NotNull(await service.GetByCodeAsync(1, "abcdef0123456789"));
        Assert.Null(await service.GetByCodeAsync(2, "ABCDEF0123456789"));
    }

    [SqlServerFact]
    public async Task TwoStaffApprovingSameRequest_OnlyOneWins_AndVoucherIssuedOnce()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();
        var customer = await env.AddCustomerAsync();
        int id;
        await using (var setup = env.NewContext())
        {
            var r = new YeuCauThuCu { MaTra = "AAAAAAAAAAAAAAAA", MaKH = customer, LoaiTui = "x", ThuongHieu = "y", Hang = "Cao cấp", TinhTrang = "A", GiaUocTinh = 100000 };
            setup.YeuCauThuCus.Add(r); await setup.SaveChangesAsync(); id = r.Id;
        }
        var results = await SqlServerRaceDb.RaceAsync(
            async () => { await using var db = env.NewContext(); return await Create(db).ApproveAsync(id, 100000, "a"); },
            async () => { await using var db = env.NewContext(); return await Create(db).ApproveAsync(id, 120000, "b"); });
        Assert.Single(results, x => x);
    }

    [SqlServerFact]
    public async Task Voucher_UsedByTwoOrdersAtOnce_OnlyOneSucceeds_AndCancelReleasesIt()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();
        var customer = await env.AddCustomerAsync();
        var product = await env.AddProductAsync(10, 1_000_000m);
        await env.AddToCartAsync(customer, product, 1);
        await using (var setup = env.NewContext())
        {
            setup.YeuCauThuCus.Add(new YeuCauThuCu { MaTra = "BBBBBBBBBBBBBBBB", MaKH = customer, LoaiTui = "x", ThuongHieu = "y", Hang = "Cao cấp", TinhTrang = "A",
                TrangThai = YeuCauThuCu.TrangThaiDaDuyet, GiaChot = 300000, MaVoucher = "TC-0000AAAA", HanVoucher = DateTime.UtcNow.AddDays(30) });
            await setup.SaveChangesAsync();
        }
        var results = await SqlServerRaceDb.RaceAsync(
            () => env.CheckoutAsync(customer, SqlServerRaceDb.Request([product], code: "TC-0000AAAA")),
            () => env.CheckoutAsync(customer, SqlServerRaceDb.Request([product], code: "TC-0000AAAA")));
        var winners = results.Where(x => x.Order is not null).ToList();
        Assert.Single(winners);
        Assert.Equal(1_000_000m - 300000m, (await env.OrderAsync(winners[0].Order!.MaDonHang)).tongTien);
        await using (var db = env.NewContext())
            Assert.True((await env.AdminOrders(db).UpdateStatusAsync(winners[0].Order!.MaDonHang, OrderStatus.DaHuy)).Success);
        await using var verify = env.NewContext();
        var v = await verify.YeuCauThuCus.SingleAsync(x => x.MaVoucher == "TC-0000AAAA");
        Assert.Equal(YeuCauThuCu.TrangThaiDaDuyet, v.TrangThai);
        Assert.Null(v.MaDHSuDung);
    }
}
