namespace DoAnLTW.Infrastructure;

/// <summary>
/// Giá trị dạng "&lt;điền-khi-deploy&gt;" trong appsettings.json nghĩa là "chưa cấu hình".
/// <see cref="Normalize"/> đổi mọi giá trị placeholder thành chuỗi rỗng để các dịch vụ hiện có
/// (email, chatbot, VietQR, webhook, Pixabay...) tự tắt hoặc dùng dự phòng, không văng lỗi khi khởi động.
/// Biến môi trường và appsettings.Production.json vẫn ghi đè bình thường vì phép chuẩn hóa chạy trên giá trị cuối cùng.
/// </summary>
public static class ConfigPlaceholders
{
    public static bool IsPlaceholder(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return false;
        var v = value.Trim();
        return v.Length >= 2 && v[0] == '<' && v[^1] == '>';
    }

    /// <summary>Có giá trị thật (không rỗng, không phải placeholder).</summary>
    public static bool IsConfigured(string? value) => !string.IsNullOrWhiteSpace(value) && !IsPlaceholder(value);

    /// <summary>Trả về số khóa đã được coi là chưa cấu hình.</summary>
    public static int Normalize(IConfigurationManager configuration)
    {
        var overrides = new Dictionary<string, string?>();
        foreach (var pair in ((IConfiguration)configuration).AsEnumerable())
            if (IsPlaceholder(pair.Value)) overrides[pair.Key] = "";
        if (overrides.Count > 0) configuration.AddInMemoryCollection(overrides);
        return overrides.Count;
    }
}
