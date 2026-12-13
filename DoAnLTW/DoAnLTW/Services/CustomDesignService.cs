using System.ComponentModel.DataAnnotations;
using DoAnLTW.Data;
using DoAnLTW.Models;
using DoAnLTW.Hubs;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.SignalR;

namespace DoAnLTW.Services;

public sealed class CustomDesignInput
{
    [Required, StringLength(80)] public string LoaiTui { get; set; } = string.Empty;
    [Required, StringLength(80)] public string MauSac { get; set; } = string.Empty;
    [Required, StringLength(100)] public string ChatLieu { get; set; } = string.Empty;
    [Range(100000, 1000000000)] public decimal NganSach { get; set; }
    [StringLength(1000)] public string? GhiChu { get; set; }
    public List<IFormFile> AnhThamKhao { get; set; } = new();
}

public interface ICustomDesignService
{
    Task<ServiceResult> CreateAsync(int customerId, CustomDesignInput input, CancellationToken ct = default);
    Task<List<YeuCauThietKe>> GetMineAsync(int customerId, CancellationToken ct = default);
    Task<List<YeuCauThietKe>> GetAllAsync(CancellationToken ct = default);
    Task<YeuCauThietKe?> GetOwnedAsync(int customerId, int id, CancellationToken ct = default);
    Task<YeuCauThietKe?> GetAsync(int id, CancellationToken ct = default);
    Task<bool> QuoteAsync(int id, decimal price, string reply, CancellationToken ct = default);
    Task<bool> DecideAsync(int customerId, int id, bool accept, CancellationToken ct = default);
    Task<bool> CompleteAsync(int id, CancellationToken ct = default);
    Task<(byte[] Bytes, string ContentType)?> ReadImageAsync(int imageId, int? customerId, bool staff, CancellationToken ct = default);
}

