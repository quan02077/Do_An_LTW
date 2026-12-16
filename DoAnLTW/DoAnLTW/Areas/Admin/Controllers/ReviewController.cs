using DoAnLTW.Services;
using Microsoft.AspNetCore.Mvc;

namespace DoAnLTW.Areas.Admin.Controllers;

public class ReviewController(IReviewService reviews) : AdminBaseController
{
    public async Task<IActionResult> Index(int page = 1, CancellationToken ct = default)
    {
        var result = await reviews.GetAdminPageAsync(page, ct);
        ViewBag.Page = result.Page;
        ViewBag.TotalPages = result.TotalPages;
        return View(result.Items);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var result = await reviews.DeleteByStaffAsync(id, ct);
        TempData[result.Success ? "ReviewSuccess" : "ReviewError"] = result.Success ? "Đã xóa đánh giá." : result.Error;
        return RedirectToAction(nameof(Index));
    }
}
