using System.Text.RegularExpressions;

namespace DoAnLTW.Tests.Controllers;

public class StaticAssetsNoCdnTests
{
    private static readonly string[] ForbiddenHosts =
    [
        "cdn.jsdelivr.net",
        "fonts.googleapis.com",
        "fonts.gstatic.com",
        "unpkg.com",
        "cdnjs.cloudflare.com",
        "img.vietqr.io",
        "tile.openstreetmap.org",
        "nominatim.openstreetmap.org"
    ];

    private static string FindAppRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, "DoAnLTW", "DoAnLTW", "DoAnLTW.csproj");
            if (File.Exists(candidate))
                return Path.GetDirectoryName(candidate)!;
            dir = dir.Parent;
        }
        throw new DirectoryNotFoundException("Không tìm thấy thư mục dự án DoAnLTW.");
    }

    [Fact]
    public void ViewsAndClientAssets_ContainNoExternalCdnOrDirectThirdPartyApiUrls()
    {
        var appRoot = FindAppRoot();
        var folders = new[]
        {
            Path.Combine(appRoot, "Views"),
            Path.Combine(appRoot, "Areas"),
            Path.Combine(appRoot, "wwwroot", "css"),
            Path.Combine(appRoot, "wwwroot", "js"),
            Path.Combine(appRoot, "wwwroot", "font")
        };

        var violations = new List<string>();
        foreach (var folder in folders.Where(Directory.Exists))
        {
            foreach (var file in Directory.EnumerateFiles(folder, "*.*", SearchOption.AllDirectories))
            {
                var ext = Path.GetExtension(file);
                if (ext is not (".cshtml" or ".css" or ".js")) continue;

                var content = File.ReadAllText(file);
                // Strip block/HTML comments so attribution/documentation notes aren't flagged
                content = Regex.Replace(content, @"/\*.*?\*/", "", RegexOptions.Singleline);
                content = Regex.Replace(content, @"<!--.*?-->", "", RegexOptions.Singleline);

                foreach (var host in ForbiddenHosts)
                {
                    if (content.Contains(host, StringComparison.OrdinalIgnoreCase))
                    {
                        var rel = Path.GetRelativePath(appRoot, file);
                        violations.Add($"{rel} vẫn chứa {host}");
                    }
                }
            }
        }

        Assert.Empty(violations);
    }

    [Fact]
    public void LocalizedStaticLibrariesAndFonts_ExistOnDisk()
    {
        var wwwroot = Path.Combine(FindAppRoot(), "wwwroot");
        var requiredFiles = new[]
        {
            "lib/bootstrap/css/bootstrap.min.css",
            "lib/bootstrap/js/bootstrap.bundle.min.js",
            "lib/bootstrap-icons/font/bootstrap-icons.min.css",
            "lib/bootstrap-icons/font/fonts/bootstrap-icons.woff2",
            "lib/sweetalert2/sweetalert2.all.min.js",
            "lib/model-viewer/model-viewer.min.js",
            "lib/leaflet/leaflet.css",
            "lib/leaflet/leaflet.js",
            "lib/signalr/signalr.min.js",
            "lib/html5-qrcode/html5-qrcode.min.js",
            "lib/html5-qrcode/LICENSE",
            "font/google-fonts.css",
            "font/fonts.css",
            "font/inter/inter-vietnamese.woff2",
            "font/inter/inter-latin.woff2"
        };

        foreach (var rel in requiredFiles)
        {
            var full = Path.Combine(wwwroot, rel);
            Assert.True(File.Exists(full), $"Thiếu tệp cục bộ: {rel}");
            Assert.True(new FileInfo(full).Length > 0, $"Tệp cục bộ rỗng: {rel}");
        }
    }

    [Fact]
    public void ScanOrder_LoadsVerifiedLocalQrLibrary()
    {
        var appRoot = FindAppRoot();
        var view = File.ReadAllText(Path.Combine(appRoot, "Areas", "Admin", "Views", "ScanOrder", "Index.cshtml"));
        Assert.Contains("~/lib/html5-qrcode/html5-qrcode.min.js\" asp-append-version=\"true\"", view);
        Assert.DoesNotContain("unpkg.com", view, StringComparison.OrdinalIgnoreCase);

        var library = File.ReadAllBytes(Path.Combine(appRoot, "wwwroot", "lib", "html5-qrcode", "html5-qrcode.min.js"));
        using var sha384 = System.Security.Cryptography.SHA384.Create();
        Assert.Equal("c9d8RFSL+u3exBOJ4Yp3HUJXS4znl9f+z66d1y54ig+ea249SpqR+w1wyvXz/lk+",
            Convert.ToBase64String(sha384.ComputeHash(library)));
    }

    [Fact]
    public void BothLayouts_LoadFormGuard_AndFormsWithValidationLoadValidationScripts()
    {
        var appRoot = FindAppRoot();
        Assert.True(File.Exists(Path.Combine(appRoot, "wwwroot", "js", "form-guard.js")));
        foreach (var layout in new[] { "Views/Shared/_Layout_user.cshtml", "Areas/Admin/Views/Shared/_Layout_admin.cshtml" })
            Assert.Contains("form-guard.js", File.ReadAllText(Path.Combine(appRoot, layout)));

        // view có asp-validation-for nhưng không nạp jQuery Validate thì không có kiểm tra phía client.
        var missing = Directory.EnumerateFiles(appRoot, "*.cshtml", SearchOption.AllDirectories)
            .Where(f => !Path.GetFileName(f).StartsWith("_") && !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
            .Select(f => (f, text: File.ReadAllText(f)))
            .Where(x => x.text.Contains("asp-validation-for") && !x.text.Contains("_ValidationScriptsPartial"))
            .Select(x => Path.GetRelativePath(appRoot, x.f)).ToList();
        Assert.Empty(missing);
    }
}
