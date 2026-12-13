using DoAnLTW.Services.Chatbot;
using DoAnLTW.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using Xunit;

namespace DoAnLTW.Tests.Services;

public class ChatBusinessRouterTests
{
    [Theory]
    [InlineData("đơn DH05", "order_detail", 5)]
    [InlineData("thế còn đơn DH05", "order_detail", 5)]
    [InlineData("túi tote của đơn DH05 đâu rồi", "order_detail", 5)]
    [InlineData("đơn hàng của tôi", "my_orders", null)]
    [InlineData("kiểm tra đơn", "ask_order_code", null)]
    [InlineData("hủy đơn DH12", "cancel_order", 12)]
    [InlineData("khuyến mãi đang chạy", "promotions", null)]
    [InlineData("mã giảm giá", "discount_code", null)]
    [InlineData("quyền lợi VIP", "vip", null)]
    [InlineData("thanh toán bằng Momo?", "payment", null)]
    [InlineData("bảo hành thế nào", "warranty", null)]
    [InlineData("có mua trả góp không", "installment", null)]
    [InlineData("shop có thu cũ đổi mới không", "trade_in", null)]
    [InlineData("gợi ý túi giúp mình", "bag_finder", null)]
    [InlineData("phí ship", "shipping", null)]
    [InlineData("đổi trả", "returns", null)]
    [InlineData("hotline", "contact", null)]
    [InlineData("giỏ hàng của tôi", "cart", null)]
    [InlineData("cho mình xem giỏ hàng", "cart", null)]
    [InlineData("giỏ hàng có gì", "cart", null)]
    [InlineData("shop có bán ví không", "catalog_types", null)]
    [InlineData("có ví không", "catalog_types", null)]
    [InlineData("bên bạn bán ví hả", "catalog_types", null)]
    [InlineData("Có bóp không shop?", "catalog_types", null)]
    public void RoutesBusinessIntent(string message, string intent, int? orderId)
    {
        var route = ChatBusinessRouter.Route(message, []);
        Assert.NotNull(route);
        Assert.Equal(intent, route.Intent);
        Assert.Equal(orderId, route.OrderId);
    }

    [Fact]
    public void UsesPreviousOrderQuestionForBareCode()
    {
        var route = ChatBusinessRouter.Route("DH12", [new ChatTurn("assistant", "Bạn cho mình mã đơn nhé")]);
        Assert.Equal("order_detail", route?.Intent);
        Assert.Equal(12, route?.OrderId);
    }

    [Theory]
    [InlineData("2")]
    [InlineData("DH2")]
    [InlineData("02")]
    [InlineData("dh 2")]
    public void OneDigitCodeWorksOnlyAfterOrderQuestion(string message)
    {
        var history = new[] { new ChatTurn("user", "kiểm tra đơn"), new ChatTurn("assistant", "Bạn cho mình mã đơn nhé") };
        var route = ChatBusinessRouter.Route(message, history);
        Assert.Equal("order_detail", route?.Intent);
        Assert.Equal(2, route?.OrderId);
    }

    [Fact]
    public void BareDigitWithoutOrderQuestionIsNotAnOrder()
    {
        Assert.Null(ChatBusinessRouter.Route("2", []));
        Assert.Null(ChatBusinessRouter.Route("2", [new ChatTurn("assistant", "Bạn muốn xem túi nào?")]));
        Assert.Equal(ChatScopeIntent.NoContent, ChatScopeGuard.Evaluate("2")?.Intent);
    }

    [Theory]
    [InlineData("2")]
    [InlineData("DH2")]
    [InlineData("02")]
    [InlineData("dh 2")]
    public async Task ChatbotAcceptsContextualOneDigitCode(string message)
    {
        var business = new Mock<IChatBusinessService>();
        business.Setup(x => x.AnswerAsync(It.Is<BusinessRoute>(r => r.Intent == "order_detail" && r.OrderId == 2), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ChatResponse("Đơn DH02", "business", [], false, "order_detail", [], []));
        var options = Options.Create(new ChatbotOptions());
        var bot = new ChatbotService(new Mock<IChatProductSearch>().Object, new Mock<IChatModelClient>().Object,
            new ChatLlmGate(options, TimeProvider.System), options, NullLogger<ChatbotService>.Instance, business.Object);
        var history = new[] { new ChatTurn("user", "kiểm tra đơn"), new ChatTurn("assistant", "Bạn cho mình mã đơn nhé") };
        var response = await bot.AskAsync(message, history);
        Assert.Equal("order_detail", response.Intent);
        business.Verify(x => x.AnswerAsync(It.IsAny<BusinessRoute>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ChatbotRejectsBareDigitWithoutContext()
    {
        var options = Options.Create(new ChatbotOptions());
        var bot = new ChatbotService(new Mock<IChatProductSearch>().Object, new Mock<IChatModelClient>().Object,
            new ChatLlmGate(options, TimeProvider.System), options, NullLogger<ChatbotService>.Instance,
            new Mock<IChatBusinessService>().Object);
        Assert.Equal("guard", (await bot.AskAsync("2", [])).Source);
        Assert.Equal("guard", (await bot.AskAsync("2", [new ChatTurn("assistant", "Bạn muốn xem túi nào?")])).Source);
    }

    [Theory]
    [InlineData("túi tote đang giảm giá")]
    [InlineData("túi nào giao nhanh")]
    [InlineData("balo laptop 15 inch")]
    public void ProductAdviceRemainsProductAdvice(string message) => Assert.Null(ChatBusinessRouter.Route(message, []));
}
