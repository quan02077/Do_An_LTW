using DoAnLTW.Models;
using DoAnLTW.Services;
using DoAnLTW.Tests.TestHelpers;
using Xunit;

namespace DoAnLTW.Tests.Services;

public class GiftOccasionTests
{
    [Fact]
    public async Task CatalogFiltersProductsByOccasionAndShowsDetailLabels()
    {
        using var db = TestDbContextFactory.Create();
        var occasion = new DipTang { Ten = "Sinh nhật", Slug = "sinh-nhat" };
        db.DipTangs.Add(occasion);
        db.LoaiTuis.Add(new LoaiTui { maLoai = 1, tenLoai = "Túi đeo vai" });
        db.ThuongHieus.Add(new ThuongHieu { maThuongHieu = 1, tenThuongHieu = "Nhãn" });
        db.TuiXachs.AddRange(
            new TuiXach { maTui = 1, tenTui = "Túi sinh nhật", maLoai = 1, maThuongHieu = 1, donGia = 500000, soLuong = 2, DipTangs = [occasion] },
            new TuiXach { maTui = 2, tenTui = "Túi khác", maLoai = 1, maThuongHieu = 1, donGia = 600000, soLuong = 2 });
        await db.SaveChangesAsync();

        var service = new CatalogService(db, new ProductPricingService());
        var result = await service.GetCatalogAsync(null, null, null, null, null, occasion: "sinh-nhat");
        Assert.Equal(1, result.TotalResults);
        Assert.Equal(1, Assert.Single(result.Products).MaTui);
        Assert.Contains((await service.GetDetailAsync(1))!.Product.DipTangs, x => x.Slug == "sinh-nhat");
    }
}
