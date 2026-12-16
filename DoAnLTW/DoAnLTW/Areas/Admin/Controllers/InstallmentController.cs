using DoAnLTW.Areas.Admin.ViewModels;
using DoAnLTW.Models;
using DoAnLTW.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoAnLTW.Areas.Admin.Controllers;

[Authorize(Roles = Roles.Admin)]
public class InstallmentController(IInstallmentService service) : AdminBaseController
{
    public async Task<IActionResult> Index(CancellationToken ct) =>
        View(new InstallmentFormViewModel { Plans = await service.GetAllAsync(ct) });

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(InstallmentFormViewModel input, CancellationToken ct)
    {
        input ??= new InstallmentFormViewModel();
        if (!ModelState.IsValid)
        {
            input.Plans = await service.GetAllAsync(ct);
            return View(input);
        }

        var result = await service.SaveAsync(input.SoThang!.Value, input.LaiSuat!.Value, input.Phi!.Value, input.KichHoat, ct);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            input.Plans = await service.GetAllAsync(ct);
            return View(input);
        }

        TempData["InstallmentOk"] = "Đã lưu gói trả góp.";
        return RedirectToAction(nameof(Index));
    }
}
