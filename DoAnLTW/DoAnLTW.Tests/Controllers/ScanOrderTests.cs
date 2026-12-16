using DoAnLTW.Areas.Admin.Controllers;
using DoAnLTW.Controllers;
using DoAnLTW.Models;
using DoAnLTW.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Authorization;
using Moq;
using System.Security.Claims;

namespace DoAnLTW.Tests;

public sealed class ScanOrderTests
{
    [Theory]
    [InlineData("DH04", 4)]
    [InlineData("4", 4)]
    [InlineData("https://example.test/Warranty?maDon=DH04", 4)]
    [InlineData("https://example.test/Warranty?maDon=DH04&sdt=123", 4)]
    [InlineData("rác", null)]
    [InlineData("DH04<script>", null)]
    [InlineData("https://example.test/Warranty?maDon=DH04%3Cscript%3E", null)]
    [InlineData("https://example.test/other?maDon=DH04", null)]
    public void ParseOrderId_OnlyAcceptsOrderCode(string raw, int? expected) =>
        Assert.Equal(expected, ScanOrderController.ParseOrderId(raw));

    [Fact]
    public async Task Qr_OnlyOwnerAndBackOfficeCanReadPng()
    {
        using var db = LegacyTestHelpers.CreateInMemoryDbContext();
        db.DonHangs.Add(new DonHang { maDH = 4, maKH = 2, sdtNguoiNhan = "0901234567" });
        await db.SaveChangesAsync();
        var customer = new Mock<ICurrentCustomerService>();
        customer.Setup(x => x.GetRequiredCustomerIdAsync(It.IsAny<CancellationToken>())).ReturnsAsync(2);
        var controller = new OrderQrController(new OrderLookupService(db), customer.Object);
        Setup(controller, Roles.Customer);
        var png = Assert.IsType<FileContentResult>(await controller.Index(4, default));
        Assert.Equal("image/png", png.ContentType);
        Assert.Equal(new byte[] { 137, 80, 78, 71 }, png.FileContents[..4]);
        Assert.DoesNotContain("0901234567", System.Text.Encoding.UTF8.GetString(png.FileContents));
        customer.Setup(x => x.GetRequiredCustomerIdAsync(It.IsAny<CancellationToken>())).ReturnsAsync(3);
        Assert.IsType<NotFoundResult>(await controller.Index(4, default));
        Setup(controller, Roles.Staff);
        Assert.IsType<FileContentResult>(await controller.Index(4, default));
        Assert.NotNull(typeof(OrderQrController).GetCustomAttributes(typeof(AuthorizeAttribute), true).SingleOrDefault());
        Assert.Equal(Roles.BackOffice, Assert.IsType<AuthorizeAttribute>(typeof(ScanOrderController).BaseType!.GetCustomAttributes(typeof(AuthorizeAttribute), true).Single()).Roles);
    }

    private static void Setup(Controller controller, string role)
    {
        controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };
        controller.HttpContext.User = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim(ClaimTypes.Role, role) }, "test"));
        var url = new Mock<IUrlHelper>();
        url.Setup(x => x.Action(It.IsAny<UrlActionContext>())).Returns("https://example.test/Warranty?maDon=DH04");
        controller.Url = url.Object;
        controller.HttpContext.Request.Scheme = "https";
    }
}
