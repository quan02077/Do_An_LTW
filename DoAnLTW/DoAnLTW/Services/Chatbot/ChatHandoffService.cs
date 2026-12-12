using System.Text;
using DoAnLTW.Hubs;
using DoAnLTW.Models;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Caching.Memory;

namespace DoAnLTW.Services.Chatbot;

public interface IChatHandoffService
{
    Task<(bool Ok, bool Duplicate, string? Error)> SendAsync(IReadOnlyList<ChatTurn> history, CancellationToken ct);
}

public sealed class ChatHandoffGate(IMemoryCache cache)
{
    private readonly object sync = new();
    public bool TryReserve(int maKh)
    {
        lock (sync)
        {
            if (cache.TryGetValue($"chat-handoff-{maKh}", out _)) return false;
            cache.Set($"chat-handoff-{maKh}", true, TimeSpan.FromSeconds(60));
            return true;
        }
    }
    public void Release(int maKh) { lock (sync) cache.Remove($"chat-handoff-{maKh}"); }
}

public class ChatHandoffService(ICurrentCustomerService current, ISupportChatService support,
    IHubContext<SupportChatHub> hub, ChatHandoffGate? gate = null, ILogger<ChatHandoffService>? logger = null) : IChatHandoffService
{
    private readonly ChatHandoffGate gate = gate ?? new ChatHandoffGate(new MemoryCache(new MemoryCacheOptions()));

    public async Task<(bool Ok, bool Duplicate, string? Error)> SendAsync(IReadOnlyList<ChatTurn> history, CancellationToken ct)
    {
        var turns = history.Where(x => x.Role is "user" or "assistant").TakeLast(6)
            .Select(x => new ChatTurn(x.Role, VietnameseText.CleanForPrompt(x.Content, 130)))
            .Where(x => x.Content.Length > 0).ToArray();
        if (turns.Length == 0) return (false, false, "Vui lòng cung cấp lịch sử trò chuyện hợp lệ.");
        var maKh = await current.GetCustomerIdAsync(ct);
        if (maKh == null) return (false, false, "Tài khoản chưa có hồ sơ khách hàng.");
        if (!gate.TryReserve(maKh.Value)) return (true, true, null);
        var sb = new StringBuilder("[Chuyển từ trợ lý ảo] (Ngữ cảnh do trình duyệt của khách gửi, chưa được xác minh) Khách vừa hỏi trợ lý:");
        foreach (var turn in turns)
        {
            var line = $"\n- {(turn.Role == "user" ? "Khách" : "Trợ lý")}: {turn.Content}";
            if (sb.Length + line.Length > TinNhan.MaxNoiDung) continue;
            sb.Append(line);
        }
        try
        {
            var result = await support.CustomerSendAsync(maKh.Value, sb.ToString(), ct);
            if (!result.Success) { gate.Release(maKh.Value); return (false, false, result.Error); }
            // Tin đã lưu thành công; lỗi phát realtime không được mở lại cửa sổ gửi trùng.
            try { await SupportChatHub.BroadcastCustomerMessageAsync(hub, maKh.Value, result.Value!, ct); }
            catch (Exception ex) when (!ct.IsCancellationRequested) { logger?.LogWarning(ex, "Không đẩy được handoff realtime."); }
            return (true, false, null);
        }
        catch { gate.Release(maKh.Value); throw; }
    }
}
