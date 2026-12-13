using DoAnLTW.Models;
using DoAnLTW.Services;
using DoAnLTW.Tests.TestHelpers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Moq;
using Xunit;

namespace DoAnLTW.Tests.Services;

public class CustomDesignTests
{
    [Fact]
    public async Task RejectsImageWithFakeExtensionBeforeWritingRequest()
    {
        using var db = TestDbContextFactory.Create();
        var data = new byte[] { 1, 2, 3, 4 };
        var file = new FormFile(new MemoryStream(data), 0, data.Length, "AnhThamKhao", "photo.jpg");
        var env = Mock.Of<IWebHostEnvironment>(x => x.ContentRootPath == Path.GetTempPath());
        var service = new CustomDesignService(db, env);
        var result = await service.CreateAsync(1, new CustomDesignInput
        {
            LoaiTui = "Tote", MauSac = "Đỏ", ChatLieu = "Vải", NganSach = 500000,
            AnhThamKhao = [file]
        });
        Assert.False(result.Success);
        Assert.Empty(db.YeuCauThietKes);
    }

    [Fact]
    public async Task TwoStaffCannotBothQuoteSameRequest()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("BASAU_TEST_SQLSERVER_MASTER"))) return;
        await using var testDb = await SqlServerRaceDb.CreateAsync();
        var customerId = await testDb.AddCustomerAsync();
        int id;
        await using (var setup = testDb.NewContext())
        {
            var request = new YeuCauThietKe { MaKH = customerId, LoaiTui = "Tote", MauSac = "Đỏ",
                ChatLieu = "Vải", NganSach = 500000 };
            setup.YeuCauThietKes.Add(request);
            await setup.SaveChangesAsync();
            id = request.Id;
        }
        var env = Mock.Of<IWebHostEnvironment>(x => x.ContentRootPath == Path.GetTempPath());
        async Task<bool> Quote(decimal price)
        {
            await using var ctx = testDb.NewContext();
            return await new CustomDesignService(ctx, env).QuoteAsync(id, price, "Báo giá hợp lệ");
        }
        var outcomes = await SqlServerRaceDb.RaceAsync(() => Quote(600000), () => Quote(700000));
        Assert.Single(outcomes, x => x);
        await using var verify = testDb.NewContext();
        var saved = await verify.YeuCauThietKes.SingleAsync(x => x.Id == id);
        Assert.Equal("Đã báo giá", saved.TrangThai);
        Assert.Contains(saved.GiaBao, new decimal?[] { 600000, 700000 });
    }
}
