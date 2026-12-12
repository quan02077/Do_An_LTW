using DoAnLTW.Data;
using DoAnLTW.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DoAnLTW.Areas.Admin.Controllers;

public class ReviewController(DbContext_TuiXach db, IReviewService reviews) : AdminBaseController
{
    public async Task<IActionResult> Index(int page = 1, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        ViewBag.Page = page;
        ViewBag.TotalPages = Math.Max(1, (await db.DanhGias.CountAsync(ct) + 19) / 20);
        return View(await db.DanhGias.AsNoTracking().Include(x => x.KhachHang).Include(x => x.TuiXach)
            .OrderByDescending(x => x.ngayTao).Skip((page - 1) * 20).Take(20).ToListAsync(ct));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await reviews.DeleteByStaffAsync(id, ct);
        return RedirectToAction(nameof(Index));
    }
}