public sealed class CustomDesignService(DbContext_TuiXach db, IWebHostEnvironment env,
    IHubContext<NotificationHub>? hub = null) : ICustomDesignService
{
    private const long MaxImageBytes = 2 * 1024 * 1024;
    private string StorageDirectory => Path.Combine(env.ContentRootPath, "App_Data", "DesignRequests");

    public async Task<ServiceResult> CreateAsync(int customerId, CustomDesignInput input, CancellationToken ct = default)
    {
        var files = input.AnhThamKhao ?? [];
        if (files.Count > 3) return ServiceResult.Fail("Chỉ được gửi tối đa 3 ảnh tham khảo.");
        var validated = new List<(IFormFile File, string Type, string Extension)>();
        foreach (var file in files)
        {
            if (file.Length <= 0 || file.Length > MaxImageBytes)
                return ServiceResult.Fail("Mỗi ảnh phải có dung lượng từ 1 byte đến 2 MB.");
            var extension = Path.GetExtension(Path.GetFileName(file.FileName)).ToLowerInvariant();
            if (extension is not (".jpg" or ".jpeg" or ".png" or ".webp"))
                return ServiceResult.Fail("Ảnh phải có định dạng JPG, PNG hoặc WebP.");
            await using var stream = file.OpenReadStream();
            var header = new byte[12];
            var count = await stream.ReadAsync(header, ct);
            var type = count >= 3 && header[0] == 0xff && header[1] == 0xd8 && header[2] == 0xff ? "image/jpeg"
                : count >= 8 && header.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }) ? "image/png"
                : count >= 12 && header.AsSpan(0, 4).SequenceEqual("RIFF"u8) && header.AsSpan(8, 4).SequenceEqual("WEBP"u8) ? "image/webp" : null;
            if (type is null || (type == "image/jpeg" && extension is not (".jpg" or ".jpeg")) ||
                (type == "image/png" && extension != ".png") || (type == "image/webp" && extension != ".webp"))
                return ServiceResult.Fail("Nội dung ảnh không khớp định dạng tệp.");
            validated.Add((file, type, extension));
        }

        Directory.CreateDirectory(StorageDirectory);
        var saved = new List<string>();
        try
        {
            var request = new YeuCauThietKe { MaKH = customerId, LoaiTui = input.LoaiTui.Trim(),
                MauSac = input.MauSac.Trim(), ChatLieu = input.ChatLieu.Trim(), NganSach = input.NganSach,
                GhiChu = input.GhiChu?.Trim() };
            foreach (var (file, type, extension) in validated)
            {
                var name = Guid.NewGuid().ToString("N") + extension;
                var path = Path.Combine(StorageDirectory, name);
                await using (var target = new FileStream(path, FileMode.CreateNew, FileAccess.Write))
                    await file.CopyToAsync(target, ct);
                saved.Add(path);
                request.AnhThamKhao.Add(new AnhThamKhaoThietKe { TenLuu = name, LoaiTep = type });
            }
            db.YeuCauThietKes.Add(request);
            await db.SaveChangesAsync(ct);
            return ServiceResult.Ok();
        }
        catch
        {
            foreach (var path in saved) File.Delete(path);
            throw;
        }
    }

    public Task<List<YeuCauThietKe>> GetMineAsync(int customerId, CancellationToken ct = default) =>
        db.YeuCauThietKes.AsNoTracking().Where(x => x.MaKH == customerId).OrderByDescending(x => x.TaoLuc).Take(100).ToListAsync(ct);

    public Task<List<YeuCauThietKe>> GetAllAsync(CancellationToken ct = default) =>
        db.YeuCauThietKes.AsNoTracking().OrderByDescending(x => x.TaoLuc).Take(200).ToListAsync(ct);

    public Task<YeuCauThietKe?> GetOwnedAsync(int customerId, int id, CancellationToken ct = default) =>
        db.YeuCauThietKes.AsNoTracking().Include(x => x.AnhThamKhao).FirstOrDefaultAsync(x => x.Id == id && x.MaKH == customerId, ct);

    public Task<YeuCauThietKe?> GetAsync(int id, CancellationToken ct = default) =>
        db.YeuCauThietKes.AsNoTracking().Include(x => x.AnhThamKhao).FirstOrDefaultAsync(x => x.Id == id, ct);

    public async Task<bool> QuoteAsync(int id, decimal price, string reply, CancellationToken ct = default)
    {
        if (price < 100000 || price > 1000000000 || string.IsNullOrWhiteSpace(reply) || reply.Length > 1000) return false;
        var changed = await db.YeuCauThietKes.Where(x => x.Id == id && x.TrangThai == "Mới")
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.TrangThai, "Đã báo giá")
                .SetProperty(x => x.GiaBao, price).SetProperty(x => x.PhanHoi, reply.Trim())
                .SetProperty(x => x.CapNhatLuc, DateTime.UtcNow), ct) == 1;
        if (changed) await NotifyAsync(id, "Đã báo giá", ct);
        return changed;
    }

    public async Task<bool> DecideAsync(int customerId, int id, bool accept, CancellationToken ct = default)
    {
        var changed = await db.YeuCauThietKes.Where(x => x.Id == id && x.MaKH == customerId && x.TrangThai == "Đã báo giá")
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.TrangThai, accept ? "Chấp nhận" : "Từ chối")
                .SetProperty(x => x.CapNhatLuc, DateTime.UtcNow), ct) == 1;
        if (changed) await NotifyAsync(id, accept ? "Chấp nhận" : "Từ chối", ct);
        return changed;
    }

    public async Task<bool> CompleteAsync(int id, CancellationToken ct = default)
    {
        var changed = await db.YeuCauThietKes.Where(x => x.Id == id && x.TrangThai == "Chấp nhận")
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.TrangThai, "Hoàn tất")
                .SetProperty(x => x.CapNhatLuc, DateTime.UtcNow), ct) == 1;
        if (changed) await NotifyAsync(id, "Hoàn tất", ct);
        return changed;
    }

    private async Task NotifyAsync(int id, string status, CancellationToken ct)
    {
        if (hub is null) return;
        var customerId = await db.YeuCauThietKes.AsNoTracking().Where(x => x.Id == id).Select(x => x.MaKH).SingleAsync(ct);
        try
        {
            await hub.Clients.Group(NotificationHub.CustomerGroup(customerId)).SendAsync("designStatusChanged", new { id, status }, ct);
            await hub.Clients.Group(NotificationHub.AdminGroup).SendAsync("designStatusChanged", new { id, status }, ct);
        }
        catch { /* trạng thái đã lưu; thông báo thời gian thực là tiện ích phụ */ }
    }

    public async Task<(byte[] Bytes, string ContentType)?> ReadImageAsync(int imageId, int? customerId, bool staff, CancellationToken ct = default)
    {
        var image = await db.AnhThamKhaoThietKes.AsNoTracking()
            .Where(x => x.Id == imageId && (staff || x.YeuCauThietKe.MaKH == customerId))
            .Select(x => new { x.TenLuu, x.LoaiTep }).FirstOrDefaultAsync(ct);
        if (image is null) return null;
        var path = Path.Combine(StorageDirectory, image.TenLuu);
        if (!File.Exists(path)) return null;
        return (await File.ReadAllBytesAsync(path, ct), image.LoaiTep);
    }
}
