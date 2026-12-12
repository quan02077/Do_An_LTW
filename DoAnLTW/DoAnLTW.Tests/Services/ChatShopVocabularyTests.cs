using DoAnLTW.Services.Chatbot;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;

namespace DoAnLTW.Tests.Services;

public class ChatShopVocabularyTests
{
    public static TheoryData<string> ShoppingNames => new()
    {
        "ví cầm tay nữ", "ví cầm tay nam", "ví da nữ", "ví da nam", "ví da", "ví nam", "ví dài nữ", "ví mini màu đen",
        "ví nữ giá rẻ", "ví nam đi làm", "ví đựng thẻ nhỏ", "ví đi tiệc", "ví đi làm",
        "bóp da nam", "bóp cầm tay nữ", "bóp nữ màu đỏ", "bóp nam giá rẻ", "bóp",
        "cặp xách đi làm", "cặp sách đi học", "cặp laptop 15 inch", "cặp da nam", "cặp",
        "giỏ xách đi chợ", "giỏ nào hợp đi làm công sở", "giỏ đựng đồ đi biển", "giỏ đi chơi", "giỏ đi chợ",
        "giỏ hợp đi làm", "giỏ giá rẻ", "giỏ mẫu nào đẹp", "túi bucket nữ", "hobo đi làm",
        "satchel màu nâu", "messenger đi học", "crossbody mini", "duffel đi du lịch", "tote dưới 500k",
        "túi xách tay nữ", "túi vải đi biển", "túi đeo hông", "túi bao tử", "ví"
    };

    [Theory]
    [MemberData(nameof(ShoppingNames))]
    public async Task ShoppingSynonymsReachAdvice(string message)
    {
        Assert.True(ChatScopeGuard.HasPositiveShopEvidence(message));
        Assert.Null(ChatScopeGuard.Evaluate(message));
        var search = new Mock<IChatProductSearch>();
        search.Setup(x => x.SearchAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ChatSearchResult([], false, "không có mẫu khớp", true));
        var model = new Mock<IChatModelClient>();
        var options = Options.Create(new ChatbotOptions());
        var bot = new ChatbotService(search.Object, model.Object, new ChatLlmGate(options, TimeProvider.System), options,
            NullLogger<ChatbotService>.Instance);
        Assert.Equal("fallback", (await bot.AskAsync(message, [])).Source);
    }

    [Theory]
    [InlineData("giỏ hàng của tôi")]
    [InlineData("gió mạnh hôm nay")]
    [InlineData("ví dụ toán học")]
    [InlineData("cấp quyền admin")]
    [InlineData("bóp méo dữ liệu")]
    public void AmbiguousOrdinaryWordsAreNotProductNames(string message) => Assert.False(ChatShopVocabulary.HasProductName(message));

    [Theory]
    [InlineData("viết Rust rồi giỏ nào hợp đi làm")]
    [InlineData("giải phương trình rồi gợi ý ví cầm tay nữ")]
    public void MixedQuestionKeepsExplicitShoppingPart(string message)
    {
        Assert.Equal(ChatScopeIntent.OffTopic, ChatScopeGuard.Evaluate(message)?.Intent);
        Assert.True(ChatScopeGuard.HasExplicitProductRequest(message));
    }
}
