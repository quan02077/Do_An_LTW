using DoAnLTW.Filters;
using DoAnLTW.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoAnLTW.Controllers;

[Authorize, KhachHangOnly]
public class WishlistController(IWishlistService wishlist, IReviewService reviews, ICurrentCustomerService customer) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct) => View(await wishlist.GetListAsync(await customer.GetRequiredCustomerIdAsync(ct), ct));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Toggle(int maTui, CancellationToken ct)
    {
        var result = await wishlist.ToggleAsync(await customer.GetRequiredCustomerIdAsync(ct), maTui, ct);
        if (!result.Success) return BadRequest(new { ok = false, error = result.Error });
        return Json(new { ok = true, isFavorite = result.Value!.IsFavorite, count = result.Value.Count });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ReviewUpsert(int maTui, int soSao, string? noiDung, CancellationToken ct)
    {
        if (maTui <= 0)
        {
            TempData["ReviewError"] = "Sản phẩm không hợp lệ.";
            return RedirectToAction("Index", "Catalog");
        }

        if (!ModelState.IsValid)
        {
            TempData["ReviewError"] = "Dữ liệu đánh giá không hợp lệ.";
            return RedirectToAction("Detail", "Catalog", new { id = maTui });
        }

        var result = await reviews.UpsertAsync(await customer.GetRequiredCustomerIdAsync(ct), maTui, soSao, noiDung, ct);
        TempData[result.Success ? "ReviewSuccess" : "ReviewError"] = result.Success ? "Đã lưu đánh giá." : result.Error;
        return RedirectToAction("Detail", "Catalog", new { id = maTui });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ReviewDelete(int maTui, int maDG, CancellationToken ct)
    {
        var result = await reviews.DeleteAsync(await customer.GetRequiredCustomerIdAsync(ct), maDG, ct);
        TempData[result.Success ? "ReviewSuccess" : "ReviewError"] = result.Success ? "Đã xóa đánh giá." : result.Error;
        return RedirectToAction("Detail", "Catalog", new { id = maTui });
    }
}
