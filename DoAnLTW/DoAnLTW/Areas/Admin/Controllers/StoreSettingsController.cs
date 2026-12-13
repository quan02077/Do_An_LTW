using System.Security.Claims;
using DoAnLTW.Models;
using DoAnLTW.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoAnLTW.Areas.Admin.Controllers;

[Authorize(Roles = Roles.Admin)]
public class StoreSettingsController(IStoreSettingsService storeSettings) : AdminBaseController
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var snapshot = await storeSettings.GetAsync(ct);
        ViewBag.AuditLogs = await storeSettings.GetAuditLogsAsync(50, ct);
        return View(StoreSettingsEditViewModel.FromSnapshot(snapshot));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(StoreSettingsEditViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.AuditLogs = await storeSettings.GetAuditLogsAsync(50, ct);
            return View(model);
        }

        var accountId = int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var parsedId) ? parsedId : 0;
        var username = User.Identity?.Name ?? "admin";

        try
        {
            await storeSettings.UpdateAsync(model, accountId, username, ct);
            TempData["SettingsSuccess"] = "Đã lưu cấu hình cửa hàng và cập nhật bộ đệm.";
            return RedirectToAction(nameof(Index));
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            ViewBag.AuditLogs = await storeSettings.GetAuditLogsAsync(50, ct);
            return View(model);
        }
    }
}
