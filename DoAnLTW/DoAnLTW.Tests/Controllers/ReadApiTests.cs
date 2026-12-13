using System.Text.Json;
using DoAnLTW.Controllers.Api;
using DoAnLTW.Models;
using DoAnLTW.Services;
using DoAnLTW.Tests.TestHelpers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace DoAnLTW.Tests.Controllers;

public class ReadApiTests
{
    [Fact]
    public async Task ProductsLimitPageSizeAndExposeOnlyPublicFields()
    {
        using var db = TestDbContextFactory.Create();
        db.TuiXachs.Add(new TuiXach { maTui = 1, tenTui = "Túi", maLoai = 1, maThuongHieu = 1, donGia = 100, soLuong = 1, RowVersion = [1, 2] });
        await db.SaveChangesAsync();
        var controller = new ProductsApiController(db) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        Assert.Equal(400, Assert.IsType<ObjectResult>(await controller.List(pageSize: 51)).StatusCode);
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
        var controller = new ProductsApiController(db) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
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
        var controller = new ProductsApiController(db) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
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
        var controller = new MyOrdersApiController(db, new StubCustomer()) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        Assert.Equal(404, Assert.IsType<ObjectResult>(await controller.Detail(7, default)).StatusCode);
        var list = Assert.IsType<OkObjectResult>(await controller.List());
        Assert.Equal(0, Assert.IsType<PageDto<OrderDto>>(list.Value).Total);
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
