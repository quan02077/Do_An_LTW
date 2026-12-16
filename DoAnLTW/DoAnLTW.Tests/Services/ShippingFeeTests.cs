using DoAnLTW.Infrastructure;
using DoAnLTW.Services;
using DoAnLTW.Services.Chatbot;
using DoAnLTW.Tests.TestHelpers;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using Xunit;

namespace DoAnLTW.Tests.Services;

public class ShippingFeeTests
{
    [Fact]
    public void StoreSettings_DefaultsDoNotChargeShipping()
    {
        var settings = Options.Create(new StoreSettings()).Value;
        Assert.Equal(20000m, settings.GiftWrapFee);
        Assert.DoesNotContain("shipping", typeof(StoreSettings).GetProperties().Select(x => x.Name), StringComparer.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("phí ship bao nhiêu?")]
    [InlineData("phí giao hàng bao nhiêu?")]
    [InlineData("có freeship không?")]
    public async Task ChatbotShippingAnswerStatesFreeShippingForAllOrders(string question)
    {
        using var db = TestDbContextFactory.Create();
        var customer = new Mock<ICurrentCustomerService>();
        customer.Setup(x => x.GetCustomerIdAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        var chat = new ChatBusinessService(db, customer.Object,
            new Mock<IOrderService>().Object, NullLogger<ChatBusinessService>.Instance);
        var route = ChatBusinessRouter.Route(question, []);
        Assert.NotNull(route);
        Assert.Equal("shipping", route!.Intent);
        var reply = await chat.AnswerAsync(route);
        Assert.Equal("Cửa hàng miễn phí vận chuyển cho mọi đơn hàng.", reply.Reply);
    }
}
