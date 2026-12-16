using System.Text.Json;
using System.Text.RegularExpressions;
using DoAnLTW.Constants;
using DoAnLTW.Data;
using DoAnLTW.Infrastructure;
using DoAnLTW.Models;
using DoAnLTW.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Xunit;

namespace DoAnLTW.Tests.Services;

public class DeployConfigTests
{
    private sealed class Env(string name) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = name;
        public string ApplicationName { get; set; } = "t";
        public string ContentRootPath { get; set; } = ".";
        public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; } = null!;
    }

    private static IConfiguration Cfg(params (string K, string? V)[] items) =>
        new ConfigurationBuilder().AddInMemoryCollection(items.Select(i => new KeyValuePair<string, string?>(i.K, i.V))).Build();

    // ---- cờ Database:* ----
    [Fact]
    public void Flags_default_on_in_Development_and_off_elsewhere()
    {
        var dev = DatabaseStartupOptions.From(Cfg(), new Env("Development"));
        var prod = DatabaseStartupOptions.From(Cfg(), new Env("Production"));
        Assert.True(dev.MigrateOnStartup && dev.SeedDemoData);
        Assert.False(prod.MigrateOnStartup);
        Assert.False(prod.SeedDemoData);
    }

    [Fact]
    public void Flags_can_be_set_explicitly_in_Production_and_Development()
    {
        var prod = DatabaseStartupOptions.From(Cfg(("Database:MigrateOnStartup", "true"), ("Database:SeedDemoData", "true")), new Env("Production"));
        Assert.True(prod.MigrateOnStartup && prod.SeedDemoData);
        var dev = DatabaseStartupOptions.From(Cfg(("Database:SeedDemoData", "false")), new Env("Development"));
        Assert.False(dev.SeedDemoData);
    }

    [Fact]
    public void Placeholder_password_counts_as_not_configured()
    {
        var o = DatabaseStartupOptions.From(Cfg(("Demo:AdminPassword", "<điền-khi-deploy>"), ("Demo:StaffPassword", "abcdef")), new Env("Production"));
        Assert.Null(o.AdminPassword);
        Assert.Equal("abcdef", o.StaffPassword);
        Assert.Null(o.Resolve(o.AdminPassword));
        Assert.Null(o.Resolve("123"));
        Assert.Equal(DbInitializer.DemoPassword, DatabaseStartupOptions.From(Cfg(), new Env("Development")).Resolve(null));
    }

    // ---- placeholder = chưa cấu hình ----
    [Theory]
    [InlineData("<điền-khi-deploy>", true)]
    [InlineData("  <x> ", true)]
    [InlineData("", false)]
    [InlineData(null, false)]
    [InlineData("a<b>", false)]
    [InlineData("real-value", false)]
    public void IsPlaceholder_detects_angle_bracket_values(string? v, bool expected) =>
        Assert.Equal(expected, ConfigPlaceholders.IsPlaceholder(v));

    [Fact]
    public void Normalize_blanks_placeholders_but_keeps_real_values_and_later_overrides()
    {
        var cm = new ConfigurationManager();
        cm.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Chatbot:Groq:ApiKey"] = "<điền-khi-deploy>",
            ["EmailSettings:AppPassword"] = "<điền-khi-deploy>",
            ["Payments:WebhookSecret"] = "<điền-khi-deploy>",
            ["Orders:BankTransferHoldMinutes"] = "30"
        });
        // nguồn có ưu tiên cao hơn (giống appsettings.Production.json / biến môi trường) ghi đè placeholder
        cm.AddInMemoryCollection(new Dictionary<string, string?> { ["Payments:WebhookSecret"] = "real-secret-for-test" });
        var count = ConfigPlaceholders.Normalize(cm);
        Assert.Equal(2, count);
        Assert.False(ConfigPlaceholders.IsConfigured(cm["Chatbot:Groq:ApiKey"]));
        Assert.Equal("", cm["EmailSettings:AppPassword"]);
        Assert.Equal("real-secret-for-test", cm["Payments:WebhookSecret"]);
        Assert.Equal("30", cm["Orders:BankTransferHoldMinutes"]);
    }

    // ---- DbInitializer theo cờ ----
    private static ServiceProvider Services(string name)
    {
        var sc = new ServiceCollection();
        sc.AddLogging();
        sc.AddSingleton<IPasswordService, PasswordService>();
        sc.AddDbContext<DbContext_TuiXach>(o => o.UseInMemoryDatabase(name)
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning)));
        return sc.BuildServiceProvider();
    }

    private static DatabaseStartupOptions Opts(bool migrate, bool seed, string? admin = null, string? staff = null, string? customer = null, bool dev = false) =>
        new(migrate, seed, admin, staff, customer, dev);

    [Fact]
    public async Task Both_flags_off_touches_nothing()
    {
        using var sp = Services(nameof(Both_flags_off_touches_nothing));
        Assert.True(await DbInitializer.InitializeAsync(sp, Opts(false, false)));
        using var scope = sp.CreateScope();
        Assert.Empty(await scope.ServiceProvider.GetRequiredService<DbContext_TuiXach>().TaiKhoans.ToListAsync());
    }

    [Fact]
    public async Task Migrate_failure_is_logged_not_thrown()
    {
        using var sp = Services(nameof(Migrate_failure_is_logged_not_thrown)); // InMemory không có migration => MigrateAsync lỗi
        Assert.False(await DbInitializer.InitializeAsync(sp, Opts(true, true, "secret1", null, "secret2")));
        using var scope = sp.CreateScope();
        Assert.Empty(await scope.ServiceProvider.GetRequiredService<DbContext_TuiXach>().TaiKhoans.ToListAsync());
    }

    [Fact]
    public async Task Seed_outside_Development_without_passwords_is_skipped()
    {
        using var sp = Services(nameof(Seed_outside_Development_without_passwords_is_skipped));
        Assert.False(await DbInitializer.InitializeAsync(sp, Opts(false, true)));
        using var scope = sp.CreateScope();
        Assert.Empty(await scope.ServiceProvider.GetRequiredService<DbContext_TuiXach>().TaiKhoans.ToListAsync());
    }

    [Fact]
    public async Task Seed_in_Production_uses_configured_passwords_never_the_dev_default()
    {
        using var sp = Services(nameof(Seed_in_Production_uses_configured_passwords_never_the_dev_default));
        Assert.True(await DbInitializer.InitializeAsync(sp, Opts(false, true, "AdminPw-1", "StaffPw-1", "CustPw-1")));
        using var scope = sp.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DbContext_TuiXach>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordService>();
        var admin = await db.TaiKhoans.SingleAsync(x => x.tenDangNhap == "admin");
        var staff = await db.TaiKhoans.SingleAsync(x => x.tenDangNhap == "nhanvien");
        var cust = await db.TaiKhoans.SingleAsync(x => x.tenDangNhap == "minhquan");
        Assert.Equal(Roles.Admin, admin.vaiTro);
        Assert.Equal(Roles.Staff, staff.vaiTro);
        Assert.True(hasher.Verify(admin, "AdminPw-1"));
        Assert.True(hasher.Verify(staff, "StaffPw-1"));
        Assert.True(hasher.Verify(cust, "CustPw-1"));
        Assert.False(hasher.Verify(admin, DbInitializer.DemoPassword));
        Assert.True(await db.TuiXachs.AnyAsync());
    }

    [Fact]
    public async Task Seed_in_Development_keeps_legacy_demo_password_and_no_staff()
    {
        using var sp = Services(nameof(Seed_in_Development_keeps_legacy_demo_password_and_no_staff));
        Assert.True(await DbInitializer.InitializeAsync(sp, Opts(false, true, dev: true)));
        using var scope = sp.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DbContext_TuiXach>();
        var admin = await db.TaiKhoans.SingleAsync(x => x.tenDangNhap == "admin");
        Assert.True(scope.ServiceProvider.GetRequiredService<IPasswordService>().Verify(admin, DbInitializer.DemoPassword));
        Assert.False(await db.TaiKhoans.AnyAsync(x => x.tenDangNhap == "nhanvien"));
    }

    // ---- guard bí mật trong file commit ----
    private static string RepoFile(string relative)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, relative);
            if (File.Exists(candidate)) return candidate;
            dir = dir.Parent;
        }
        throw new FileNotFoundException(relative);
    }

    private static readonly string[] SecretPatterns =
    [
        @"gs" + "k_[A-Za-z0-9]{10,}", @"AI" + @"za[0-9A-Za-z_\-]{20,}", @"\bs" + @"k-[A-Za-z0-9_\-]{16,}", @"G" + @"OCSPX-[A-Za-z0-9_\-]{10,}",
        @"s" + @"k-" + @"or-[A-Za-z0-9_\-]{10,}",
        @"(?i)(password|pwd)\s*=\s*(?!<)[^;""\s]{4,}", @"(?i)Bearer\s+[A-Za-z0-9_\-\.]{20,}"
    ];

    [Theory]
    [InlineData("DoAnLTW/DoAnLTW/appsettings.json")]
    [InlineData("DoAnLTW/DoAnLTW/appsettings.Development.json")]
    [InlineData("DoAnLTW/DoAnLTW/appsettings.Production.example.json")]
    public void Committed_settings_contain_no_secret_looking_strings(string file)
    {
        var text = File.ReadAllText(RepoFile(file));
        foreach (var pattern in SecretPatterns)
            Assert.False(Regex.IsMatch(text, pattern), $"{file} khớp mẫu khóa bí mật: {pattern}");
        // mọi khóa tên AppPassword/ApiKey/Secret/Password (kể cả mật khẩu ứng dụng Gmail 16 ký tự) phải rỗng hoặc placeholder
        using var doc = JsonDocument.Parse(text, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip });
        AssertNoAppPassword(doc.RootElement, "");
    }

    private static void AssertNoAppPassword(JsonElement e, string path)
    {
        if (e.ValueKind == JsonValueKind.Object)
            foreach (var p in e.EnumerateObject()) AssertNoAppPassword(p.Value, path + ":" + p.Name);
        else if (e.ValueKind == JsonValueKind.String)
        {
            var v = e.GetString();
            if (Regex.IsMatch(path, "(?i)(AppPassword|ApiKey|Secret|Password|ClientSecret)$"))
                Assert.True(string.IsNullOrEmpty(v) || ConfigPlaceholders.IsPlaceholder(v), $"{path} phải là rỗng hoặc placeholder");
        }
    }

    [Fact]
    public void Secret_guard_actually_detects_fake_keys()
    {
        Assert.Matches(SecretPatterns[0], "gs" + "k_abcdefghijklmnop1234");
        Assert.Matches(SecretPatterns[1], "AI" + "zaSyA1234567890abcdefghij");
        Assert.Matches(SecretPatterns[3], "G" + "OCSPX-abcdefghijkl");
        Assert.Matches(SecretPatterns[5], "Server=x;Password=hunter22;");
    }

    [Fact]
    public void Appsettings_declare_every_deploy_key_and_safe_defaults()
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(RepoFile("DoAnLTW/DoAnLTW/appsettings.json")),
            new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip });
        var r = doc.RootElement;
        Assert.False(r.GetProperty("Database").GetProperty("MigrateOnStartup").GetBoolean());
        Assert.False(r.GetProperty("Database").GetProperty("SeedDemoData").GetBoolean());
        Assert.False(r.GetProperty("Demo").GetProperty("QuickLogin").GetProperty("Enabled").GetBoolean());
        Assert.False(r.GetProperty("ExternalApis").GetProperty("OfflineMode").GetBoolean());
        foreach (var path in new[] { "Payments:WebhookSecret", "Pixabay:ApiKey", "Chatbot:Groq:ApiKey", "Chatbot:OpenRouter:ApiKey",
                     "EmailSettings:AppPassword", "Authentication:Google:ClientId", "Authentication:Google:ClientSecret", "Demo:AdminPassword", "Demo:StaffPassword", "Demo:CustomerPassword" })
        {
            var el = r;
            foreach (var part in path.Split(':')) el = el.GetProperty(part);
            Assert.True(ConfigPlaceholders.IsPlaceholder(el.GetString()), path);
        }
    }

    [Fact]
    public void Production_settings_file_is_gitignored()
    {
        var text = File.ReadAllText(RepoFile(".gitignore"));
        Assert.Matches(@"(?m)^appsettings\.Production\.json\s*$", text);
        Assert.DoesNotMatch(@"(?m)^appsettings\.Production\.example\.json\s*$", text);
    }
}
