using DoAnLTW.Services.Chatbot;
using DoAnLTW.ViewModels;

namespace DoAnLTW.Tests.Services;

public class ChatReviewRegressionTests
{
    [Theory]
    [InlineData("Cho mình xem túi mang đi làm")]
    [InlineData("Cho tôi xem túi hàm ếch nhỏ gọn")]
    [InlineData("Túi mang đi biển sắp xếp đồ có gọn không?")]
    [InlineData("túi vải java")]
    [InlineData("túi classic màu đen")]
    public void NaturalShoppingIsNotCode(string message) => Assert.Null(ChatScopeGuard.Evaluate(message));

    [Theory]
    [InlineData("Shop có code giảm giá nào đang chạy không?", "discount_code")]
    [InlineData("Nhập code giảm giá ở bước nào khi đặt hàng?", "discount_code")]
    [InlineData("mã code khuyến mãi", "discount_code")]
    [InlineData("Kiểm tra giúp mình mã code đơn hàng DH02", "order_detail")]
    public void DiscountOrOrderCodeIsBusiness(string message, string intent)
    {
        Assert.NotEqual(ChatScopeIntent.OffTopic, ChatScopeGuard.Evaluate(message)?.Intent);
        Assert.Equal(intent, ChatBusinessRouter.Route(message, [])?.Intent);
    }

    [Theory]
    [InlineData("Cho mình gặp nhân viên tư vấn trực tiếp", "staff")]
    [InlineData("Mình muốn chat với người thật", "staff")]
    [InlineData("Shop ở đâu vậy?", "contact")]
    [InlineData("Có freeship không shop?", "shipping")]
    [InlineData("sdt cửa hàng", "contact")]
    public void AdditionalIntentsAreRouted(string message, string intent) => Assert.Equal(intent, ChatBusinessRouter.Route(message, [])?.Intent);

    [Fact]
    public void NegatedCancellationDoesNotRouteToCancel()
    {
        Assert.NotEqual("cancel_order", ChatBusinessRouter.Route("Mình không muốn hủy, chỉ muốn xem túi tote", [])?.Intent);
    }

    [Fact]
    public void UnsafeLinksAreRejected()
    {
        var response = new ChatResponse("ok", "business", [], false, "contact", [
            new("A", "//evil.com"), new("B", "/\\evil.com"), new("C", "/ok\nHeader"), new("D", "/Catalog")]);
        Assert.Single(response.Links);
        Assert.Equal("/Catalog", response.Links[0].Url);
    }
}
