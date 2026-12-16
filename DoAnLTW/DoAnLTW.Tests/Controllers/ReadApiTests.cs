using System.Text.Json;
using DoAnLTW.Controllers.Api;
using DoAnLTW.Data;
using DoAnLTW.Models;
using DoAnLTW.Services;
using DoAnLTW.Tests.TestHelpers;
using DoAnLTW.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace DoAnLTW.Tests.Controllers;

public class ReadApiTests
{
    private static ProductsApiController CreateProductsController(DbContext_TuiXach db) =>
        new(new ReadApiService(db, new ProductPricingService()))
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };

    private static MyOrdersApiController CreateOrdersController(DbContext_TuiXach db) =>
        new(new ReadApiService(db, new ProductPricingService()), new StubCustomer())
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };

    [Fact]
    public async Task CatalogLookupsReturnIdAndNameInIdOrder()
    {
        using var db = TestDbContextFactory.Create();
        db.LoaiTuis.AddRange(new LoaiTui { maLoai = 2, tenLoai = "Balo" }, new LoaiTui { maLoai = 1, tenLoai = "Túi" });
        db.ThuongHieus.AddRange(new ThuongHieu { maThuongHieu = 4, tenThuongHieu = "An" },
            new ThuongHieu { maThuongHieu = 3, tenThuongHieu = "Bình" });
        await db.SaveChangesAsync();
        var controller = new CatalogLookupsApiController(new ReadApiService(db, new ProductPricingService()));

        var categories = Assert.IsType<OkObjectResult>(await controller.Categories(default));
        var brands = Assert.IsType<OkObjectResult>(await controller.Brands(default));
        Assert.Equal(new[] { new LookupDto(1, "Túi"), new LookupDto(2, "Balo") }, Assert.IsType<List<LookupDto>>(categories.Value));
        Assert.Equal(new[] { new LookupDto(3, "Bình"), new LookupDto(4, "An") }, Assert.IsType<List<LookupDto>>(brands.Value));
    }

    [Fact]
    public async Task MyOrdersFilterBeforePagingAndBreakDateTiesByDescendingId()
    {
        using var db = TestDbContextFactory.Create();
        var date = new DateTime(2026, 12, 15);
        db.DonHangs.AddRange(
            new DonHang { maDH = 1, maKH = 1, ngayDat = date },
            new DonHang { maDH = 2, maKH = 1, ngayDat = date },
            new DonHang { maDH = 3, maKH = 2, ngayDat = date.AddDays(1) },
            new DonHang { maDH = 4, maKH = 1, ngayDat = date.AddDays(-1) });
        await db.SaveChangesAsync();
        var controller = CreateOrdersController(db);

        var result = Assert.IsType<OkObjectResult>(await controller.List(pageSize: 1));
        var page = Assert.IsType<PageDto<OrderDto>>(result.Value);
        Assert.Equal(3, page.Total);
        var first = Assert.Single(page.Items);
        Assert.Equal(2, first.Id);
        var detail = Assert.IsType<OkObjectResult>(await controller.Detail(2, default));
        Assert.Equal(first, Assert.IsType<OrderDto>(detail.Value));
    }

    [Fact]
    public async Task ProductsLimitPageSizeAndExposeOnlyPublicFields()
    {
        using var db = TestDbContextFactory.Create();
        db.TuiXachs.Add(new TuiXach { maTui = 1, tenTui = "Túi", maLoai = 1, maThuongHieu = 1, donGia = 100, soLuong = 1, RowVersion = [1, 2] });
        await db.SaveChangesAsync();
        var controller = CreateProductsController(db);
        Assert.Equal(400, Assert.IsType<ObjectResult>(await controller.List(pageSize: 51)).StatusCode);
        Assert.Equal(400, Assert.IsType<ObjectResult>(await controller.List(page: int.MaxValue)).StatusCode);
        var result = Assert.IsType<OkObjectResult>(await controller.List(pageSize: 50));
        var json = JsonSerializer.Serialize(result.Value);
        Assert.DoesNotContain("RowVersion", json);
        Assert.DoesNotContain("Email", json);
        var page = Assert.IsType<PageDto<ProductDto>>(result.Value);
        Assert.Equal("Túi", Assert.Single(page.Items).Name);
    }

    [Fact]
    public async Task MissingProductReturns404AndInvalidSortReturns400()
    {
        using var db = TestDbContextFactory.Create();
        var controller = CreateProductsController(db);
        Assert.Equal(404, Assert.IsType<ObjectResult>(await controller.Detail(999, default)).StatusCode);
        Assert.Equal(400, Assert.IsType<ObjectResult>(await controller.List(sort: "unknown")).StatusCode);
    }

    [Fact]
    public async Task ProductsFilterByCategoryAndPageWithTotal()
    {
        using var db = TestDbContextFactory.Create();
        db.TuiXachs.AddRange(
            new TuiXach { maTui = 1, tenTui = "Một", maLoai = 1, maThuongHieu = 1, donGia = 100, soLuong = 1 },
            new TuiXach { maTui = 2, tenTui = "Hai", maLoai = 1, maThuongHieu = 1, donGia = 100, soLuong = 1 },
            new TuiXach { maTui = 3, tenTui = "Ba", maLoai = 2, maThuongHieu = 1, donGia = 100, soLuong = 1 });
        await db.SaveChangesAsync();
        var controller = CreateProductsController(db);
        var result = Assert.IsType<OkObjectResult>(await controller.List(page: 2, pageSize: 1, categoryId: 1));
        var page = Assert.IsType<PageDto<ProductDto>>(result.Value);
        Assert.Equal(2, page.Total);
        Assert.Equal(2, page.Page);
        Assert.Equal(1, Assert.Single(page.Items).Id);
    }

    [Fact]
    public async Task OtherCustomersOrderReturns404()
    {
        using var db = TestDbContextFactory.Create();
        db.DonHangs.Add(new DonHang { maDH = 7, maKH = 2, tongTien = 100, trangThai = "Mới", diaChiNhan = "Ẩn", tenNguoiNhan = "Ẩn", sdtNguoiNhan = "000" });
        await db.SaveChangesAsync();
        var controller = CreateOrdersController(db);
        Assert.Equal(404, Assert.IsType<ObjectResult>(await controller.Detail(7, default)).StatusCode);
        var list = Assert.IsType<OkObjectResult>(await controller.List());
        Assert.Equal(0, Assert.IsType<PageDto<OrderDto>>(list.Value).Total);
        Assert.Equal(400, Assert.IsType<ObjectResult>(await controller.List(page: int.MaxValue)).StatusCode);
    }

    [Fact]
    public async Task ProductEffectivePriceUsesSharedPricingService()
    {
        using var db = TestDbContextFactory.Create();
        var today = DateTime.UtcNow.AddHours(7).Date;
        db.KhuyenMais.Add(new KhuyenMai { maKM = 1, tenKM = "Giảm giá", phanTramGiam = 20, ngayBatDau = today.AddDays(-1), ngayKetThuc = today.AddDays(1), trangThai = true });
        db.TuiXachs.Add(new TuiXach { maTui = 1, tenTui = "Túi", maLoai = 1, maThuongHieu = 1, donGia = 100, soLuong = 1, maKM = 1 });
        await db.SaveChangesAsync();
        var controller = CreateProductsController(db);
        var list = Assert.IsType<PageDto<ProductDto>>(Assert.IsType<OkObjectResult>(await controller.List()).Value);
        var product = Assert.Single(list.Items);
        Assert.Equal(100, product.ListPrice);
        Assert.Equal(80, product.EffectivePrice);
        var detail = Assert.IsType<ProductDto>(Assert.IsType<OkObjectResult>(await controller.Detail(1, default)).Value);
        Assert.Equal(product.EffectivePrice, detail.EffectivePrice);
    }

    [Fact]
    public void OrdersRequireAuthentication()
    {
        Assert.Contains(typeof(MyOrdersApiController).GetCustomAttributes(true), x => x is Microsoft.AspNetCore.Authorization.AuthorizeAttribute);
    }

    private sealed class StubCustomer : ICurrentCustomerService
    {
        public Task<int?> GetCustomerIdAsync(CancellationToken cancellationToken = default) => Task.FromResult<int?>(1);
        public Task<int> GetRequiredCustomerIdAsync(CancellationToken cancellationToken = default) => Task.FromResult(1);
    }
}
