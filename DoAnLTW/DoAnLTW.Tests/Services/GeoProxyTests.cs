using System.Net;
using System.Security.Claims;
using System.Text;
using System.Text.Encodings.Web;
using DoAnLTW.Controllers;
using DoAnLTW.Data;
using DoAnLTW.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;

namespace DoAnLTW.Tests.Services;

public class GeoProxyTests
{
    private static readonly byte[] ValidPng =
    [
        0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A,
        0x00, 0x00, 0x00, 0x0D, 0x49, 0x48, 0x44, 0x52
    ];

    private sealed class StubHttpHandler(Func<HttpRequestMessage, HttpResponseMessage> responder) : HttpMessageHandler
    {
        public int CallCount => _callCount;
        private int _callCount;
        public List<HttpRequestMessage> Requests { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref _callCount);
            lock (Requests) { Requests.Add(request); }
            return Task.FromResult(responder(request));
        }
    }

    private sealed class MutableTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = utcNow;
        public override DateTimeOffset GetUtcNow() => Now;
        public void Advance(TimeSpan delta) => Now += delta;
    }

    private static (ServiceProvider Provider, GeoController Controller, StubHttpHandler Handler, MutableTimeProvider Clock) CreateGeoHarness(
        Func<HttpRequestMessage, HttpResponseMessage> responder,
        Action<GeoProxyOptions>? configure = null,
        bool offline = false)
    {
        var dbName = "GeoProxyTest_" + Guid.NewGuid().ToString("N");
        var services = new ServiceCollection();
        services.AddDbContext<DbContext_TuiXach>(o => o.UseInMemoryDatabase(dbName));
        var provider = services.BuildServiceProvider();

        var clock = new MutableTimeProvider(new DateTimeOffset(2026, 12, 13, 10, 0, 0, TimeSpan.Zero));
        var cache = new ApiCacheService(
            clock,
            Options.Create(new ApiCacheOptions()),
            NullLogger<ApiCacheService>.Instance);

        var opts = new GeoProxyOptions
        {
            NominatimMinInterval = TimeSpan.Zero
        };
        configure?.Invoke(opts);

        var handler = new StubHttpHandler(responder);
        var httpFactory = new Mock<IHttpClientFactory>();
        httpFactory.Setup(x => x.CreateClient(GeoProxyService.NominatimClientName)).Returns(() =>
        {
            var c = new HttpClient(handler, disposeHandler: false) { BaseAddress = new Uri(opts.NominatimBaseUrl) };
            c.DefaultRequestHeaders.UserAgent.ParseAdd(opts.UserAgent);
            return c;
        });
        httpFactory.Setup(x => x.CreateClient(GeoProxyService.OsmTileClientName)).Returns(() =>
        {
            var c = new HttpClient(handler, disposeHandler: false) { BaseAddress = new Uri(opts.OsmTileBaseUrl) };
            c.DefaultRequestHeaders.UserAgent.ParseAdd(opts.UserAgent);
            return c;
        });

        var gate = new NominatimRateGate(clock, Options.Create(opts));
        var geo = new GeoProxyService(httpFactory.Object, cache, gate, Options.Create(opts),
            NullLogger<GeoProxyService>.Instance, Options.Create(new ExternalApiOptions { OfflineMode = offline }));
        var controller = new GeoController(geo, Options.Create(opts))
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };

        return (provider, controller, handler, clock);
    }

    [Fact]
    public async Task Reverse_OfflineMode_SkipsNetworkAndOffersManualAddress()
    {
        var (provider, controller, handler, _) = CreateGeoHarness(_ => throw new Exception("Network called"), offline: true);
        using (provider)
        {
            var result = Assert.IsType<ContentResult>(await controller.Reverse("10.7769", "106.7009", CancellationToken.None));
            Assert.Equal(StatusCodes.Status503ServiceUnavailable, result.StatusCode);
            Assert.Equal(0, handler.CallCount);
        }
    }

    [Fact]
    public async Task Tile_OfflineMode_SkipsNetworkAndReturns204()
    {
        var (provider, controller, handler, _) = CreateGeoHarness(_ => throw new Exception("Network called"), offline: true);
        using (provider)
        {
            Assert.IsType<NoContentResult>(await controller.Tile("14", "13048", "7698", CancellationToken.None));
            Assert.Equal(0, handler.CallCount);
        }
    }

    [Theory]
    [InlineData(null, "106.7")]
    [InlineData("abc", "106.7")]
    [InlineData("10.7", "NaN")]
    [InlineData("https://evil.com", "106.7")]
    [InlineData("10.7", "http://127.0.0.1")]
    [InlineData("48.8566", "2.3522")]
    [InlineData("-10.0", "106.7")]
    public async Task Reverse_InvalidOrOutOfVietnamCoordinates_Returns400(string? lat, string? lon)
    {
        var (provider, controller, handler, _) = CreateGeoHarness(_ => new HttpResponseMessage(HttpStatusCode.OK));
        using var _p = provider;

        var result = await controller.Reverse(lat, lon, CancellationToken.None);

        var content = Assert.IsType<ContentResult>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, content.StatusCode);
        Assert.Equal(0, handler.CallCount);
    }

    [Fact]
    public async Task Reverse_RoundsCoordinates_CachesInDb_AndServesStaleWhenOffline()
    {
        var failUpstream = false;
        var (provider, controller, handler, clock) = CreateGeoHarness(_ =>
        {
            if (failUpstream) throw new HttpRequestException("Offline");
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{\"display_name\":\"Quận 1, TP. Hồ Chí Minh\"}", Encoding.UTF8, "application/json")
            };
        });
        using var _p = provider;

        var first = await controller.Reverse("10.77691", "106.70091", CancellationToken.None);
        Assert.Equal(StatusCodes.Status200OK, Assert.IsType<ContentResult>(first).StatusCode);
        Assert.Equal("MISS", controller.Response.Headers["X-Cache"].ToString());
        Assert.Equal(1, handler.CallCount);
        Assert.Contains("accept-language=vi", handler.Requests[0].RequestUri!.Query);
        Assert.Contains("BaSauBags", handler.Requests[0].Headers.UserAgent.ToString());

        // Nearby coordinates round to the exact same 4-decimal key -> DB cache HIT
        var second = await controller.Reverse("10.77694", "106.70094", CancellationToken.None);
        Assert.Equal(StatusCodes.Status200OK, Assert.IsType<ContentResult>(second).StatusCode);
        Assert.Equal("HIT", controller.Response.Headers["X-Cache"].ToString());
        Assert.Equal(1, handler.CallCount);

        // Expire cache & simulate offline -> stale-while-error returns cached address
        clock.Advance(TimeSpan.FromDays(32));
        failUpstream = true;
        var offlineHit = await controller.Reverse("10.7769", "106.7009", CancellationToken.None);
        Assert.Equal(StatusCodes.Status200OK, Assert.IsType<ContentResult>(offlineHit).StatusCode);
        Assert.Equal("STALE", controller.Response.Headers["X-Cache"].ToString());

        // Uncached point while offline -> 503 friendly error
        var offlineMiss = await controller.Reverse("21.0285", "105.8542", CancellationToken.None);
        var status = Assert.IsType<ContentResult>(offlineMiss);
        Assert.Equal(StatusCodes.Status503ServiceUnavailable, status.StatusCode);
    }

    [Theory]
    [InlineData("-1", "0", "0")]
    [InlineData("4", "0", "0")]
    [InlineData("19", "0", "0")]
    [InlineData("14", "-1", "0")]
    [InlineData("14", "16384", "0")]
    [InlineData("14", "0", "99999")]
    [InlineData("14", "abc", "0")]
    [InlineData("http:", "evil", "com")]
    public async Task Tile_InvalidParameters_Returns400(string z, string x, string y)
    {
        var (provider, controller, handler, _) = CreateGeoHarness(_ => new HttpResponseMessage(HttpStatusCode.OK));
        using var _p = provider;

        var result = await controller.Tile(z, x, y, CancellationToken.None);

        var content = Assert.IsType<ContentResult>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, content.StatusCode);
        Assert.Equal(0, handler.CallCount);
    }

    [Fact]
    public async Task Tile_CachesPng_SupportsEtag304_AndHandlesOfflineGracefully()
    {
        var failUpstream = false;
        var (provider, controller, handler, clock) = CreateGeoHarness(_ =>
        {
            if (failUpstream) throw new HttpRequestException("Offline");
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new ByteArrayContent(ValidPng)
            };
        });
        using var _p = provider;

        var first = await controller.Tile("14", "13048", "7698", CancellationToken.None);
        var file = Assert.IsType<FileContentResult>(first);
        Assert.Equal("image/png", file.ContentType);
        Assert.Equal(ValidPng, file.FileContents);
        Assert.Equal("MISS", controller.Response.Headers["X-Cache"].ToString());
        Assert.Contains("public", controller.Response.Headers.CacheControl.ToString());
        var etag = controller.Response.Headers.ETag.ToString();
        Assert.False(string.IsNullOrWhiteSpace(etag));
        Assert.Equal(1, handler.CallCount);

        // Conditional request with matching ETag -> 304 Not Modified without calling upstream
        controller.ControllerContext.HttpContext = new DefaultHttpContext();
        controller.Request.Headers.IfNoneMatch = etag;
        var notModified = await controller.Tile("14", "13048", "7698", CancellationToken.None);
        var status304 = Assert.IsType<StatusCodeResult>(notModified);
        Assert.Equal(StatusCodes.Status304NotModified, status304.StatusCode);
        Assert.Equal(1, handler.CallCount);

        // Expire and go offline -> stale cached tile still served
        clock.Advance(TimeSpan.FromDays(16));
        failUpstream = true;
        controller.ControllerContext.HttpContext = new DefaultHttpContext();
        var stale = await controller.Tile("14", "13048", "7698", CancellationToken.None);
        Assert.IsType<FileContentResult>(stale);
        Assert.Equal("STALE", controller.Response.Headers["X-Cache"].ToString());

        // Uncached tile while offline -> 204 No Content (no UI crash)
        controller.ControllerContext.HttpContext = new DefaultHttpContext();
        var missingOffline = await controller.Tile("14", "13049", "7698", CancellationToken.None);
        Assert.IsType<NoContentResult>(missingOffline);
    }

    private sealed class TestAuthHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            if (!Request.Headers.TryGetValue("X-Test-User", out var u) || string.IsNullOrWhiteSpace(u))
                return Task.FromResult(AuthenticateResult.NoResult());

            var principal = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTypes.NameIdentifier, u.ToString()), new Claim(ClaimTypes.Name, "user" + u)], Scheme.Name));
            return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, Scheme.Name)));
        }
    }

    [Fact]
    public async Task GeoEndpoints_EnforceAuthAndRateLimitViaHttpPipeline()
    {
        var dbName = "GeoHttpTest_" + Guid.NewGuid().ToString("N");
        var stubHandler = new StubHttpHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("{\"display_name\":\"TP. Hồ Chí Minh\"}", Encoding.UTF8, "application/json")
        });

        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("https_port", "");
            builder.UseSetting("GeoProxy:ReversePerUserPerMinute", "2");
            builder.UseSetting("GeoProxy:NominatimMinInterval", "00:00:00");
            builder.ConfigureTestServices(services =>
            {
                services.Remove(services.Single(x => x.ServiceType == typeof(DbContextOptions<DbContext_TuiXach>)));
                services.AddDbContext<DbContext_TuiXach>(o => o.UseInMemoryDatabase(dbName));
                foreach (var hosted in services.Where(x => x.ServiceType == typeof(IHostedService) &&
                    x.ImplementationType?.Namespace?.StartsWith("DoAnLTW", StringComparison.Ordinal) == true).ToList())
                    services.Remove(hosted);
                services.AddHttpClient(GeoProxyService.NominatimClientName)
                    .ConfigurePrimaryHttpMessageHandler(() => stubHandler);
                services.AddAuthentication(o =>
                {
                    o.DefaultAuthenticateScheme = "Test";
                    o.DefaultChallengeScheme = "Test";
                }).AddScheme<AuthenticationSchemeOptions, TestAuthHandler>("Test", _ => { });
            });
        });

        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("https://localhost")
        });

        // Unauthenticated -> 401
        using var unauth = await client.GetAsync("/api/geo/reverse?lat=10.7769&lon=106.7009");
        Assert.Equal(HttpStatusCode.Unauthorized, unauth.StatusCode);

        // Authenticated: 2 allowed, 3rd rejected with 429
        client.DefaultRequestHeaders.Add("X-Test-User", "42");
        using var r1 = await client.GetAsync("/api/geo/reverse?lat=10.7769&lon=106.7009");
        using var r2 = await client.GetAsync("/api/geo/reverse?lat=10.7769&lon=106.7009");
        using var r3 = await client.GetAsync("/api/geo/reverse?lat=10.7769&lon=106.7009");

        Assert.Equal(HttpStatusCode.OK, r1.StatusCode);
        Assert.Equal(HttpStatusCode.OK, r2.StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, r3.StatusCode);
        Assert.Equal(1, stubHandler.CallCount);
    }
}
