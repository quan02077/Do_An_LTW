using DoAnLTW.Data;
using DoAnLTW.Models;
using DoAnLTW.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DoAnLTW.Controllers;

[ApiController]
[Route("api/banner-images")]
public class BannerImagesController(DbContext_TuiXach db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct) => Ok(await db.BannerAnhCaches.AsNoTracking()
        .Where(x => x.Khoa != null).Select(x => new { x.Khoa, x.NguonAnh, x.CapNhatLuc }).ToListAsync(ct));

    [HttpGet("{khoa}")]
    public async Task<IActionResult> Get(string khoa, CancellationToken ct)
    {
        var row = await db.BannerAnhCaches.AsNoTracking().FirstOrDefaultAsync(x => x.Khoa == khoa, ct);
        if (row == null) return NotFound();
        var etag = $"\"{row.CapNhatLuc.Ticks:x}-{row.Hash}\"";
        Response.Headers.ETag = etag;
        Response.Headers.CacheControl = "public,max-age=86400";
        if (Request.Headers.IfNoneMatch == etag) return StatusCode(304);
        return File(row.DuLieu, row.ContentType);
    }

    [HttpPost("{khoa}")]
    [Authorize(Roles = Roles.Admin)]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(6_100_000)]
    public async Task<IActionResult> Upload(string khoa, IFormFile? file, CancellationToken ct)
    {
        if (!ValidKey(khoa) || file == null || file.ContentType != "image/jpeg" || file.Length is < 3 or > 6_000_000)
            return BadRequest();
        using var stream = new MemoryStream();
        await file.CopyToAsync(stream, ct);
        var bytes = stream.ToArray();
        if (bytes.Length is < 3 or > 6_000_000 || bytes[0] != 0xff || bytes[1] != 0xd8) return BadRequest();
        var row = await db.BannerAnhCaches.FirstOrDefaultAsync(x => x.Khoa == khoa, ct);
        if (row == null)
        {
            row = new BannerAnh { Hash = BannerImageService.HashFor("upload:" + khoa), Khoa = khoa, TuKhoa = khoa };
            db.BannerAnhCaches.Add(row);
        }
        row.DuLieu = bytes;
        row.CreditUrl = "";
        row.NguonAnh = "upload";
        row.ContentType = "image/jpeg";
        row.CapNhatLuc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpDelete("{khoa}")]
    [Authorize(Roles = Roles.Admin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string khoa, CancellationToken ct)
    {
        var row = await db.BannerAnhCaches.FirstOrDefaultAsync(x => x.Khoa == khoa, ct);
        if (row == null) return NotFound();
        db.BannerAnhCaches.Remove(row);
        await db.SaveChangesAsync(ct);
        // Ảnh nguồn seed còn trên đĩa sẽ được nạp lại vào DB ở lần khởi động sau.
        return Ok(new { message = row.NguonAnh == "seed"
            ? "Đã xoá; ảnh seed sẽ được nạp lại khi khởi động."
            : "Đã xoá ảnh." });
    }

    private static bool ValidKey(string key) => key.Length is > 0 and <= 80 &&
        System.Text.RegularExpressions.Regex.IsMatch(key, "^[a-z0-9]+(?:-[a-z0-9]+)*$");
}
