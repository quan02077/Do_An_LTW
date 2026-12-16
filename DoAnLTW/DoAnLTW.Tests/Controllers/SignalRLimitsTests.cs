using Microsoft.AspNetCore.Hosting;
using DoAnLTW.Data;
using DoAnLTW.Hubs;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace DoAnLTW.Tests.Controllers;

public class SignalRLimitsTests
{
    private static WebApplicationFactory<Program> Factory(string environment)
    {
        var name = "SignalRLimits_" + Guid.NewGuid().ToString("N");
        return new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseEnvironment(environment);
            b.UseSetting("https_port", "");
            b.ConfigureTestServices(services =>
            {
                services.Remove(services.Single(x => x.ServiceType == typeof(DbContextOptions<DbContext_TuiXach>)));
                services.AddDbContext<DbContext_TuiXach>(o => o.UseInMemoryDatabase(name));
                foreach (var h in services.Where(x => x.ServiceType == typeof(IHostedService) &&
                    x.ImplementationType?.Namespace?.StartsWith("DoAnLTW", StringComparison.Ordinal) == true).ToList()) services.Remove(h);
            });
        });
    }

    private static void AssertLimits(HubOptions o, bool detailed)
    {
        Assert.Equal(8 * 1024, o.MaximumReceiveMessageSize);
        Assert.Equal(1, o.MaximumParallelInvocationsPerClient);
        Assert.Equal(TimeSpan.FromSeconds(15), o.KeepAliveInterval);
        Assert.Equal(TimeSpan.FromSeconds(30), o.ClientTimeoutInterval);
        Assert.Equal(TimeSpan.FromSeconds(15), o.HandshakeTimeout);
        Assert.Equal(detailed, o.EnableDetailedErrors);
    }

    [Fact]
    public void Global_and_both_hubs_have_explicit_limits_in_production()
    {
        using var f = Factory("Production");
        var sp = f.Services;
        AssertLimits(sp.GetRequiredService<IOptions<HubOptions>>().Value, false);
        AssertLimits(sp.GetRequiredService<IOptions<HubOptions<SupportChatHub>>>().Value, false);
        AssertLimits(sp.GetRequiredService<IOptions<HubOptions<NotificationHub>>>().Value, false);
    }

    [Fact]
    public void Detailed_errors_only_in_development()
    {
        using var f = Factory("Development");
        AssertLimits(f.Services.GetRequiredService<IOptions<HubOptions<SupportChatHub>>>().Value, true);
    }

    [Fact]
    public void Receive_limit_is_below_aspnet_default_and_above_chat_message_cap()
    {
        Assert.True(HubLimits.DefaultMaxReceiveBytes < 32 * 1024);
        Assert.True(HubLimits.DefaultMaxReceiveBytes > DoAnLTW.Models.TinNhan.MaxNoiDung * 4);
    }
}
