using System.ComponentModel.DataAnnotations;
using DoAnLTW.Controllers;
using DoAnLTW.Services;
using DoAnLTW.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Moq;
using Xunit;

namespace DoAnLTW.Tests;

public class OrderTrackingBoundaryTests
{
    [Theory]
    [InlineData("DH1", "0|12345678")]
    [InlineData("DH1", "0901234567")]
    public void SearchInputRejectsMalformedCodeOrPhone(string code, string phone)
    {
        var form = new OrderTrackingSearchViewModel { MaDonHang = code, SoDienThoai = phone };
        var results = new List<ValidationResult>();
        var valid = Validator.TryValidateObject(form, new ValidationContext(form), results, true);
        Assert.Equal(phone == "0901234567", valid);
    }

    [Fact]
    public async Task InvalidGetQueryDoesNotReachOrderService()
    {
        var service = new Mock<IOrderTrackingService>(MockBehavior.Strict);
        var controller = new OrderTrackingController(service.Object);
        var result = await controller.Index(new string('9', 10000), "0|12345678");
        var view = Assert.IsType<ViewResult>(result);
        Assert.NotNull(Assert.IsType<OrderTrackingIndexViewModel>(view.Model).ErrorMessage);
        service.VerifyNoOtherCalls();
    }

    [Fact]
    public void BothSearchRoutesHaveRateLimit()
    {
        var methods = typeof(OrderTrackingController).GetMethods().Where(m => m.Name == nameof(OrderTrackingController.Index));
        Assert.All(methods, method => Assert.NotEmpty(method.GetCustomAttributes(typeof(EnableRateLimitingAttribute), true)));
    }
}
