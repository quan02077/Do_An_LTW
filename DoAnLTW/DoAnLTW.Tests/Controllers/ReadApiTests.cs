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
        Assert.Contains("Túi", json);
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
