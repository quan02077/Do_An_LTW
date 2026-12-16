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
    /// <summary>Liệt kê ảnh banner đang lưu.</summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> List(CancellationToken ct) => Ok(await db.BannerAnhCaches.AsNoTracking()
        .Where(x => x.Khoa != null).Select(x => new { x.Khoa, x.NguonAnh, x.CapNhatLuc }).ToListAsync(ct));

    /// <summary>Lấy ảnh banner theo khóa; hỗ trợ ETag.</summary>
    [HttpGet("{khoa}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status304NotModified)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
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

    /// <summary>Tải ảnh JPEG lên banner (Admin, tối đa 6 MB).</summary>
    [HttpPost("{khoa}")]
    [Authorize(Roles = Roles.Admin)]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(6_100_000)]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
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
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ConcurrencyGuard.IsDuplicateKey(ex))
        {
            db.ChangeTracker.Clear();
            row = await db.BannerAnhCaches.SingleAsync(x => x.Khoa == khoa, ct);
            row.DuLieu = bytes;
            row.CreditUrl = "";
            row.NguonAnh = "upload";
            row.ContentType = "image/jpeg";
            row.CapNhatLuc = DateTime.UtcNow;
            await db.SaveChangesAsync(ct);
        }
        return NoContent();
    }

    /// <summary>Xóa ảnh banner theo khóa (Admin).</summary>
    [HttpDelete("{khoa}")]
    [Authorize(Roles = Roles.Admin)]
    [ValidateAntiForgeryToken]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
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
