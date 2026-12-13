using DoAnLTW.Services;
using Microsoft.AspNetCore.Mvc;

namespace DoAnLTW.Areas.Admin.Controllers;

public class TradeInController(ITradeInService service) : AdminBaseController
{
    public async Task<IActionResult> Index(CancellationToken ct) => View(await service.GetAllAsync(ct));

    public async Task<IActionResult> Detail(int id, CancellationToken ct)
    {
        var request = await service.GetAsync(id, ct);
        return request is null ? NotFound() : View(request);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id, decimal price, string? reply, CancellationToken ct)
    {
        if (!await service.ApproveAsync(id, price, reply, ct)) TempData["TradeInError"] = "Yêu cầu đã được xử lý hoặc giá chốt không hợp lệ.";
        return RedirectToAction(nameof(Detail), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id, string reason, CancellationToken ct)
    {
        if (!await service.RejectAsync(id, reason, ct)) TempData["TradeInError"] = "Yêu cầu đã được xử lý hoặc chưa nhập lý do.";
        return RedirectToAction(nameof(Detail), new { id });
    }

    public async Task<IActionResult> Prices(CancellationToken ct) => View(await service.GetPricesAsync(ct));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Prices(string hang, string tinhTrang, decimal price, CancellationToken ct)
    {
        var result = await service.UpsertPriceAsync(hang, tinhTrang, price, ct);
        TempData[result.Success ? "TradeInOk" : "TradeInError"] = result.Success ? "Đã lưu bảng giá thu." : result.Error;
        return RedirectToAction(nameof(Prices));
    }

    public async Task<IActionResult> Image(int id, CancellationToken ct)
    {
        var image = await service.ReadImageAsync(id, null, true, ct);
        return image is null ? NotFound() : File(image.Value.Bytes, image.Value.ContentType);
    }
}
