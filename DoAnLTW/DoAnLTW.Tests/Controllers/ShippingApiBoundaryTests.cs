using DoAnLTW.Controllers;
using Xunit;

namespace DoAnLTW.Tests;

public class ShippingApiBoundaryTests
{
    [Fact]
    public void ShippingApiControllerWasRemoved() =>
        Assert.Null(typeof(OrdersController).Assembly.GetType("DoAnLTW.Controllers.ShippingApiController"));
}
