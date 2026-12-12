using System.Collections.Concurrent;
using System.Text;
using DoAnLTW.Hubs;
using DoAnLTW.Models;
using Microsoft.AspNetCore.SignalR;

namespace DoAnLTW.Services.Chatbot;

public interface IChatHandoffService
{
    Task<(bool Ok, bool Duplicate, string? Error)> SendAsync(IReadOnlyList<ChatTurn> history, CancellationToken ct);
}

public class ChatHandoffService(ICurrentCustomerService current, ISupportChatService support,
    IHubContext<SupportChatHub> hub) : IChatHandoffService
{
    private static readonly ConcurrentDictionary<int, DateTimeOffset> Recent = new();

    public async Task<(bool Ok, bool Duplicate, string? Error)> SendAsync(IReadOnlyList<ChatTurn> history, CancellationToken ct)
    {
        var turns = history.Where(x => x.Role is "user" or "assistant")
            .Select(x => new ChatTurn(x.Role, VietnameseText.CleanForPrompt(x.Content, 200)))
            .Where(x => x.Content.Length > 0).TakeLast(6).ToArray();
        if (turns.Length == 0) return (false, false, "Vui lòng cung cấp lịch sử trò chuyện hợp lệ.");
        var maKh = await current.GetCustomerIdAsync(ct);
        if (maKh == null) return (false, false, "Tài khoản chưa có hồ sơ khách hàng.");
        var now = DateTimeOffset.UtcNow;
        if (Recent.TryGetValue(maKh.Value, out var last) && now - last < TimeSpan.FromSeconds(60)) return (true, true, null);
        var sb = new StringBuilder("[Chuyển từ trợ lý ảo] Khách vừa hỏi trợ lý:");
        foreach (var turn in turns)
        {
            var line = $"\n- {(turn.Role == "user" ? "Khách" : "Trợ lý")}: {turn.Content}";
            if (sb.Length + line.Length > TinNhan.MaxNoiDung) break;
            sb.Append(line);
        }
        var result = await support.CustomerSendAsync(maKh.Value, sb.ToString(), ct);
        if (!result.Success) return (false, false, result.Error);
        Recent[maKh.Value] = now;
        await SupportChatHub.BroadcastCustomerMessageAsync(hub, maKh.Value, result.Value!, ct);
        return (true, false, null);
    }
}
