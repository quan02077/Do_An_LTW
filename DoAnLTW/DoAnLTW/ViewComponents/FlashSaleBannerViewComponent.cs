using DoAnLTW.Services;
using DoAnLTW.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace DoAnLTW.ViewComponents;

public class FlashSaleBannerViewComponent(IPromotionBannerService bannerService, IWebHostEnvironment environment) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync()
    {
        var banner = await bannerService.GetAsync(HttpContext.RequestAborted);
        var modelDir = Path.Combine(environment.WebRootPath, "models");
        var modelPath = Directory.Exists(modelDir)
            ? Directory.EnumerateFiles(modelDir, "*.glb").Order(StringComparer.OrdinalIgnoreCase).FirstOrDefault()
            : null;
        var poster = new[] { "poster.webp", "poster.png", "poster.jpg" }
            .FirstOrDefault(name => System.IO.File.Exists(Path.Combine(modelDir, name)));

        var frameUrls = new List<string>();
        var framesDir = Path.Combine(environment.WebRootPath, "images", "bag360");
        if (modelPath == null && Directory.Exists(framesDir))
        {
            string[] extensions = [".webp", ".jpg", ".jpeg", ".png"];
            frameUrls = Directory.EnumerateFiles(framesDir)
                .Where(path => extensions.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase))
                .Order(StringComparer.OrdinalIgnoreCase)
                .Select(path => Url.Content("~/images/bag360/" + Uri.EscapeDataString(Path.GetFileName(path)))!)
                .ToList();
        }

        var defaultImage = Url.Content("~/HinhAnh/tui1_1.png")!;
        return View(new FlashSaleBannerViewModel(
            banner,
            modelPath == null ? null : Url.Content("~/models/" + Uri.EscapeDataString(Path.GetFileName(modelPath))),
            poster == null ? defaultImage : Url.Content("~/models/" + poster)!,
            frameUrls.Count >= 2 ? frameUrls : [defaultImage]));
    }
}
