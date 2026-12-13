namespace DoAnLTW.Services;

/// <summary>Kiểm tra và lưu ảnh tham khảo do khách tải lên (≤3 ảnh, ≤2MB, kiểm magic bytes + tên tệp, lưu tên ngẫu nhiên ngoài wwwroot).</summary>
public static class ReferenceImageStorage
{
    public const long MaxImageBytes = 2 * 1024 * 1024;
    public const int MaxImages = 3;

    public static async Task<(List<(IFormFile File, string Type, string Extension)> Images, string? Error)> ValidateAsync(
        IReadOnlyCollection<IFormFile>? files, CancellationToken ct)
    {
        var validated = new List<(IFormFile File, string Type, string Extension)>();
        files ??= [];
        if (files.Count > MaxImages) return (validated, "Chỉ được gửi tối đa 3 ảnh tham khảo.");
        foreach (var file in files)
        {
            if (file.Length <= 0 || file.Length > MaxImageBytes)
                return (validated, "Mỗi ảnh phải có dung lượng từ 1 byte đến 2 MB.");
            var extension = Path.GetExtension(Path.GetFileName(file.FileName)).ToLowerInvariant();
            if (extension is not (".jpg" or ".jpeg" or ".png" or ".webp"))
                return (validated, "Ảnh phải có định dạng JPG, PNG hoặc WebP.");
            await using var stream = file.OpenReadStream();
            var header = new byte[12];
            var count = await stream.ReadAsync(header, ct);
            var type = count >= 3 && header[0] == 0xff && header[1] == 0xd8 && header[2] == 0xff ? "image/jpeg"
                : count >= 8 && header.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }) ? "image/png"
                : count >= 12 && header.AsSpan(0, 4).SequenceEqual("RIFF"u8) && header.AsSpan(8, 4).SequenceEqual("WEBP"u8) ? "image/webp" : null;
            if (type is null || (type == "image/jpeg" && extension is not (".jpg" or ".jpeg")) ||
                (type == "image/png" && extension != ".png") || (type == "image/webp" && extension != ".webp"))
                return (validated, "Nội dung ảnh không khớp định dạng tệp.");
            validated.Add((file, type, extension));
        }
        return (validated, null);
    }

    /// <summary>Lưu từng ảnh với tên ngẫu nhiên; trả về (tên lưu, loại) và danh sách đường dẫn để xóa nếu giao tác sau đó lỗi.</summary>
    public static async Task<(string Name, string Type, string Path)> SaveAsync(
        string directory, (IFormFile File, string Type, string Extension) image, CancellationToken ct)
    {
        Directory.CreateDirectory(directory);
        var name = Guid.NewGuid().ToString("N") + image.Extension;
        var path = Path.Combine(directory, name);
        await using (var target = new FileStream(path, FileMode.CreateNew, FileAccess.Write))
            await image.File.CopyToAsync(target, ct);
        return (name, image.Type, path);
    }
}
