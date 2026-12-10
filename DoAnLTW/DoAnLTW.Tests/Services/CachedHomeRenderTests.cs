using System.Security.Claims;
using DoAnLTW.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;

namespace DoAnLTW.Tests.Services;

public class CachedHomeRenderTests
{
    [Fact]
    public void CachePolicy_AllowsOnlyPlainAnonymousHomeGet()
    {
        var context = new DefaultHttpContext();
        context.Request.Method = "GET";
        context.Request.Path = "/";

        Assert.True(CachedHomeRender.CanCache(context));

        context.User = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.Name, "admin")], "Cookies"));
        Assert.False(CachedHomeRender.CanCache(context));

        context.User = new ClaimsPrincipal(new ClaimsIdentity());
        context.Request.Headers.Cookie = ".AspNetCore.Antiforgery=token";
        Assert.False(CachedHomeRender.CanCache(context));
        context.Request.Headers.Remove("Cookie");

        context.Request.QueryString = new QueryString("?unexpected=1");
        Assert.False(CachedHomeRender.CanCache(context));
        context.Request.QueryString = QueryString.Empty;

        context.Request.Method = "POST";
        Assert.False(CachedHomeRender.CanCache(context));
    }

    [Theory]
    [InlineData(null, 45)]
    [InlineData("0", 0)]
    [InlineData("30", 30)]
    [InlineData("90", 60)]
    public void Ttl_UsesDefaultDisableAndMaximum(string? setting, int expectedSeconds)
    {
        var values = new Dictionary<string, string?>();
        if (setting is not null) values["HomeCacheSeconds"] = setting;
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(values).Build();

        Assert.Equal(TimeSpan.FromSeconds(expectedSeconds), CachedHomeRender.GetTtl(configuration));
    }
}
