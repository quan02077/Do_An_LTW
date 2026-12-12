using DoAnLTW.Hubs;
using DoAnLTW.Services;
using DoAnLTW.Services.Chatbot;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Caching.Memory;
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

    [Fact]
    public async Task LatestSixTurnsFitAndAreMarkedUnverified()
    {
        var current = new Mock<ICurrentCustomerService>();
        current.Setup(x => x.GetCustomerIdAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        var support = new Mock<ISupportChatService>();
        string? saved = null;
        support.Setup(x => x.CustomerSendAsync(1, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback<int, string, CancellationToken>((_, text, _) => saved = text)
            .ReturnsAsync(ServiceResult<SupportMessageDto>.Ok(new SupportMessageDto(1, 1, "Khách", true, "tin", new DateTime(2026, 6, 15, 10, 0, 0), null)));
        var proxy = new Mock<IClientProxy>();
        proxy.Setup(x => x.SendCoreAsync(It.IsAny<string>(), It.IsAny<object?[]>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        var clients = new Mock<IHubClients>();
        clients.Setup(x => x.Group(It.IsAny<string>())).Returns(proxy.Object);
        var hub = new Mock<IHubContext<SupportChatHub>>();
        hub.SetupGet(x => x.Clients).Returns(clients.Object);
        var gate = new ChatHandoffGate(new MemoryCache(new MemoryCacheOptions()));
        var service = new ChatHandoffService(current.Object, support.Object, hub.Object, gate);
        var turns = Enumerable.Range(1, 6).Select(i => new ChatTurn(i % 2 == 0 ? "assistant" : "user", $"TURN{i}_" + new string('x', 190))).ToArray();
        var result = await service.SendAsync(turns, default);
        Assert.True(result.Ok);
        Assert.NotNull(saved);
        Assert.Contains("chưa được xác minh", saved);
        Assert.Contains("TURN5_", saved);
        Assert.Contains("TURN6_", saved);
        Assert.True(saved.Length <= DoAnLTW.Models.TinNhan.MaxNoiDung);
        Assert.True((await service.SendAsync(turns, default)).Duplicate);
    }

    [Fact]
    public void HandoffGateReservesOnlyOneConcurrentAttempt()
    {
        var gate = new ChatHandoffGate(new MemoryCache(new MemoryCacheOptions()));
        var accepted = 0;
        Parallel.For(0, 20, _ => { if (gate.TryReserve(123)) Interlocked.Increment(ref accepted); });
        Assert.Equal(1, accepted);
        gate.Release(123);
        Assert.True(gate.TryReserve(123));
    }
}
