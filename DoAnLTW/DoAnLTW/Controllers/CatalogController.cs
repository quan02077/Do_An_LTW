using DoAnLTW.Services;
using Microsoft.AspNetCore.Mvc;

namespace DoAnLTW.Controllers;

public class CatalogController(ICatalogService catalogService) : Controller
{
    private static List<int> ReadIds(string? raw, int limit) => (raw ?? string.Empty)
        .Split(',', StringSplitOptions.RemoveEmptyEntries)
        .Select(x => int.TryParse(x, out var id) && id > 0 ? id : 0)
        .Where(x => x > 0).Distinct().Take(limit).ToList();

    private void SaveIds(string name, IEnumerable<int> ids) => Response.Cookies.Append(name,
        string.Join(',', ids), new CookieOptions { HttpOnly = true, SameSite = SameSiteMode.Lax,
            Secure = Request.IsHttps, MaxAge = TimeSpan.FromDays(30) });

    // 1. Danh sach san pham & bo loc
    public async Task<IActionResult> Index(
        string? category,
        string? brand,
        string? q,
        string? priceRange,
        string? sort,
        CancellationToken ct,
        int page = 1,
        string? occasion = null)
    {
        var viewModel = await catalogService.GetCatalogAsync(category, brand, q, priceRange, sort, ct, page, occasion);
        return View(viewModel);
    }

    // 2. Chi tiet san pham
    public async Task<IActionResult> Detail(int? id, CancellationToken ct)
    {
        if (id == null)
        {
            return RedirectToAction(nameof(Index));
        }

        var viewModel = await catalogService.GetDetailAsync(id.Value, ct);
        if (viewModel == null)
        {
            return NotFound();
        }

        var recent = ReadIds(Request.Cookies["basau_recent"], 8);
        recent.Remove(id.Value);
        recent.Insert(0, id.Value);
        SaveIds("basau_recent", recent.Take(8));
        ViewBag.RecentProducts = await catalogService.GetCardsAsync(recent.Where(x => x != id.Value).Take(7).ToList(), ct);

        return View(viewModel);
    }

    [HttpGet]
    public async Task<IActionResult> Compare(int? add, int? remove, CancellationToken ct)
    {
        var ids = ReadIds(Request.Cookies["basau_compare"], 3);
        if (remove is > 0) ids.Remove(remove.Value);
        if (add is > 0 && !ids.Contains(add.Value) && ids.Count < 3 && await catalogService.GetDetailAsync(add.Value, ct) is not null)
            ids.Add(add.Value);
        SaveIds("basau_compare", ids);
        var products = new List<DoAnLTW.ViewModels.ProductDetailViewModel>();
        foreach (var id in ids)
            if (await catalogService.GetDetailAsync(id, ct) is { } product) products.Add(product);
        return View(products);
    }
}
