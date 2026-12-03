using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.EntityFrameworkCore;
using DoAnLTW.Data;
using DoAnLTW.Models;

namespace DoAnLTW.Services;

public record BannerImage(string Url, string? CreditUrl = null);

public interface IBannerImageService
{
    Task<BannerImage> GetAsync(string eventName, CancellationToken ct = default);
}

public class BannerImageService(HttpClient http, IConfiguration config, IWebHostEnvironment environment,
    IMemoryCache cache, ILogger<BannerImageService> logger, DbContext_TuiXach db) : IBannerImageService
{
    public const string FallbackUrl = "/images/holiday-banner-fallback.png";
    private static readonly BannerImage Fallback = new(FallbackUrl);
    private static readonly SemaphoreSlim DownloadLock = new(1, 1);
    public static IReadOnlyList<string> AllQueries { get; } =
    [
        "black friday shopping fashion", "christmas luxury gift", "lunar new year vietnam lantern",
        "new year celebration luxury", "vietnam celebration flag", "vietnam traditional festival",
        "celebration luxury gift fashion"
    ];

    public async Task<BannerImage> GetAsync(string eventName, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(eventName)) return Fallback;
        var query = QueryFor(eventName);
        return await GetForQueryAsync(query, ct);
    }

    public async Task<BannerImage> GetForQueryAsync(string query, CancellationToken ct = default)
    {
        var key = config["Pixabay:ApiKey"];
        var hash = HashFor(query);
        var folder = Path.Combine(environment.WebRootPath, "images", "holiday-cache");
        var imagePath = Path.Combine(folder, hash + ".jpg");
        var metadataPath = Path.Combine(folder, hash + ".json");
        var url = "/images/holiday-cache/" + hash + ".jpg";

        var cached = await ReadCachedAsync(imagePath, metadataPath, url, ct);
        if (cached != null) return cached;
        cached = await ReadDatabaseAsync(hash, folder, imagePath, metadataPath, url, ct);
        if (cached != null) return cached;
        if (string.IsNullOrWhiteSpace(key)) return Fallback;
        if (cache.TryGetValue("pixabay-miss-" + hash, out _)) return Fallback;

        await DownloadLock.WaitAsync(ct);
        try
        {
            cached = await ReadCachedAsync(imagePath, metadataPath, url, ct);
            if (cached != null) return cached;
            cached = await ReadDatabaseAsync(hash, folder, imagePath, metadataPath, url, ct);
            if (cached != null) return cached;
            if (cache.TryGetValue("pixabay-miss-" + hash, out _)) return Fallback;

            var search = $"?key={Uri.EscapeDataString(key)}&q={Uri.EscapeDataString(query)}&image_type=photo&orientation=horizontal&min_width=1200&per_page=3&safesearch=true";
            using var response = await http.GetAsync(search, ct);
            response.EnsureSuccessStatusCode();
            await using var body = await response.Content.ReadAsStreamAsync(ct);
            using var json = await JsonDocument.ParseAsync(body, cancellationToken: ct);
            var hits = json.RootElement.GetProperty("hits");
            if (hits.GetArrayLength() == 0) return Miss(hash);
            var hit = hits[0];
            var imageUrl = hit.GetProperty("webformatURL").GetString();
            var creditUrl = hit.GetProperty("pageURL").GetString();
            if (!IsPixabayUrl(imageUrl) || !IsPixabayUrl(creditUrl)) return Miss(hash);

            using var imageResponse = await http.GetAsync(imageUrl, HttpCompletionOption.ResponseHeadersRead, ct);
            imageResponse.EnsureSuccessStatusCode();
            if (imageResponse.Content.Headers.ContentType?.MediaType != "image/jpeg"
                || imageResponse.Content.Headers.ContentLength > 6_000_000) return Miss(hash);
            var bytes = await imageResponse.Content.ReadAsByteArrayAsync(ct);
            if (bytes.Length is < 3 or > 6_000_000 || bytes[0] != 0xff || bytes[1] != 0xd8) return Miss(hash);

            Directory.CreateDirectory(folder);
            await File.WriteAllBytesAsync(imagePath, bytes, ct);
            await File.WriteAllTextAsync(metadataPath, creditUrl!, ct);
            await SaveDatabaseAsync(hash, query, bytes, creditUrl!, ct);
            return new BannerImage(url, creditUrl);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Không tải được ảnh banner từ Pixabay cho {Query}", query);
            return Miss(hash);
        }
        finally { DownloadLock.Release(); }
    }

    public static string HashFor(string query) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(query)))[..16].ToLowerInvariant();

    public async Task PreloadQueryAsync(string query, CancellationToken ct = default)
    {
        var hash = HashFor(query);
        var folder = Path.Combine(environment.WebRootPath, "images", "holiday-cache");
        var imagePath = Path.Combine(folder, hash + ".jpg");
        var metadataPath = Path.Combine(folder, hash + ".json");
        try
        {
            if (File.Exists(imagePath) && File.Exists(metadataPath))
            {
                var credit = await File.ReadAllTextAsync(metadataPath, ct);
                var bytes = await File.ReadAllBytesAsync(imagePath, ct);
                if (IsPixabayUrl(credit) && bytes.Length is >= 3 and <= 6_000_000
                    && bytes[0] == 0xff && bytes[1] == 0xd8)
                {
                    await SaveDatabaseAsync(hash, query, bytes, credit, ct);
                    return;
                }
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception ex) { logger.LogWarning(ex, "Không nhập được ảnh banner từ file cho {Query}", query); }
        await GetForQueryAsync(query, ct);
    }

    private async Task SaveDatabaseAsync(string hash, string query, byte[] bytes, string credit, CancellationToken ct)
    {
        try
        {
            db.BannerAnhCaches.Add(new BannerAnh { Hash = hash, TuKhoa = query, DuLieu = bytes,
                CreditUrl = credit, CapNhatLuc = DateTime.UtcNow });
            await db.SaveChangesAsync(ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception ex) { logger.LogWarning(ex, "Không lưu được ảnh banner vào DB cho {Query}", query); }
    }

    private async Task<BannerImage?> ReadDatabaseAsync(string hash, string folder, string imagePath,
        string metadataPath, string url, CancellationToken ct)
    {
        try
        {
            var row = await db.BannerAnhCaches.AsNoTracking().FirstOrDefaultAsync(x => x.Hash == hash, ct);
            if (row == null || !IsPixabayUrl(row.CreditUrl) || row.DuLieu.Length is < 3 or > 6_000_000
                || row.DuLieu[0] != 0xff || row.DuLieu[1] != 0xd8) return null;
            Directory.CreateDirectory(folder);
            await File.WriteAllBytesAsync(imagePath, row.DuLieu, ct);
            await File.WriteAllTextAsync(metadataPath, row.CreditUrl, ct);
            return new BannerImage(url, row.CreditUrl);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception ex) { logger.LogWarning(ex, "Không đọc được ảnh banner từ DB"); return null; }
    }

    public static string QueryFor(string name)
    {
        var text = name.ToLowerInvariant();
        if (text.Contains("black friday")) return "black friday shopping fashion";
        if (text.Contains("giáng sinh") || text.Contains("noel") || text.Contains("christmas")) return "christmas luxury gift";
        if (text.Contains("nguyên đán") || text.Contains("tet holiday") || text.Contains("lunar new year")) return "lunar new year vietnam lantern";
        if (text.Contains("dương lịch") || text.Contains("new year")) return "new year celebration luxury";
        if (text.Contains("quốc khánh") || text.Contains("national day")) return "vietnam celebration flag";
        if (text.Contains("hùng vương")) return "vietnam traditional festival";
        return "celebration luxury gift fashion";
    }

    private BannerImage Miss(string hash)
    {
        cache.Set("pixabay-miss-" + hash, true, TimeSpan.FromHours(24));
        return Fallback;
    }

    private static async Task<BannerImage?> ReadCachedAsync(string imagePath, string metadataPath, string url, CancellationToken ct)
    {
        if (!File.Exists(imagePath) || !File.Exists(metadataPath)) return null;
        var credit = await File.ReadAllTextAsync(metadataPath, ct);
        return IsPixabayUrl(credit) ? new BannerImage(url, credit) : null;
    }

    private static bool IsPixabayUrl(string? value) => Uri.TryCreate(value, UriKind.Absolute, out var uri)
        && uri.Scheme == Uri.UriSchemeHttps
        && (uri.Host == "pixabay.com" || uri.Host.EndsWith(".pixabay.com", StringComparison.OrdinalIgnoreCase));
}
