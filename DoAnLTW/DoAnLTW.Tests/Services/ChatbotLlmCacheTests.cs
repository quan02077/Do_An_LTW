using System.Text;
using DoAnLTW.Data;
using DoAnLTW.Services;
using DoAnLTW.Services.Chatbot;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;

namespace DoAnLTW.Tests.Services;

public class ChatbotLlmCacheTests
{
    [Fact]
    public async Task AskAsync_CachesGroundedAdvisoryByCriteriaAndProductState_InvalidatesOnPriceOrStockChange()
    {
        var dbName = "LlmCacheTest_" + Guid.NewGuid().ToString("N");
        var services = new ServiceCollection();
        services.AddDbContext<DbContext_TuiXach>(o => o.UseInMemoryDatabase(dbName));
        using var provider = services.BuildServiceProvider();

        var cache = new ApiCacheService(
            provider.GetRequiredService<IServiceScopeFactory>(),
            TimeProvider.System,
            Options.Create(new ApiCacheOptions()),
            NullLogger<ApiCacheService>.Instance);

        var currentPrice = 500_000m;
        var currentStock = 5;
        var search = new Mock<IChatProductSearch>();
        search.Setup(x => x.SearchAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new ChatSearchResult(
                [new ChatProduct(1, "Túi Tote Classic", "Túi tote", "Charles & Keith", "Gọn nhẹ", null, currentStock, currentPrice, currentPrice, 0, "a.jpg")],
                Exact: true,
                FilterSummary: "Loại: Túi tote",
                ShowCards: true));

        var model = new Mock<IChatModelClient>();
        model.SetupGet(x => x.IsConfigured).Returns(true);
        model.SetupGet(x => x.Name).Returns("FakeLlm");
        model.Setup(x => x.CompleteAsync(It.IsAny<IReadOnlyList<ChatMessage>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("Bạn có thể tham khảo mẫu Túi Tote Classic của Charles & Keith đang có sẵn hàng tại shop.");

        var opts = Options.Create(new ChatbotOptions { GlobalLlmCallsPerMinute = 10, DailyLlmBudget = 100 });
        var bot = new ChatbotService(
            search.Object,
            model.Object,
            new ChatLlmGate(opts, TimeProvider.System),
            opts,
            NullLogger<ChatbotService>.Instance,
            business: null,
            apiCache: cache);

        // Two different customer phrasings yielding same structured criteria -> LLM called ONCE
        var r1 = await bot.AskAsync("Tư vấn túi tote cho mình nha, tên mình là Nguyễn Văn A 0901234567", []);
        var r2 = await bot.AskAsync("Có mẫu túi tote nào đẹp không shop?", []);

        Assert.Equal("llm", r1.Source);
        Assert.Equal("llm", r2.Source);
        Assert.Equal(r1.Reply, r2.Reply);
        model.Verify(x => x.CompleteAsync(It.IsAny<IReadOnlyList<ChatMessage>>(), It.IsAny<CancellationToken>()), Times.Once);

        // Verify cache stores zero customer PII
        using (var scope = provider.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<DbContext_TuiXach>();
            var row = await db.ApiCaches.SingleAsync();
            Assert.Equal(ApiCacheSources.Llm, row.Nguon);
            Assert.DoesNotContain("Nguyễn Văn A", row.Khoa);
            Assert.DoesNotContain("0901234567", Encoding.UTF8.GetString(row.DuLieu));
        }

        // Price/stock changes -> cache key changes -> LLM called again
        currentPrice = 450_000m;
        currentStock = 3;
        var r3 = await bot.AskAsync("Tư vấn túi tote", []);
        Assert.Equal("llm", r3.Source);
        model.Verify(x => x.CompleteAsync(It.IsAny<IReadOnlyList<ChatMessage>>(), It.IsAny<CancellationToken>()), Times.Exactly(2));
    }
}
