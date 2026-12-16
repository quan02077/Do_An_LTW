using DoAnLTW.Areas.Admin.Services;
using Microsoft.AspNetCore.Mvc;

namespace DoAnLTW.Areas.Admin.Controllers;

public class HomeController(IAdminStatsService statsService) : AdminBaseController
{
    // GET: /Admin, /Admin/Home hoặc /Admin/Home/Index
    public async Task<IActionResult> Index(int days, CancellationToken ct)
    {
        var model = await statsService.GetStatsAsync(days, ct);
        return View(model);
    }

    // GET: /Admin/Home/RevenueCsv
    public async Task<IActionResult> RevenueCsv(DateTime? from, DateTime? to, CancellationToken ct)
    {
        var end = to ?? VietnamTime.Now.Date;
        if (end < new DateTime(2000, 1, 1) || end > new DateTime(2100, 12, 31))
            return BadRequest("Khoảng ngày không hợp lệ.");

        var start = from ?? end.AddDays(-29);
        if (start < new DateTime(2000, 1, 1) || start > end || (end - start).TotalDays > 366)
            return BadRequest("Khoảng ngày không hợp lệ.");

        var csv = await statsService.ExportRevenueCsvAsync(start, end, ct);
        return File(csv, "text/csv; charset=utf-8", "doanh-thu.csv");
    }
}
