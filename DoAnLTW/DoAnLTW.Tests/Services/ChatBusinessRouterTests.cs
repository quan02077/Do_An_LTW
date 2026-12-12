using DoAnLTW.Services.Chatbot;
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
    [InlineData("phí ship", "shipping", null)]
    [InlineData("đổi trả", "returns", null)]
    [InlineData("hotline", "contact", null)]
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
    [InlineData("túi tote đang giảm giá")]
    [InlineData("túi nào giao nhanh")]
    [InlineData("balo laptop 15 inch")]
    public void ProductAdviceRemainsProductAdvice(string message) => Assert.Null(ChatBusinessRouter.Route(message, []));
}
