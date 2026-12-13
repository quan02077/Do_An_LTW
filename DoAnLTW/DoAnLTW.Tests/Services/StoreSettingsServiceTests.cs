using DoAnLTW.Areas.Admin.Controllers;
using DoAnLTW.Constants;
using DoAnLTW.Models;
using DoAnLTW.Services;
using DoAnLTW.Services.Chatbot;
using DoAnLTW.Tests.TestHelpers;
using DoAnLTW.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace DoAnLTW.Tests.Services;

public class StoreSettingsServiceTests
{
    private static IConfiguration BuildConfig(Dictionary<string, string?>? values = null) =>
        new ConfigurationBuilder().AddInMemoryCollection(values ?? new Dictionary<string, string?>
        {
            ["BankTransfer:BankId"] = "970407",
            ["BankTransfer:AccountNo"] = "190012345678",
            ["BankTransfer:AccountName"] = "BASAU BAGS"
        }).Build();

    [Fact]
    public async Task GetAsync_FallsBackToDefaultsAndAppSettings_WhenDbEmpty()
    {
        using var db = TestDbContextFactory.Create();
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var service = new StoreSettingsService(db, cache, BuildConfig());

        var s = await service.GetAsync();

        Assert.Equal(ShopInfo.Hotline, s.Hotline);
        Assert.Equal("970407", s.BankId);
        Assert.Equal("190012345678", s.BankAccountNo);
        Assert.Equal("BASAU BAGS", s.BankAccountName);
        Assert.Equal(20000m, s.GiftWrapFee);
        Assert.Equal(500000m, s.FreeShippingThreshold);
        Assert.True(s.AnnouncementEnabled);
        Assert.True(s.HasBankInfo);
    }

    [Fact]
    public async Task UpdateAsync_PersistsChanges_InvalidatesCache_AndLogsAudit()
    {
        using var db = TestDbContextFactory.Create();
        var admin = new TaiKhoan { tenDangNhap = "admin1", matKhau = "x", vaiTro = Roles.Admin };
        db.TaiKhoans.Add(admin);
        await db.SaveChangesAsync();

        using var cache = new MemoryCache(new MemoryCacheOptions());
        var clock = new MutableClock(new DateTimeOffset(2026, 12, 13, 10, 0, 0, TimeSpan.FromHours(7)));
        var service = new StoreSettingsService(db, cache, BuildConfig(), clock);

        var before = await service.GetAsync();
        Assert.Equal(20000m, before.GiftWrapFee);

        var edit = StoreSettingsEditViewModel.FromSnapshot(before);
        edit.Hotline = "0909 888 999";
        edit.GiftWrapFee = 25000m;
        edit.FreeShippingThreshold = 700000m;
        edit.BankId = "VCB";
        edit.BankAccountNo = "0071000123456";
        edit.BankAccountName = "CONG TY BASAU";
        edit.AnnouncementText = "Khuyến mãi cuối năm";

        var updated = await service.UpdateAsync(edit, admin.maTK, admin.tenDangNhap);

        Assert.Equal("0909 888 999", updated.Hotline);
        Assert.Equal(25000m, updated.GiftWrapFee);
        Assert.Equal(700000m, updated.FreeShippingThreshold);
        Assert.Equal("VCB", updated.BankId);

        var cached = await service.GetAsync();
        Assert.Equal("0909 888 999", cached.Hotline);
        Assert.Equal(25000m, cached.GiftWrapFee);

        var logs = await service.GetAuditLogsAsync();
        Assert.Contains(logs, l => l.Khoa == StoreSettingKeys.Hotline && l.GiaTriCu == ShopInfo.Hotline && l.GiaTriMoi == "0909 888 999" && l.NguoiSuaTen == "admin1");
        Assert.Contains(logs, l => l.Khoa == StoreSettingKeys.GiftWrapFee && l.GiaTriCu == "20000" && l.GiaTriMoi == "25000");
        Assert.DoesNotContain(logs, l => l.Khoa == StoreSettingKeys.Address);
    }

