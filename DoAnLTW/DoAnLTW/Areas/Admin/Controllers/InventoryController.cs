using System.Security.Claims;
using DoAnLTW.Areas.Admin.Services;
using DoAnLTW.Areas.Admin.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace DoAnLTW.Areas.Admin.Controllers;

public sealed class InventoryController(IInventoryService inventoryService) : AdminBaseController
{
    public async Task<IActionResult> Index(int? productId, string? type, DateTime? from, DateTime? to, int page = 1)
    {
        var history = await inventoryService.GetHistoryAsync(productId, type, from, to, page);
        ViewBag.Total = history.Total;
        ViewBag.Page = history.Page;
        return View(history.Rows);
    }

    public async Task<IActionResult> Export(int? productId, string? type, DateTime? from, DateTime? to)
    {
        var csv = await inventoryService.ExportCsvAsync(productId, type, from, to);
        return File(csv, "text/csv; charset=utf-8", "lich-su-ton-kho.csv");
    }

    public async Task<IActionResult> Receive()
    {
        ViewBag.Products = await inventoryService.GetProductOptionsAsync();
        return View(new ReceiptInput { RequestKey = Guid.NewGuid().ToString("N"), Lines = [new ReceiptLineInput()] });
    }

    private async Task<IActionResult> ReceiveFormAsync(ReceiptInput input, string? error, CancellationToken ct)
    {
        if (!string.IsNullOrEmpty(error)) ModelState.AddModelError(string.Empty, error);
        ViewBag.Products = await inventoryService.GetProductOptionsAsync(ct);
        input.Lines ??= [];
        if (input.Lines.Count == 0) input.Lines.Add(new ReceiptLineInput());
        return View("Receive", input);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Receive(ReceiptInput input, CancellationToken cancellationToken)
    {
        input ??= new ReceiptInput();
        if (!ModelState.IsValid)
            return await ReceiveFormAsync(input, null, cancellationToken);

        int? actorId = int.TryParse(User?.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
        var result = await inventoryService.ReceiveAsync(input, actorId, cancellationToken);
        if (!result.Success) return await ReceiveFormAsync(input, result.Error, cancellationToken);

        return RedirectToAction(nameof(Index));
    }
}
