using DoAnLTW.Services.Chatbot;

namespace DoAnLTW.Tests.Services;

public class ChatPriceOverflowTests
{
    [Theory]
    [InlineData("túi tote dưới 99999999999999999999999999999999999")]
    [InlineData("túi tote dưới 999999999999999999999999999k")]
    [InlineData("túi tote từ 1k đến 99999999999999999999999999tr")]
    public void VeryLargePriceIsIgnoredWithoutOverflow(string message)
    {
        var price = ChatProductSearch.ParsePrice(message);
        Assert.True(price.Min is null or <= 1_000_000_000m);
        Assert.True(price.Max is null or <= 1_000_000_000m);
    }
}