    [Theory]
    [InlineData("https://evil.example/phish")]
    [InlineData("//evil.example/phish")]
    [InlineData("javascript:alert(1)")]
    public async Task UpdateAsync_RejectsUnsafeAnnouncementLink(string badLink)
    {
        using var db = TestDbContextFactory.Create();
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var service = new StoreSettingsService(db, cache, BuildConfig());
        var edit = StoreSettingsEditViewModel.FromSnapshot(await service.GetAsync());
        edit.AnnouncementLink = badLink;

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.UpdateAsync(edit, 1, "admin"));
    }

    [Fact]
    public async Task UpdateAsync_RejectsInvalidBankBin_AndNegativeFees()
    {
        using var db = TestDbContextFactory.Create();
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var service = new StoreSettingsService(db, cache, BuildConfig());

        var edit = StoreSettingsEditViewModel.FromSnapshot(await service.GetAsync());
        edit.BankId = "NOT_A_BANK";
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.UpdateAsync(edit, 1, "admin"));

        edit = StoreSettingsEditViewModel.FromSnapshot(await service.GetAsync());
        edit.GiftWrapFee = -1000m;
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.UpdateAsync(edit, 1, "admin"));
    }

    [Fact]
    public async Task UpdateAsync_RejectsAnnouncementWithDifferentFreeShippingThreshold()
    {
        using var db = TestDbContextFactory.Create();
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var service = new StoreSettingsService(db, cache, BuildConfig());
        var edit = StoreSettingsEditViewModel.FromSnapshot(await service.GetAsync());
        edit.FreeShippingThreshold = 600000m;

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => service.UpdateAsync(edit, 1, "admin"));
        Assert.Contains("Vui lòng sửa cả hai giá trị", error.Message);

        edit.AnnouncementText = "Miễn phí vận chuyển cho đơn từ 600.000đ — Hỗ trợ gói quà";
        var saved = await service.UpdateAsync(edit, 1, "admin");
        Assert.Equal(600000m, saved.FreeShippingThreshold);
    }

    [Fact]
    public void SecretKeys_AreDetected()
    {
        Assert.True(StoreSettingKeys.IsSecretKey("payments.webhook_secret"));
        Assert.True(StoreSettingKeys.IsSecretKey("smtp.password"));
        Assert.True(StoreSettingKeys.IsSecretKey("groq.apiKey"));
        Assert.False(StoreSettingKeys.IsSecretKey(StoreSettingKeys.BankAccountNo));
    }

    [Fact]
    public void StoreSettingsController_IsRestrictedToAdminOnly()
    {
        var attrs = typeof(StoreSettingsController).GetCustomAttributes(typeof(AuthorizeAttribute), inherit: false).Cast<AuthorizeAttribute>().ToList();
        Assert.Contains(attrs, a => a.Roles == Roles.Admin);
    }

    [Fact]
    public async Task ChatBusinessService_ContactIntent_UsesDynamicStoreSettings()
    {
        using var db = TestDbContextFactory.Create();
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var settings = new StoreSettingsService(db, cache, BuildConfig());
        var edit = StoreSettingsEditViewModel.FromSnapshot(await settings.GetAsync());
        edit.Hotline = "1900 1234";
        edit.Address = "99 Nguyễn Huệ, Q.1, TP.HCM";
        edit.OpeningHours = "09:00 - 22:00";
        await settings.UpdateAsync(edit, 0, "admin");

        var current = new Mock<ICurrentCustomerService>();
        current.Setup(x => x.GetCustomerIdAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        var orders = new Mock<IOrderService>();
        var chat = new ChatBusinessService(db, current.Object, orders.Object, NullLogger<ChatBusinessService>.Instance, storeSettings: settings);

        var resp = await chat.AnswerAsync(new BusinessRoute("contact"));
        Assert.Equal("contact", resp.Intent);
        Assert.Contains("1900 1234", resp.Reply);
        Assert.Contains("99 Nguyễn Huệ", resp.Reply);
        Assert.Contains("09:00 - 22:00", resp.Reply);
    }

    [Fact]
    public async Task VietQrService_UsesUpdatedBankSettingsFromStoreSettings()
    {
        using var db = TestDbContextFactory.Create();
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var config = BuildConfig(new Dictionary<string, string?>());
        var settings = new StoreSettingsService(db, cache, config);
        var edit = StoreSettingsEditViewModel.FromSnapshot(await settings.GetAsync());
        edit.BankId = "970436";
        edit.BankAccountNo = "0123456789";
        edit.BankAccountName = "BASAU";
        await settings.UpdateAsync(edit, 0, "admin");

        var apiCache = new Mock<IApiCacheService>();
        apiCache.Setup(x => x.GetOrFetchAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<TimeSpan>(), It.IsAny<Func<CancellationToken, Task<ApiCacheFetchResult?>>>(), It.IsAny<CancellationToken>()))
            .Returns((string _, string _, TimeSpan _, Func<CancellationToken, Task<ApiCacheFetchResult?>> factory, CancellationToken ct) =>
                factory(ct).ContinueWith(t => t.Result is null ? null : new ApiCacheItem(t.Result.Data, t.Result.ContentType, DateTime.UtcNow, DateTime.UtcNow.AddDays(1), false, false)));

        var qr = new VietQrService(config, apiCache.Object, NullLogger<VietQrService>.Instance, settings);
        var png = await qr.GetPaymentQrPngAsync(new PaymentViewModel(12, 250000m));

        Assert.NotNull(png);
        Assert.True(png!.Length > 100);
    }
}
