using DoAnLTW.Services;
using Microsoft.AspNetCore.Mvc;

namespace DoAnLTW.Controllers;

public class BagFinderController(IBagFinderService finder) : Controller
{
    [HttpGet("/Catalog/Quiz")]
    public async Task<IActionResult> Index([FromQuery] BagFinderInput input, CancellationToken ct)
    {
        ViewBag.Occasions = await finder.GetOccasionsAsync(ct);
        ViewBag.Submitted = Request.Query.Count > 0;
        ViewBag.Results = ViewBag.Submitted ? await finder.FindAsync(input, ct) : (IReadOnlyList<BagMatch>)[];
        return View(input);
    }
}
