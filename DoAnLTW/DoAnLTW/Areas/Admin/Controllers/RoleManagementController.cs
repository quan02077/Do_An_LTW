using DoAnLTW.Areas.Admin.Services;
using DoAnLTW.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoAnLTW.Areas.Admin.Controllers;

[Authorize(Roles = Roles.Admin)]
public class RoleManagementController(IRoleManagementService service) : AdminBaseController
{
    public async Task<IActionResult> Index(CancellationToken ct) => View(await service.ListAsync(ct));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetStaff(int id, bool staff, CancellationToken ct)
    {
        try { await service.SetStaffAsync(id, staff, ct); TempData["RoleSuccess"] = "Đã cập nhật quyền nhân viên."; }
        catch (Exception ex) when (ex is KeyNotFoundException or InvalidOperationException)
        { TempData["RoleError"] = ex.Message; }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetVip(int id, bool vip, CancellationToken ct)
    {
        try { await service.SetVipAsync(id, vip, ct); TempData["RoleSuccess"] = "Đã cập nhật quyền VIP."; }
        catch (Exception ex) when (ex is KeyNotFoundException or InvalidOperationException)
        { TempData["RoleError"] = ex.Message; }
        return RedirectToAction(nameof(Index));
    }
}
