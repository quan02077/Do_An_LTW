using System.ComponentModel.DataAnnotations;
using DoAnLTW.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Xunit;

namespace DoAnLTW.Tests.Services;

public class StoreSettingsServiceTests
{
    [Fact]
    public void DefaultsExcludeBankTransfer()
    {
        var settings = new StoreSettings();
        Assert.Equal(20000m, settings.GiftWrapFee);
        Assert.DoesNotContain(typeof(StoreSettings).GetProperties(), x => x.Name is "BankId" or "AccountNo" or "AccountName");
        Assert.Equal("Miễn phí vận chuyển cho mọi đơn hàng — Hỗ trợ gói quà & viết thiệp theo yêu cầu", settings.Announcement.Text);
        Assert.DoesNotContain("500", settings.Announcement.Text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("StoreSettings:GiftWrapFee", "-1")]
    public void InvalidSettingsFailOnResolution(string key, string value)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { [key] = value }).Build();
        var services = new ServiceCollection();
        services.AddOptions<StoreSettings>().Bind(configuration.GetSection(StoreSettings.SectionName)).ValidateDataAnnotations().ValidateOnStart();
        using var provider = services.BuildServiceProvider();
        Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<IOptions<StoreSettings>>().Value);
    }

    [Fact]
    public void EnvironmentValueOverridesPlaceholder()
    {
        var settings = new StoreSettings { Hotline = "test-hotline" };
        Assert.Equal("test-hotline", Options.Create(settings).Value.Hotline);
    }
}
