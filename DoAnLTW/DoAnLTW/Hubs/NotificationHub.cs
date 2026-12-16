using System.Security.Claims;
using DoAnLTW.Data;
using DoAnLTW.Models;
using DoAnLTW.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace DoAnLTW.Hubs;

// hub thông báo thời gian thực: chỉ gán nhóm phía server theo claim đăng nhập,
// không mở phương thức public cho client tự tham gia nhóm hay truyền mã khách.
[Authorize]
public class NotificationHub(DbContext_TuiXach db, AccountConnectionTracker connections) : Hub
{
    internal const string AdminGroup = "admins";
    internal static string CustomerGroup(int maKh) => $"customer-{maKh}";

    public override async Task OnConnectedAsync()
    {
        var accountValue = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!int.TryParse(accountValue, out var maTk))
        {
            Context.Abort();
            return;
        }

        var account = await db.TaiKhoans
            .AsNoTracking()
            .Where(x => x.maTK == maTk)
            .Select(x => new { x.vaiTro, x.PhienQuyen })
            .SingleOrDefaultAsync(Context.ConnectionAborted);

        var versionClaim = Context.User?.FindFirst(TaiKhoan.PermissionVersionClaim)?.Value;
        if (account is null
            || (int.TryParse(versionClaim, out var parsedVersion) && parsedVersion != account.PhienQuyen))
        {
            Context.Abort();
            return;
        }

        if (account.vaiTro is Roles.Admin or Roles.Staff)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, AdminGroup, Context.ConnectionAborted);
            connections.Register(maTk, Context.ConnectionId, Context.Abort);
        }
        else
        {
            var maKh = await db.KhachHangs
                .AsNoTracking()
                .Where(x => x.maTK == maTk)
                .Select(x => (int?)x.maKH)
                .SingleOrDefaultAsync(Context.ConnectionAborted);

            if (maKh.HasValue)
            {
                await Groups.AddToGroupAsync(Context.ConnectionId, CustomerGroup(maKh.Value), Context.ConnectionAborted);
            }
        }

        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        connections.Unregister(Context.ConnectionId);
        await base.OnDisconnectedAsync(exception);
    }
}
