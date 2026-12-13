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

    [Fact]
    public async Task GetCompareAsync_ReturnsMainImageFallbackAndKeepsOrder()
    {
        using var db = TestDbContextFactory.Create();
        db.LoaiTuis.Add(new LoaiTui { maLoai = 1, tenLoai = "Túi" });
        db.ThuongHieus.Add(new ThuongHieu { maThuongHieu = 1, tenThuongHieu = "Nhãn" });
        db.TuiXachs.AddRange(
            new TuiXach { maTui = 1, tenTui = "Có ảnh", maLoai = 1, maThuongHieu = 1, donGia = 100000, soLuong = 2,
                HinhAnhTuis = new List<HinhAnhTui>
                {
                    new() { maHinhAnh = 1, tenHinhAnh = "phu.png", laAnhChinh = false, thuTu = 2 },
                    new() { maHinhAnh = 2, tenHinhAnh = "chinh.png", laAnhChinh = true, thuTu = 1 }
                } },
            new TuiXach { maTui = 2, tenTui = "Không ảnh", maLoai = 1, maThuongHieu = 1, donGia = 100000, soLuong = 2 });
        await db.SaveChangesAsync();
        var service = new CatalogService(db, new ProductPricingService());
        var items = await service.GetCompareAsync(new[] { 2, 1, 99 });
        Assert.Equal(new[] { 2, 1 }, items.Select(x => x.Product.maTui));
        Assert.Equal("/HinhAnh/tui1_1.png", items[0].HinhAnhs[0]);
        Assert.Equal("/HinhAnh/chinh.png", items[1].HinhAnhs[0]);
        Assert.Equal(2, items[1].HinhAnhs.Count);
    }
}
