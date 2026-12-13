using DoAnLTW.Infrastructure;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace DoAnLTW.Tests;

public class ForwardedHeadersSetupTests
{
    private static IConfiguration Config(params (string, string)[] pairs) =>
        new ConfigurationBuilder().AddInMemoryCollection(pairs.ToDictionary(p => p.Item1, p => (string?)p.Item2)).Build();

    [Fact]
    public void DisabledByDefault() => Assert.Null(ForwardedHeadersSetup.Build(Config()));

    [Fact]
    public void EnabledWithoutProxiesStillIgnoresHeaders() =>
        Assert.Null(ForwardedHeadersSetup.Build(Config(("ForwardedHeaders:Enabled", "true"))));

    [Fact]
    public void EnabledTrustsOnlyListedProxies()
    {
        var o = ForwardedHeadersSetup.Build(Config(
            ("ForwardedHeaders:Enabled", "true"),
            ("ForwardedHeaders:KnownProxies:0", "10.0.0.5"),
            ("ForwardedHeaders:KnownProxies:1", "không-phải-ip")));
        Assert.NotNull(o);
        Assert.Single(o!.KnownProxies);
        Assert.Equal("10.0.0.5", o.KnownProxies[0].ToString());
        Assert.Empty(o.KnownNetworks);
    }

    [Fact]
    public void ExplicitlyDisabledIgnoresProxies() =>
        Assert.Null(ForwardedHeadersSetup.Build(Config(("ForwardedHeaders:Enabled", "false"), ("ForwardedHeaders:KnownProxies:0", "10.0.0.5"))));
}
