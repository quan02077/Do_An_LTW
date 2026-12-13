using DoAnLTW.Models;
using DoAnLTW.Filters;
using DoAnLTW.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace DoAnLTW.Controllers;

[Authorize, KhachHangOnly]
public class CustomDesignController(ICustomDesignService service, ICurrentCustomerService customer) : Controller
{
    public IActionResult Create() => View(new CustomDesignInput());

    [HttpPost, ValidateAntiForgeryToken, EnableRateLimiting("custom-design")]
    public async Task<IActionResult> Create(CustomDesignInput input, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View(input);
        var result = await service.CreateAsync(await customer.GetRequiredCustomerIdAsync(ct), input, ct);
        if (!result.Success) { ModelState.AddModelError(string.Empty, result.Error ?? "Không thể gửi yêu cầu."); return View(input); }
        TempData["DesignSuccess"] = "Đã gửi yêu cầu thiết kế. Cửa hàng sẽ sớm phản hồi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Index(CancellationToken ct) =>
        View(await service.GetMineAsync(await customer.GetRequiredCustomerIdAsync(ct), ct));

    public async Task<IActionResult> Detail(int id, CancellationToken ct)
    {
        var request = await service.GetOwnedAsync(await customer.GetRequiredCustomerIdAsync(ct), id, ct);
        return request is null ? NotFound() : View(request);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Decide(int id, bool accept, CancellationToken ct)
    {
        var success = await service.DecideAsync(await customer.GetRequiredCustomerIdAsync(ct), id, accept, ct);
        if (!success) return NotFound();
        return RedirectToAction(nameof(Detail), new { id });
    }

    public async Task<IActionResult> Image(int id, CancellationToken ct)
    {
        var image = await service.ReadImageAsync(id, await customer.GetRequiredCustomerIdAsync(ct), false, ct);
        return image is null ? NotFound() : File(image.Value.Bytes, image.Value.ContentType);
    }
}
