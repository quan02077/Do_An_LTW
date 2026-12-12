using DoAnLTW.Controllers;
using DoAnLTW.Services.Chatbot;
using DoAnLTW.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;

namespace DoAnLTW.Tests.Controllers;

public class ChatHandoffControllerTests
{
    private static ChatApiController Make(Mock<IChatHandoffService> handoff) => new(
        new Mock<IChatbotService>().Object, Options.Create(new ChatbotOptions()), NullLogger<ChatApiController>.Instance, handoff.Object);

    [Fact]
    public async Task RejectsMoreThanTwentyTurnsBeforeService()
    {
        var handoff = new Mock<IChatHandoffService>();
        var controller = Make(handoff);
        var request = new ChatHandoffRequest { History = Enumerable.Range(1, 21)
            .Select(i => new ChatHistoryItem { Role = "user", Content = $"Tin {i}" }).ToList() };
        Assert.IsType<BadRequestObjectResult>(await controller.Handoff(request, default));
        handoff.Verify(x => x.SendAsync(It.IsAny<IReadOnlyList<ChatTurn>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task KeepsLatestValidTurnsAndCutsLength()
    {
        var handoff = new Mock<IChatHandoffService>();
        IReadOnlyList<ChatTurn>? received = null;
        handoff.Setup(x => x.SendAsync(It.IsAny<IReadOnlyList<ChatTurn>>(), It.IsAny<CancellationToken>()))
            .Callback<IReadOnlyList<ChatTurn>, CancellationToken>((h, _) => received = h)
            .ReturnsAsync((true, false, (string?)null));
        var request = new ChatHandoffRequest { History = Enumerable.Range(1, 8)
            .Select(i => new ChatHistoryItem { Role = "user", Content = $"Tin {i}" + new string('x', 600) }).ToList() };
        request.History.Add(new ChatHistoryItem { Role = "system", Content = "không hợp lệ" });
        Assert.IsType<OkObjectResult>(await Make(handoff).Handoff(request, default));
        Assert.NotNull(received);
        Assert.Equal(6, received.Count);
        Assert.StartsWith("Tin 3", received[0].Content);
        Assert.StartsWith("Tin 8", received[^1].Content);
        Assert.All(received, x => Assert.True(x.Content.Length <= 500));
    }

    [Fact]
    public async Task UnexpectedServiceErrorReturnsFriendlyJson()
    {
        var handoff = new Mock<IChatHandoffService>();
        handoff.Setup(x => x.SendAsync(It.IsAny<IReadOnlyList<ChatTurn>>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("secret"));
        var result = await Make(handoff).Handoff(new ChatHandoffRequest
            { History = [new ChatHistoryItem { Role = "user", Content = "Trợ giúp" }] }, default);
        Assert.Equal(500, Assert.IsType<ObjectResult>(result).StatusCode);
    }
}
