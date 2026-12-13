using DoAnLTW.Models;
using DoAnLTW.Services;
using DoAnLTW.Tests.TestHelpers;
using Microsoft.Extensions.Caching.Memory;
using Xunit;

namespace DoAnLTW.Tests.Services;

public class BagFinderTests
{
    private static async Task<DoAnLTW.Data.DbContext_TuiXach> SeedAsync()
    {
        var db = TestDbContextFactory.Create();
        db.LoaiTuis.AddRange(new LoaiTui { maLoai = 1, tenLoai = "Balo" }, new LoaiTui { maLoai = 2, tenLoai = "Clutch" });
        db.ThuongHieus.Add(new ThuongHieu { maThuongHieu = 1, tenThuongHieu = "Natoli" });
        var dip = new DipTang { Slug = "sinh-nhat", Ten = "Sinh nhật" };
        db.TuiXachs.AddRange(
            new TuiXach { maTui = 1, tenTui = "Balo laptop", maLoai = 1, maThuongHieu = 1, donGia = 800000, soLuong = 3, DipTangs = [dip], ThongSo = new ThongSoTui { RongCm = 34, CaoCm = 44 } },
            new TuiXach { maTui = 2, tenTui = "Clutch dự tiệc", maLoai = 2, maThuongHieu = 1, donGia = 1500000, soLuong = 3, ThongSo = new ThongSoTui { RongCm = 22, CaoCm = 12 } },
            new TuiXach { maTui = 3, tenTui = "Balo hết hàng", maLoai = 1, maThuongHieu = 1, donGia = 800000, soLuong = 0 });
        await db.SaveChangesAsync();
        return db;
    }

    [Fact]
    public async Task Find_ScoresByRules_ExplainsWhy_AndSkipsOutOfStock()
    {
        using var db = await SeedAsync();
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var result = await new BagFinderService(db, cache).FindAsync(new BagFinderInput { Occasion = "sinh-nhat", Budget = "500k-1m", Style = "nang-dong", Carry = "laptop13" });
        var top = Assert.Single(result);
        Assert.Equal(1, top.MaTui);
        Assert.Equal(30 + 30 + 25 + 15, top.Diem);
        Assert.Contains(top.LyDo, x => x.Contains("laptop"));
    }

    [Fact]
    public async Task Find_PenalisesTooSmallBagForLaptop()
    {
        using var db = await SeedAsync();
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var result = await new BagFinderService(db, cache).FindAsync(new BagFinderInput { Style = "da-tiec", Carry = "laptop15" });
        Assert.DoesNotContain(result, x => x.MaTui == 2 && x.Diem > 25);
    }

    [Theory]
    [InlineData(null)] [InlineData("")] [InlineData("a")] [InlineData("  b ")]
    public async Task Suggest_RequiresTwoCharacters(string? q)
    {
        using var db = await SeedAsync();
        using var cache = new MemoryCache(new MemoryCacheOptions());
        Assert.Empty(await new BagFinderService(db, cache).SuggestAsync(q));
    }

    [Fact]
    public async Task Suggest_LimitsToEightAndReturnsPlainData()
    {
        using var db = TestDbContextFactory.Create();
        db.LoaiTuis.Add(new LoaiTui { maLoai = 1, tenLoai = "Túi" });
        db.ThuongHieus.Add(new ThuongHieu { maThuongHieu = 1, tenThuongHieu = "N" });
        for (var i = 1; i <= 12; i++) db.TuiXachs.Add(new TuiXach { maTui = i, tenTui = "Túi <b>xinh</b> " + i, maLoai = 1, maThuongHieu = 1, donGia = 1000 * i, soLuong = 1 });
        await db.SaveChangesAsync();
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var result = await new BagFinderService(db, cache).SuggestAsync("xinh");
        Assert.Equal(8, result.Count);
        Assert.All(result, x => Assert.StartsWith("/Catalog/Detail/", x.Url)); // tên giữ nguyên, trình duyệt chèn bằng textContent
    }
}
