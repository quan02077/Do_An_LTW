using DoAnLTW.Tests.TestHelpers;
using DoAnLTW.Areas.Admin.Controllers;
using DoAnLTW.Areas.Admin.Services;
using DoAnLTW.Areas.Admin.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace DoAnLTW.Tests.Services;

public class StockLedgerSqlServerTests
{
    [Fact]
    public async Task ConcurrentStockChanges_PreserveLedgerSum()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("BASAU_TEST_SQLSERVER_MASTER"))) return;
        await using var fixture = await SqlServerRaceDb.CreateAsync();
        var id = await fixture.AddProductAsync(10);
        var results = await Task.WhenAll(Enumerable.Range(0, 5).Select(async _ =>
        {
            await using var db = fixture.NewContext();
            var product = await db.TuiXachs.SingleAsync(x => x.maTui == id);
            product.soLuong++;
            try { await db.SaveChangesAsync(); return true; }
            catch (DbUpdateConcurrencyException) { return false; }
        }));
        await using var verify = fixture.NewContext();
        var stock = await verify.TuiXachs.Where(x => x.maTui == id).Select(x => x.soLuong).SingleAsync();
        var ledger = await verify.LichSuTonKhos.Where(x => x.MaTui == id).SumAsync(x => x.SoLuongThayDoi);
        Assert.Equal(10 + results.Count(x => x), stock);
        Assert.Equal(stock, ledger);
    }

    [Fact]
    public async Task RepeatedReceiptKey_IncreasesStockOnce()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("BASAU_TEST_SQLSERVER_MASTER"))) return;
        await using var fixture = await SqlServerRaceDb.CreateAsync();
        var id = await fixture.AddProductAsync(4);
        var key = Guid.NewGuid().ToString("N");
        async Task Send()
        {
            await using var db = fixture.NewContext();
            var controller = new InventoryController(new InventoryService(db)) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
            await controller.Receive(new ReceiptInput { RequestKey = key,
                Lines = [new ReceiptLineInput { ProductId = id, Quantity = 3 }] }, default);
        }
        await Send();
        await Send();
        await using var verify = fixture.NewContext();
        Assert.Equal(7, await verify.TuiXachs.Where(x => x.maTui == id).Select(x => x.soLuong).SingleAsync());
        Assert.Equal(1, await verify.PhieuNhapKhos.CountAsync(x => x.MaYeuCau == key));
        Assert.Equal(7, await verify.LichSuTonKhos.Where(x => x.MaTui == id).SumAsync(x => x.SoLuongThayDoi));
    }
}
