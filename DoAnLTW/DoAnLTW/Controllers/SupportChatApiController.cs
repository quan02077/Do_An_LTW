using System.Security.Claims;
using DoAnLTW.Models;
using DoAnLTW.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoAnLTW.Controllers;

/// <summary>
/// đọc lịch sử và số tin chưa đọc của khung chat nhân viên (chỉ GET, gửi tin đi qua SupportChatHub để có thời gian thực).
/// Khách chỉ đọc được cuộc trò chuyện của chính mình (mã khách lấy từ cookie, không nhận từ client);
/// các đường dẫn của nhân viên khóa bằng vai trò Người bán.
/// </summary>
[Route("api/support-chat")]
[Authorize]
public class SupportChatApiController(ISupportChatService service, StaffPresenceTracker presence) : ControllerBase
{
    private const int HistoryTake = 60;

    /// <summary>Lịch sử chat và số tin chưa đọc của khách đang đăng nhập.</summary>
    [HttpGet("me")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Me(CancellationToken ct)
    {
        if (User.IsInRole(Roles.Admin) || User.IsInRole(Roles.Staff)) return Forbid();

        var maKh = await CurrentCustomerIdAsync(ct);
        if (maKh == null) return NotFound(new { error = "Không tìm thấy hồ sơ khách hàng." });

        var history = await service.GetCustomerHistoryAsync(maKh.Value, HistoryTake, ct);
        var unread = await service.CountUnreadForCustomerAsync(maKh.Value, ct);
        return Ok(new { history, unread, staffOnline = presence.IsOnline });
    }

    /// <summary>Đếm tin chưa đọc của khách hoặc toàn bộ cửa hàng đối với nhân viên.</summary>
    [HttpGet("unread")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Unread(CancellationToken ct)
    {
        if (User.IsInRole(Roles.Admin) || User.IsInRole(Roles.Staff)) return Ok(new { unread = await service.CountUnreadForStaffAsync(ct) });

        var maKh = await CurrentCustomerIdAsync(ct);
        return Ok(new { unread = maKh == null ? 0 : await service.CountUnreadForCustomerAsync(maKh.Value, ct) });
    }

    /// <summary>Liệt kê các cuộc trò chuyện cho nhân viên.</summary>
    [HttpGet("conversations")]
    [Authorize(Roles = Roles.BackOffice)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Conversations(CancellationToken ct) =>
        Ok(await service.ListConversationsAsync(ct));

    /// <summary>Lấy tối đa 60 tin trong cuộc trò chuyện với khách.</summary>
    [HttpGet("conversations/{maKh:int}")]
    [Authorize(Roles = Roles.BackOffice)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Conversation(int maKh, CancellationToken ct)
    {
        var messages = await service.GetConversationAsync(maKh, HistoryTake, ct);
        return messages == null ? NotFound(new { error = "Không tìm thấy khách hàng này." }) : Ok(messages);
    }

    private async Task<int?> CurrentCustomerIdAsync(CancellationToken ct) =>
        int.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var maTk) ? await service.GetCustomerIdAsync(maTk, ct) : null;
}
