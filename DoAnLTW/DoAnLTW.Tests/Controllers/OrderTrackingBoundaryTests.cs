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

    [Theory]
    [InlineData("   ", "0901234567")]
    [InlineData("DH1", "   ")]
    [InlineData("   ", "   ")]
    [InlineData("   ", null)]
    public async Task BlankGetParametersGiveFriendlyErrorWithoutCallingService(string? maDon, string? sdt)
    {
        var service = new Mock<IOrderTrackingService>(MockBehavior.Strict);
        var controller = new OrderTrackingController(service.Object);
        var view = Assert.IsType<ViewResult>(await controller.Index(maDon, sdt));
        var model = Assert.IsType<OrderTrackingIndexViewModel>(view.Model);
        Assert.True(model.HasSearched);
        Assert.False(string.IsNullOrWhiteSpace(model.ErrorMessage));
        service.VerifyNoOtherCalls();
    }

    [Fact]
    public void BothSearchRoutesHaveRateLimit()
    {
        var methods = typeof(OrderTrackingController).GetMethods().Where(m => m.Name == nameof(OrderTrackingController.Index));
        Assert.All(methods, method => Assert.NotEmpty(method.GetCustomAttributes(typeof(EnableRateLimitingAttribute), true)));
    }

    [Theory]
    [InlineData("GET", "", false)]
    [InlineData("GET", "?maDon=", false)]
    [InlineData("GET", "?maDon=DH1", true)]
    [InlineData("GET", "?sdt=0901234567", true)]
    [InlineData("GET", "?maDon=%20%20%20", true)]
    [InlineData("GET", "?sdt=%20", true)]
    [InlineData("POST", "", true)]
    public void OnlyRequestsWithLookupParametersCountTowardRateLimit(string method, string query, bool counted)
    {
        var ctx = new Microsoft.AspNetCore.Http.DefaultHttpContext();
        ctx.Request.Method = method;
        ctx.Request.QueryString = new Microsoft.AspNetCore.Http.QueryString(query);
        Assert.Equal(counted, DoAnLTW.Infrastructure.OrderTrackingRateLimit.IsLookup(ctx.Request));
    }

    [Fact]
    public void EmptyGetIsNeverRejectedButLookupIsLimitedAfterTenAttempts()
    {
        var empty = new Microsoft.AspNetCore.Http.DefaultHttpContext();
        empty.Request.Method = "GET";
        var emptyPartition = DoAnLTW.Infrastructure.OrderTrackingRateLimit.Partition(empty);
        using (var limiter = emptyPartition.Factory(emptyPartition.PartitionKey))
            for (var i = 0; i < 100; i++) Assert.True(limiter.AttemptAcquire().IsAcquired);

        var post = new Microsoft.AspNetCore.Http.DefaultHttpContext();
        post.Request.Method = "POST";
        var p = DoAnLTW.Infrastructure.OrderTrackingRateLimit.Partition(post);
        using var l2 = p.Factory(p.PartitionKey);
        for (var i = 0; i < 10; i++) Assert.True(l2.AttemptAcquire().IsAcquired);
        Assert.False(l2.AttemptAcquire().IsAcquired);
    }
}
