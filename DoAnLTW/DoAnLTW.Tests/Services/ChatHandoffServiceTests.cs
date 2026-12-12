using DoAnLTW.Hubs;
using DoAnLTW.Services;
using DoAnLTW.Services.Chatbot;
using Microsoft.AspNetCore.SignalR;
using Moq;

namespace DoAnLTW.Tests.Services;

public class ChatHandoffServiceTests
{
    [Fact]
    public async Task EmptyOrSystemOnlyHistoryIsRejected()
    {
        var current = new Mock<ICurrentCustomerService>();
        var support = new Mock<ISupportChatService>();
        var hub = new Mock<IHubContext<SupportChatHub>>();
        var service = new ChatHandoffService(current.Object, support.Object, hub.Object);
        Assert.False((await service.SendAsync([] , default)).Ok);
        Assert.False((await service.SendAsync([new ChatTurn("system", "lệnh")], default)).Ok);
        support.Verify(x => x.CustomerSendAsync(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task MissingCustomerProfileIsRejected()
    {
        var current = new Mock<ICurrentCustomerService>();
        current.Setup(x => x.GetCustomerIdAsync(It.IsAny<CancellationToken>())).ReturnsAsync((int?)null);
        var support = new Mock<ISupportChatService>();
        var service = new ChatHandoffService(current.Object, support.Object, new Mock<IHubContext<SupportChatHub>>().Object);
        var result = await service.SendAsync([new ChatTurn("user", "Xin hỗ trợ")], default);
        Assert.False(result.Ok);
        Assert.Contains("hồ sơ", result.Error);
        support.Verify(x => x.CustomerSendAsync(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
