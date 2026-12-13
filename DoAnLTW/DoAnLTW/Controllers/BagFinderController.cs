using DoAnLTW.Data;
using DoAnLTW.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DoAnLTW.Controllers;

public class BagFinderController(IBagFinderService finder, DbContext_TuiXach db) : Controller
{
    [HttpGet("/Catalog/Quiz")]
    public async Task<IActionResult> Index([FromQuery] BagFinderInput input, CancellationToken ct)
    {
        ViewBag.Occasions = await db.DipTangs.AsNoTracking().OrderBy(x => x.Ten).ToListAsync(ct);
        ViewBag.Submitted = Request.Query.Count > 0;
        ViewBag.Results = ViewBag.Submitted ? await finder.FindAsync(input, ct) : (IReadOnlyList<BagMatch>)[];
        return View(input);
    }
}
