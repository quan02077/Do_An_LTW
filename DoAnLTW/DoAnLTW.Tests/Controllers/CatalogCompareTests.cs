using DoAnLTW.Controllers;
using DoAnLTW.Models;
using DoAnLTW.Services;
using DoAnLTW.Tests.TestHelpers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace DoAnLTW.Tests.Controllers;

public class CatalogCompareTests
{
    [Fact]
    public async Task CompareLimitsToThreeAndLoadsSpecifications()
    {
        using var db = TestDbContextFactory.Create();
        db.LoaiTuis.Add(new LoaiTui { maLoai = 1, tenLoai = "Túi" });
        db.ThuongHieus.Add(new ThuongHieu { maThuongHieu = 1, tenThuongHieu = "Nhãn" });
        db.TuiXachs.AddRange(Enumerable.Range(1, 4).Select(i => new TuiXach
            { maTui = i, tenTui = "Túi " + i, maLoai = 1, maThuongHieu = 1, donGia = 100000, soLuong = 2,
                ThongSo = new ThongSoTui { ChatLieu = "Vải" } }));
        await db.SaveChangesAsync();
        var controller = new CatalogController(new CatalogService(db, new ProductPricingService()))
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };
        controller.Request.Headers.Cookie = "basau_compare=1%2C2%2C3";
        var result = Assert.IsType<ViewResult>(await controller.Compare(4, null, default));
        var items = Assert.IsType<List<DoAnLTW.ViewModels.ProductDetailViewModel>>(result.Model);
        Assert.Equal(3, items.Count);
        Assert.All(items, x => Assert.Equal("Vải", x.Product.ThongSo?.ChatLieu));
    }
}
