using DoAnLTW.Services;
using Microsoft.AspNetCore.Mvc;

namespace DoAnLTW.Areas.Admin.Controllers;

public class CustomDesignController(ICustomDesignService service) : AdminBaseController
{
    public async Task<IActionResult> Index(CancellationToken ct) => View(await service.GetAllAsync(ct));

    public async Task<IActionResult> Detail(int id, CancellationToken ct)
    {
        var request = await service.GetAsync(id, ct);
        return request is null ? NotFound() : View(request);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Quote(int id, decimal price, string reply, CancellationToken ct)
    {
        if (!await service.QuoteAsync(id, price, reply, ct)) TempData["DesignError"] = "Yêu cầu đã được xử lý hoặc thông tin báo giá không hợp lệ.";
        return RedirectToAction(nameof(Detail), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Complete(int id, CancellationToken ct)
    {
        if (!await service.CompleteAsync(id, ct)) TempData["DesignError"] = "Yêu cầu chưa được chấp nhận hoặc đã hoàn tất.";
        return RedirectToAction(nameof(Detail), new { id });
    }

    public async Task<IActionResult> Image(int id, CancellationToken ct)
    {
        var image = await service.ReadImageAsync(id, null, true, ct);
        return image is null ? NotFound() : File(image.Value.Bytes, image.Value.ContentType);
    }
}
