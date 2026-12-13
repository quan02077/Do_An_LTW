using DoAnLTW.Filters;
using DoAnLTW.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace DoAnLTW.Controllers;

/// <summary>Thu cũ đổi mới: khách gửi yêu cầu, xem giá ước tính và tra cứu bằng mã (chỉ chủ yêu cầu).</summary>
[Authorize, KhachHangOnly]
public class TradeInController(ITradeInService service, ICurrentCustomerService customer) : Controller
{
    public async Task<IActionResult> Create(CancellationToken ct)
    {
        ViewBag.Prices = await service.GetPricesAsync(ct);
        return View(new TradeInInput());
    }

    [HttpPost, ValidateAntiForgeryToken, EnableRateLimiting("trade-in")]
    public async Task<IActionResult> Create(TradeInInput input, CancellationToken ct)
    {
        if (ModelState.IsValid)
        {
            var result = await service.CreateAsync(await customer.GetRequiredCustomerIdAsync(ct), input, ct);
            if (result.Success)
            {
                TempData["TradeInSuccess"] = "Đã gửi yêu cầu thu cũ. Cửa hàng sẽ duyệt và chốt giá cho bạn.";
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, result.Error ?? "Không thể gửi yêu cầu.");
        }
        ViewBag.Prices = await service.GetPricesAsync(ct);
        return View(input);
    }

    public async Task<IActionResult> Index(CancellationToken ct) =>
        View(await service.GetMineAsync(await customer.GetRequiredCustomerIdAsync(ct), ct));

    /// <summary>Tra cứu theo mã: yêu cầu của người khác trả 404 như mã không tồn tại (không lộ sự tồn tại).</summary>
    [HttpGet("/TradeIn/Lookup/{code}")]
    public async Task<IActionResult> Lookup(string code, CancellationToken ct)
    {
        var request = await service.GetByCodeAsync(await customer.GetRequiredCustomerIdAsync(ct), code, ct);
        return request is null ? NotFound() : View("Detail", request);
    }

    public async Task<IActionResult> Image(int id, CancellationToken ct)
    {
        var image = await service.ReadImageAsync(id, await customer.GetRequiredCustomerIdAsync(ct), false, ct);
        return image is null ? NotFound() : File(image.Value.Bytes, image.Value.ContentType);
    }
}
