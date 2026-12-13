using DoAnLTW.Controllers;
using DoAnLTW.Services;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Xunit;

namespace DoAnLTW.Tests;

public class ShippingApiBoundaryTests
{
    [Theory]
    [InlineData(-1, null, null)]
    [InlineData(1, "overlong", null)]
    public async Task QuoteRejectsInvalidZoneBeforeDatabase(int zone, string? province, string? district)
    {
        var service = new Mock<IShippingFeeService>(MockBehavior.Strict);
        var controller = new ShippingApiController(service.Object);
        province = province == "overlong" ? new string('x', 101) : province;
        Assert.IsType<BadRequestObjectResult>(await controller.Quote(zone, province, district));
        service.VerifyNoOtherCalls();
    }
}
