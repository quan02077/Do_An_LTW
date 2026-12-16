namespace DoAnLTW.Data;

/// <summary>
/// Cờ khởi tạo CSDL khi app khởi động (mục "Database" và "Demo" trong appsettings).
/// Mặc định: Development bật cả hai (giữ hành vi cũ), môi trường khác tắt cả hai.
/// </summary>
public sealed record DatabaseStartupOptions(
    bool MigrateOnStartup,
    bool SeedDemoData,
    string? AdminPassword,
    string? StaffPassword,
    string? CustomerPassword,
    bool IsDevelopment)
{
    public const string MigrateKey = "Database:MigrateOnStartup";
    public const string SeedKey = "Database:SeedDemoData";
    public const int MinPasswordLength = 6;

    public static DatabaseStartupOptions From(IConfiguration configuration, IHostEnvironment environment)
    {
        var dev = environment.IsDevelopment();
        return new DatabaseStartupOptions(
            configuration.GetValue(MigrateKey, dev),
            configuration.GetValue(SeedKey, dev),
            Pick(configuration["Demo:AdminPassword"]),
            Pick(configuration["Demo:StaffPassword"]),
            Pick(configuration["Demo:CustomerPassword"]),
            dev);
    }

    private static string? Pick(string? value) => DoAnLTW.Infrastructure.ConfigPlaceholders.IsConfigured(value) ? value!.Trim() : null;

    /// <summary>Mật khẩu hiệu lực của một vai trò: Development rơi về mật khẩu demo cũ, môi trường khác bắt buộc phải cấu hình (null = không seed được).</summary>
    public string? Resolve(string? configured)
    {
        if (configured is { Length: >= MinPasswordLength }) return configured;
        return IsDevelopment ? DbInitializer.DemoPassword : null;
    }
}
