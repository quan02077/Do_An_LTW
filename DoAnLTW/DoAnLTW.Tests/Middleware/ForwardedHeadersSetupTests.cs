using DoAnLTW.Infrastructure;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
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

    private sealed class CapturingLogger : ILogger
    {
        public List<(LogLevel Level, string Message)> Entries { get; } = [];
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            Entries.Add((logLevel, formatter(state, exception)));
    }

    [Fact]
    public void EnabledWithoutProxiesLogsWarningMentioningKnownProxies()
    {
        var log = new CapturingLogger();
        Assert.Null(ForwardedHeadersSetup.Build(Config(("ForwardedHeaders:Enabled", "true")), log));
        Assert.Contains(log.Entries, e => e.Level == LogLevel.Warning && e.Message.Contains("KnownProxies"));
    }

    [Fact]
    public void EnabledWithOnlyInvalidProxiesLogsWarningsAndDoesNotThrow()
    {
        var log = new CapturingLogger();
        Assert.Null(ForwardedHeadersSetup.Build(Config(
            ("ForwardedHeaders:Enabled", "true"), ("ForwardedHeaders:KnownProxies:0", "abc")), log));
        Assert.Equal(2, log.Entries.Count(e => e.Level == LogLevel.Warning));
    }

    [Fact]
    public void ValidProxiesAndDisabledDoNotWarn()
    {
        var log = new CapturingLogger();
        ForwardedHeadersSetup.Build(Config(("ForwardedHeaders:Enabled", "true"), ("ForwardedHeaders:KnownProxies:0", "10.0.0.5")), log);
        ForwardedHeadersSetup.Build(Config(), log);
        Assert.Empty(log.Entries);
    }

    [Fact]
    public void ProtoNotTrustedByDefault()
    {
        var o = ForwardedHeadersSetup.Build(Config(("ForwardedHeaders:Enabled", "true"), ("ForwardedHeaders:KnownProxies:0", "10.0.0.5")));
        Assert.Equal(ForwardedHeaders.XForwardedFor, o!.ForwardedHeaders);
    }

    [Fact]
    public void ProtoTrustedOnlyWhenTrustProtoTrue()
    {
        var o = ForwardedHeadersSetup.Build(Config(("ForwardedHeaders:Enabled", "true"), ("ForwardedHeaders:TrustProto", "true"),
            ("ForwardedHeaders:KnownProxies:0", "10.0.0.5")));
        Assert.Equal(ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto, o!.ForwardedHeaders);
    }

    [Fact]
    public void ExplicitlyDisabledIgnoresProxies() =>
        Assert.Null(ForwardedHeadersSetup.Build(Config(("ForwardedHeaders:Enabled", "false"), ("ForwardedHeaders:KnownProxies:0", "10.0.0.5"))));
}
