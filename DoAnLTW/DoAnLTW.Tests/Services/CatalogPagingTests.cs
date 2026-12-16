using DoAnLTW.Models;
using DoAnLTW.Services;
using DoAnLTW.Tests.TestHelpers;
using Xunit;

namespace DoAnLTW.Tests.Services;

public class CatalogPagingTests
{
    [Fact]
    public async Task PagesHaveStableOrderAndClampInvalidNumbers()
    {
        using var db = TestDbContextFactory.Create();
        db.LoaiTuis.Add(new LoaiTui { maLoai = 1, tenLoai = "Túi" });
        db.ThuongHieus.Add(new ThuongHieu { maThuongHieu = 1, tenThuongHieu = "Nhãn" });
        db.TuiXachs.AddRange(Enumerable.Range(1, 30).Select(i => new TuiXach
        { maTui = i, tenTui = "Túi " + i, maLoai = 1, maThuongHieu = 1, donGia = 100, soLuong = 10 }));
        await db.SaveChangesAsync();
        var service = new CatalogService(db, new ProductPricingService());
        var pages = new List<int>();
        for (var page = 1; page <= 3; page++)
        {
            var result = await service.GetCatalogAsync("Túi", "Nhãn", null, null, "price-asc", page: page);
            Assert.Equal(30, result.TotalResults);
            Assert.Equal(3, result.TotalPages);
            pages.AddRange(result.Products.Select(p => p.MaTui));
        }
        Assert.Equal(Enumerable.Range(1, 30), pages);
        Assert.Equal(1, (await service.GetCatalogAsync(null, null, null, null, null, page: -1)).Page);
        Assert.Equal(3, (await service.GetCatalogAsync(null, null, null, null, null, page: 999)).Page);
    }

    [Fact]
    public async Task RelatedProducts_AreDeterministic_SameCategoryFirstThenById()
    {
        using var db = TestDbContextFactory.Create();
        db.LoaiTuis.AddRange(new LoaiTui { maLoai = 1, tenLoai = "A" }, new LoaiTui { maLoai = 2, tenLoai = "B" });
        db.ThuongHieus.Add(new ThuongHieu { maThuongHieu = 1, tenThuongHieu = "Nhãn" });
        db.TuiXachs.Add(new TuiXach { maTui = 1, tenTui = "Gốc", maLoai = 1, maThuongHieu = 1, donGia = 100, soLuong = 5 });
        db.TuiXachs.AddRange(new[] { 9, 8, 7, 6, 5, 4, 3, 2 }.Select(i => new TuiXach
        { maTui = i, tenTui = "Túi " + i, maLoai = 1, maThuongHieu = 1, donGia = 100, soLuong = 5 }));
        await db.SaveChangesAsync();
        var service = new CatalogService(db, new ProductPricingService());

        var detail = await service.GetDetailAsync(1);

        Assert.NotNull(detail);
        Assert.Equal([2, 3, 4, 5], detail!.RelatedProducts.Select(p => p.MaTui));
    }
}
