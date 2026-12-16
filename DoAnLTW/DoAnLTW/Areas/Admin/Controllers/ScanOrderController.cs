using System.Globalization;
using DoAnLTW.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DoAnLTW.Areas.Admin.Controllers;

public sealed class ScanOrderController(DbContext_TuiXach db) : AdminBaseController
{
    [HttpGet]
    public IActionResult Index() => View();

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Resolve([FromForm] string? raw, CancellationToken ct)
    {
        var id = ParseOrderId(raw);
        if (id is null || !await db.DonHangs.AnyAsync(x => x.maDH == id.Value, ct))
            return Json(new { found = false, message = "Không tìm thấy đơn" });
        return Json(new { found = true, url = Url.Action("Detail", "AdminOrder", new { area = "Admin", id }) });
    }

    public static int? ParseOrderId(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw) || raw.Length > 2048) return null;
        var code = raw.Trim();
        if (Uri.TryCreate(code, UriKind.Absolute, out var uri))
        {
            if (uri.Scheme is not ("http" or "https") || !uri.AbsolutePath.Equals("/Warranty", StringComparison.OrdinalIgnoreCase)) return null;
            var query = Microsoft.AspNetCore.WebUtilities.QueryHelpers.ParseQuery(uri.Query);
            if (!query.TryGetValue("maDon", out var value) || value.Count != 1) return null;
            code = value.ToString();
        }
        if (code.StartsWith("DH", StringComparison.OrdinalIgnoreCase)) code = code[2..];
        if (code.Length is < 1 or > 10 || !code.All(c => c is >= '0' and <= '9')) return null;
        return int.TryParse(code, NumberStyles.None, CultureInfo.InvariantCulture, out var id) && id > 0 ? id : null;
    }
}
