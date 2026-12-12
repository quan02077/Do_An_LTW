using DoAnLTW.Services.Chatbot;
using DoAnLTW.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace DoAnLTW.Controllers;

/// <summary>
/// POST /api/chat: tư vấn túi xách. CHỈ khách đã đăng nhập mới dùng được (chống bot/script đốt hạn mức AI), chưa đăng nhập
/// nhận 401. Vì xác thực bằng cookie nên bắt buộc kèm token chống giả mạo (header RequestVerificationToken, cấu hình trong
/// Program.cs). Thêm giới hạn tốc độ theo tài khoản (policy "chat") và kiểm tra đầu vào chặt. Cố ý KHÔNG dùng [ApiController]
/// để mọi lỗi đầu vào trả về cùng một dạng { "error": "..." } cho trình duyệt.
/// </summary>
[Route("api/chat")]
[Authorize]
public class ChatApiController(
    IChatbotService chatbot,
    IOptions<ChatbotOptions> options,
    ILogger<ChatApiController> logger,
    IChatHandoffService? handoff = null) : ControllerBase
{
    /// <summary>Tư vấn túi xách theo câu hỏi và lịch sử chat của khách.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("chat")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Post([FromBody] ChatRequest? request, CancellationToken ct)
    {
        var o = options.Value;

        var message = request?.Message?.Trim();
        if (string.IsNullOrEmpty(message))
        {
            return BadRequest(new { error = "Vui lòng nhập câu hỏi." });
        }

        if (message.Length > o.MaxMessageChars)
        {
            return BadRequest(new { error = $"Câu hỏi tối đa {o.MaxMessageChars} ký tự." });
        }

        // lịch sử do trình duyệt gửi: chỉ nhận vai user/assistant (không bao giờ nhận "system"), cắt độ dài và số lượng
        var history = (request!.History ?? [])
            .Where(h => h is not null && !string.IsNullOrWhiteSpace(h.Content)
                        && (string.Equals(h.Role, "user", StringComparison.OrdinalIgnoreCase)
                            || string.Equals(h.Role, "assistant", StringComparison.OrdinalIgnoreCase)))
            .TakeLast(o.MaxHistoryAccepted)
            .Select(h => new ChatTurn(h.Role!.ToLowerInvariant(), Truncate(h.Content!.Trim(), o.MaxMessageChars)))
            .ToList();

        try
        {
            return Ok(await chatbot.AskAsync(message, history, ct));
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            return new EmptyResult(); // trình duyệt đã đóng kết nối
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Lỗi không mong đợi khi xử lý /api/chat.");
            return StatusCode(StatusCodes.Status500InternalServerError, new { error = "Hệ thống đang bận, vui lòng thử lại sau ít phút." });
        }
    }

    private static string Truncate(string text, int max) => text.Length <= max ? text : text[..max];

    [HttpPost("handoff")]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("chat-handoff")]
    public async Task<IActionResult> Handoff([FromBody] ChatHandoffRequest? request, CancellationToken ct)
    {
        if (handoff == null) return StatusCode(503, new { error = "Hỗ trợ đang tạm gián đoạn." });
        if (request?.History is null || request.History.Count > 20)
            return BadRequest(new { error = "Lịch sử trò chuyện không hợp lệ hoặc quá dài." });
        var history = request.History.Where(x => x is not null
            && (string.Equals(x.Role, "user", StringComparison.OrdinalIgnoreCase)
                || string.Equals(x.Role, "assistant", StringComparison.OrdinalIgnoreCase))).TakeLast(6)
            .Select(x => new ChatTurn(x.Role?.ToLowerInvariant() ?? "", Truncate(x.Content ?? "", 500))).ToArray();
        try
        {
            var result = await handoff.SendAsync(history, ct);
            return result.Ok ? Ok(new { ok = true, duplicate = result.Duplicate }) : BadRequest(new { error = result.Error });
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { return new EmptyResult(); }
        catch (Exception ex)
        {
            logger.LogError(ex, "Lỗi khi chuyển chat sang nhân viên.");
            return StatusCode(500, new { error = "Hệ thống đang bận, vui lòng thử lại sau ít phút." });
        }
    }
}
