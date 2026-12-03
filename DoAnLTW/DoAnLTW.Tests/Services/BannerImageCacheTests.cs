using System.Net;
using DoAnLTW.Data;
using DoAnLTW.Models;
using DoAnLTW.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace DoAnLTW.Tests.Services;

public class BannerImageCacheTests
{
    private static readonly byte[] Jpeg = [0xff, 0xd8, 0xff, 0xd9];
    private const string Credit = "https://pixabay.com/photos/test-123/";

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task FileMissing_UsesDatabaseEvenWithoutKeyOrWhenNetworkFails(bool withKey)
    {
        var root = Path.Combine(Path.GetTempPath(), "banner-test-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            using var db = NewDb();
            var query = BannerImageService.QueryFor("Black Friday");
            db.BannerAnhCaches.Add(new BannerAnh { Hash = BannerImageService.HashFor(query), TuKhoa = query,
                DuLieu = Jpeg, CreditUrl = Credit, CapNhatLuc = DateTime.UtcNow });
            await db.SaveChangesAsync();
            var calls = 0;
            using var http = new HttpClient(new Handler(_ => { calls++; return new HttpResponseMessage(HttpStatusCode.InternalServerError); }))
                { BaseAddress = new Uri("https://pixabay.com/api/") };
            using var cache = new MemoryCache(new MemoryCacheOptions());
            var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
                { ["Pixabay:ApiKey"] = withKey ? "test" : null }).Build();
            var env = Mock.Of<IWebHostEnvironment>(x => x.WebRootPath == root);
            var service = new BannerImageService(http, config, env, cache, NullLogger<BannerImageService>.Instance, db);
            var result = await service.GetAsync("Black Friday");
            Assert.Equal(Credit, result.CreditUrl);
            Assert.Equal(0, calls);
            Assert.Equal(Jpeg, await File.ReadAllBytesAsync(Path.Combine(root, result.Url.TrimStart('/').Replace('/', Path.DirectorySeparatorChar))));
        }
        finally { Directory.Delete(root, true); }
    }

    [Fact]
    public async Task Preload_SkipsExistingRowsAndDoesNotCallNetworkWithoutKey()
    {
        var root = Path.Combine(Path.GetTempPath(), "banner-test-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var calls = 0;
            var dbName = Guid.NewGuid().ToString("N");
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddMemoryCache();
            services.AddDbContext<DbContext_TuiXach>(o => o.UseInMemoryDatabase(dbName));
            var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
                { ["Pixabay:ApiKey"] = "test" }).Build();
            services.AddSingleton<IConfiguration>(config);
            services.AddSingleton(Mock.Of<IWebHostEnvironment>(x => x.WebRootPath == root && x.ContentRootPath == root));
            services.AddScoped<IBannerImageService>(sp => new BannerImageService(
                new HttpClient(new Handler(_ => { calls++; return new HttpResponseMessage(HttpStatusCode.InternalServerError); }))
                    { BaseAddress = new Uri("https://pixabay.com/api/") }, config,
                sp.GetRequiredService<IWebHostEnvironment>(), sp.GetRequiredService<IMemoryCache>(),
                NullLogger<BannerImageService>.Instance, sp.GetRequiredService<DbContext_TuiXach>()));
            using var provider = services.BuildServiceProvider();
            using (var scope = provider.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<DbContext_TuiXach>();
                foreach (var query in BannerImageService.AllQueries)
                    db.BannerAnhCaches.Add(new BannerAnh { Hash = BannerImageService.HashFor(query), TuKhoa = query,
                        DuLieu = Jpeg, CreditUrl = Credit });
                await db.SaveChangesAsync();
            }
            var sync = new BannerImageSyncService(provider.GetRequiredService<IServiceScopeFactory>(), config,
                provider.GetRequiredService<IWebHostEnvironment>(),
                NullLogger<BannerImageSyncService>.Instance);
            await sync.PreloadAsync();
            Assert.Equal(0, calls);
            config["Pixabay:ApiKey"] = null;
            using (var scope = provider.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<DbContext_TuiXach>();
                db.BannerAnhCaches.RemoveRange(db.BannerAnhCaches);
                await db.SaveChangesAsync();
            }
            await sync.PreloadAsync();
            Assert.Equal(0, calls);
        }
        finally { Directory.Delete(root, true); }
    }

    private static DbContext_TuiXach NewDb() => new(new DbContextOptionsBuilder<DbContext_TuiXach>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString("N")).Options);

    private sealed class Handler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(respond(request));
    }
}
