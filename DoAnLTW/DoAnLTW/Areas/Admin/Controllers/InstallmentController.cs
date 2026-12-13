using DoAnLTW.Services;
using Microsoft.AspNetCore.Mvc;

namespace DoAnLTW.Areas.Admin.Controllers;

public class InstallmentController(IInstallmentService service) : AdminBaseController
{
    public async Task<IActionResult> Index(CancellationToken ct) => View(await service.GetAllAsync(ct));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(int soThang, decimal laiSuat, decimal phi, bool kichHoat, CancellationToken ct)
    {
        var result = await service.SaveAsync(soThang, laiSuat, phi, kichHoat, ct);
        TempData[result.Success ? "InstallmentOk" : "InstallmentError"] = result.Success ? "Đã lưu gói trả góp." : result.Error;
        return RedirectToAction(nameof(Index));
    }
}
