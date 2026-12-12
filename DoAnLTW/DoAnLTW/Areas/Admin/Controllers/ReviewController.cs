using DoAnLTW.Data;
using DoAnLTW.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DoAnLTW.Areas.Admin.Controllers;

public class ReviewController(DbContext_TuiXach db, IReviewService reviews) : AdminBaseController
{
    public async Task<IActionResult> Index(int page = 1, CancellationToken ct = default)
    {
        var totalPages = Math.Max(1, (await db.DanhGias.CountAsync(ct) + 19) / 20);
        page = Math.Clamp(page, 1, totalPages);
        ViewBag.Page = page;
        ViewBag.TotalPages = totalPages;
        return View(await db.DanhGias.AsNoTracking().Include(x => x.KhachHang).Include(x => x.TuiXach)
            .OrderByDescending(x => x.ngayTao).ThenByDescending(x => x.maDG).Skip((page - 1) * 20).Take(20).ToListAsync(ct));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var result = await reviews.DeleteByStaffAsync(id, ct);
        TempData[result.Success ? "ReviewSuccess" : "ReviewError"] = result.Success ? "Đã xóa đánh giá." : result.Error;
        return RedirectToAction(nameof(Index));
    }
}
