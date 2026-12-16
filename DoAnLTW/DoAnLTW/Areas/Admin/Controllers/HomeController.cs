using DoAnLTW.Areas.Admin.Services;
using DoAnLTW.Services;
using Microsoft.AspNetCore.Mvc;

namespace DoAnLTW.Areas.Admin.Controllers;
public class HomeController(IAdminStatsService statsService) : AdminBaseController
{
    // get: /admin hoac /admin/home hoac /admin/home/index
    public async Task<IActionResult> Index(int days, CancellationToken ct)
    {
        var model = await statsService.GetAsync(days, ct);
        return View(model);
    }

    public async Task<IActionResult> RevenueCsv(DateTime? from, DateTime? to, CancellationToken ct)
    {
        var end = to ?? VietnamTime.Now.Date;
        var start = from ?? end.AddDays(-29);
        var (min, max) = (new DateTime(2000, 1, 1), new DateTime(2100, 12, 31));
        if (start < min || end > max || start > end || (end - start).TotalDays > 366) return BadRequest("Khoảng ngày không hợp lệ.");
        return File(await statsService.ExportRevenueCsvAsync(start, end, ct), "text/csv; charset=utf-8", "doanh-thu.csv");
    }
}
