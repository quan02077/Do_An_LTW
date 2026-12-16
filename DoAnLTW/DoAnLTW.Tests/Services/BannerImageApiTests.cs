using System.Net;
using System.Reflection;
using DoAnLTW.Controllers;
using DoAnLTW.Data;
using DoAnLTW.Models;
using DoAnLTW.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace DoAnLTW.Tests.Services;

public class BannerImageApiTests
{
    private static DbContext_TuiXach Db(string? name = null) => new(new DbContextOptionsBuilder<DbContext_TuiXach>()
        .UseInMemoryDatabase(name ?? Guid.NewGuid().ToString("N")).Options);

    [Theory]
    [InlineData("Tết Nguyên Đán", "tet")]
    [InlineData("Ngày Quốc tế Phụ nữ 8/3", "8-3")]
    [InlineData("Giải phóng miền Nam 30/4", "30-4")]
    [InlineData("Ngày Quốc khánh 2-9", "quoc-khanh")]
    [InlineData("Black Friday", "black-friday")]
    [InlineData("Nhà giáo Việt Nam 20/11", "20-11")]
    [InlineData("Tết Dương lịch", "duong-lich")]
    [InlineData("Lunar New Year", "tet")]
    [InlineData("International Women's Day", "8-3")]
    [InlineData("Reunification Day", "30-4")]
    [InlineData("International Workers' Day", "1-5")]
    [InlineData("National Day", "quoc-khanh")]
    [InlineData("Hung Kings", "hung-vuong")]
    [InlineData("Vietnamese Women's Day", "20-10")]
    [InlineData("Teachers' Day", "20-11")]
    [InlineData("Mid-Autumn Festival", "trung-thu")]
    [InlineData("Christmas", "giang-sinh")]
    [InlineData("Thanksgiving", "thanksgiving")]
    public void KeyFor_RecognizesHoliday(string name, string expected) => Assert.Equal(expected, BannerImageService.KeyFor(name));

    [Theory]
    [InlineData("18/3")]
    [InlineData("21/5")]
    [InlineData("12/9")]
    [InlineData("130/4")]
    public void KeyFor_DoesNotMatchDateFragments(string name) => Assert.Null(BannerImageService.KeyFor(name));

    [Fact]
    public async Task UnknownEvents_UseDistinctQueriesEvenWhenCommonQueryCached()
    {
        var root = Path.Combine(Path.GetTempPath(), "banner-query-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            using var db = Db();
            var common = BannerImageService.AllQueries[^1];
            db.BannerAnhCaches.Add(new BannerAnh { Hash = BannerImageService.HashFor(common), TuKhoa = common,
                DuLieu = [0xff, 0xd8, 0xff], CreditUrl = "https://pixabay.com/photos/common/" });
            await db.SaveChangesAsync();
            var searches = new List<string>();
            using var http = new HttpClient(new Handler(request =>
            {
                if (request.RequestUri!.Host == "pixabay.com")
                {
                    searches.Add(request.RequestUri.Query);
                    return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(
                        """{"hits":[{"webformatURL":"https://cdn.pixabay.com/photo.jpg","pageURL":"https://pixabay.com/photos/new/"}]}""") };
                }
                var content = new ByteArrayContent([0xff, 0xd8, 0xff]);
                content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/jpeg");
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = content };
            })) { BaseAddress = new Uri("https://pixabay.com/api/") };
            using var cache = new MemoryCache(new MemoryCacheOptions());
            var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
                { ["Pixabay:ApiKey"] = "test" }).Build();
            var env = Mock.Of<IWebHostEnvironment>(x => x.WebRootPath == root);
            var service = new BannerImageService(http, config, env, cache, NullLogger<BannerImageService>.Instance, db);
            var first = await service.GetAsync("Dịp mới 24/11");
            var second = await service.GetAsync("Lễ hội khác 25/11");
            Assert.NotEqual(first.Url, second.Url);
            Assert.Equal(2, searches.Count);
            Assert.Contains("dip%20moi%2024%2011", searches[0], StringComparison.OrdinalIgnoreCase);
            Assert.Contains("le%20hoi%20khac%2025%2011", searches[1], StringComparison.OrdinalIgnoreCase);
        }
        finally { Directory.Delete(root, true); }
    }

    [Fact]
    public async Task SeedImage_WinsOverPixabayCache()
    {
        using var db = Db();
        db.BannerAnhCaches.Add(new BannerAnh { Hash = BannerImageService.HashFor("seed:tet"), Khoa = "tet",
            TuKhoa = "tet", NguonAnh = "seed", ContentType = "image/jpeg", DuLieu = [0xff, 0xd8, 0xff], CapNhatLuc = DateTime.UtcNow });
        await db.SaveChangesAsync();
        var calls = 0;
        using var http = new HttpClient(new Handler(_ => { calls++; return new HttpResponseMessage(HttpStatusCode.InternalServerError); }));
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var env = Mock.Of<IWebHostEnvironment>(x => x.WebRootPath == Path.GetTempPath());
        var config = new ConfigurationBuilder().Build();
        var service = new BannerImageService(http, config, env, cache, NullLogger<BannerImageService>.Instance, db);
        Assert.Equal("/api/banner-images/tet", (await service.GetAsync("Tết Nguyên Đán")).Url);
        Assert.Equal(0, calls);
    }

    [Fact]
    public async Task NoSeedAndNoKey_ReturnsFallbackWithoutNetwork()
    {
        using var db = Db();
        var calls = 0;
        using var http = new HttpClient(new Handler(_ => { calls++; return new HttpResponseMessage(HttpStatusCode.InternalServerError); }));
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var env = Mock.Of<IWebHostEnvironment>(x => x.WebRootPath == Path.GetTempPath());
        var service = new BannerImageService(http, new ConfigurationBuilder().Build(), env, cache,
            NullLogger<BannerImageService>.Instance, db);
        Assert.Equal(BannerImageService.FallbackUrl, (await service.GetAsync("Dịp mới 24/11")).Url);
        Assert.Equal(0, calls);
        Assert.Equal("dip moi 24 11 vietnam celebration", BannerImageService.FallbackQueryFor("Dịp mới 24/11"));
        Assert.DoesNotContain("!", BannerImageService.FallbackQueryFor(new string('a', 100) + "!"));
        Assert.True(BannerImageService.FallbackQueryFor(new string('a', 100)).Length <= 80);
    }

    [Fact]
    public async Task DefaultSeed_UsedAfterEventCacheAndBeforeStaticFallback()
    {
        var root = Path.Combine(Path.GetTempPath(), "banner-order-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            using var db = Db();
            db.BannerAnhCaches.Add(new BannerAnh { Hash = BannerImageService.HashFor("seed:mac-dinh"),
                Khoa = "mac-dinh", TuKhoa = "mac-dinh", DuLieu = [0xff, 0xd8, 0xff] });
            await db.SaveChangesAsync();
            using var http = new HttpClient(new Handler(_ => new HttpResponseMessage(HttpStatusCode.InternalServerError)));
            using var cache = new MemoryCache(new MemoryCacheOptions());
            var env = Mock.Of<IWebHostEnvironment>(x => x.WebRootPath == root);
            var service = new BannerImageService(http, new ConfigurationBuilder().Build(), env, cache,
                NullLogger<BannerImageService>.Instance, db);
            Assert.Equal("/api/banner-images/mac-dinh", (await service.GetAsync("Lễ mới 24/11")).Url);
            var query = BannerImageService.FallbackQueryFor("Lễ mới 24/11");
            db.BannerAnhCaches.Add(new BannerAnh { Hash = BannerImageService.HashFor(query), TuKhoa = query,
                DuLieu = [0xff, 0xd8, 0xff], CreditUrl = "https://pixabay.com/photos/event/" });
            await db.SaveChangesAsync();
            Assert.StartsWith("/images/holiday-cache/", (await service.GetAsync("Lễ mới 24/11")).Url);
            db.BannerAnhCaches.RemoveRange(db.BannerAnhCaches);
            await db.SaveChangesAsync();
            Assert.Equal(BannerImageService.FallbackUrl, (await service.GetAsync("Sự kiện khác")).Url);
        }
        finally { Directory.Delete(root, true); }
    }

    [Fact]
    public async Task SeedLoad_DoesNotOverwriteUpload()
    {
        var root = Path.Combine(Path.GetTempPath(), "seed-test-" + Guid.NewGuid().ToString("N"));
        var folder = Path.Combine(root, "Data", "SeedImages", "holidays");
        Directory.CreateDirectory(folder);
        try
        {
            await File.WriteAllBytesAsync(Path.Combine(folder, "tet.jpg"), [0xff, 0xd8, 0xff]);
            var services = new ServiceCollection();
            var name = Guid.NewGuid().ToString("N");
            services.AddDbContext<DbContext_TuiXach>(o => o.UseInMemoryDatabase(name));
            using var provider = services.BuildServiceProvider();
            using (var scope = provider.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<DbContext_TuiXach>();
                db.BannerAnhCaches.Add(new BannerAnh { Hash = BannerImageService.HashFor("upload:tet"), Khoa = "tet",
                    TuKhoa = "tet", NguonAnh = "upload", DuLieu = [0xff, 0xd8, 0xee] });
                await db.SaveChangesAsync();
            }
            var env = Mock.Of<IWebHostEnvironment>(x => x.ContentRootPath == root);
            var sync = new BannerImageSyncService(provider.GetRequiredService<IServiceScopeFactory>(),
                new ConfigurationBuilder().Build(), env, NullLogger<BannerImageSyncService>.Instance);
            await sync.PreloadAsync();
            using var verify = provider.CreateScope();
            var row = await verify.ServiceProvider.GetRequiredService<DbContext_TuiXach>().BannerAnhCaches.SingleAsync();
            Assert.Equal("upload", row.NguonAnh);
            Assert.Equal((byte)0xee, row.DuLieu[2]);
        }
        finally { Directory.Delete(root, true); }
    }

    [Fact]
    public async Task Preload_SeedFolderFailureDoesNotEscape()
    {
        var services = new ServiceCollection();
        using var provider = services.BuildServiceProvider();
        var env = Mock.Of<IWebHostEnvironment>();
        var sync = new BannerImageSyncService(provider.GetRequiredService<IServiceScopeFactory>(),
            new ConfigurationBuilder().Build(), env, NullLogger<BannerImageSyncService>.Instance);
        await sync.PreloadAsync();
    }

    [Fact]
    public async Task Api_Returns404EtagAnd304()
    {
        using var db = Db();
        var controller = new BannerImagesController(new BannerImageStore(db)) { ControllerContext = new ControllerContext
            { HttpContext = new DefaultHttpContext() } };
        Assert.IsType<NotFoundResult>(await controller.Get("tet", default));
        db.BannerAnhCaches.Add(new BannerAnh { Hash = BannerImageService.HashFor("seed:tet"), Khoa = "tet",
            TuKhoa = "tet", DuLieu = [0xff, 0xd8, 0xff], CapNhatLuc = DateTime.UtcNow });
        await db.SaveChangesAsync();
        Assert.IsType<FileContentResult>(await controller.Get("tet", default));
        var etag = controller.Response.Headers.ETag.ToString();
        Assert.False(string.IsNullOrEmpty(etag));
        Assert.Equal("public,max-age=86400", controller.Response.Headers.CacheControl.ToString());
        controller.Request.Headers.IfNoneMatch = etag;
        Assert.Equal(304, Assert.IsType<StatusCodeResult>(await controller.Get("tet", default)).StatusCode);
        controller.Request.Headers.IfNoneMatch = "\"wrong\"";
        Assert.IsType<FileContentResult>(await controller.Get("tet", default));
    }

    [Fact]
    public async Task Upload_RejectsNonJpegAndRequiresAdminAndCsrf()
    {
        using var db = Db();
        var controller = new BannerImagesController(new BannerImageStore(db)) { ControllerContext = new ControllerContext
            { HttpContext = new DefaultHttpContext() } };
        var file = new FormFile(new MemoryStream([0xff, 0xd8, 0xff]), 0, 3, "file", "test.png")
            { Headers = new HeaderDictionary(), ContentType = "image/png" };
        Assert.IsType<BadRequestResult>(await controller.Upload("tet", file, default));
        var action = typeof(BannerImagesController).GetMethod(nameof(BannerImagesController.Upload))!;
        Assert.Equal(Roles.Admin, action.GetCustomAttribute<AuthorizeAttribute>()?.Roles);
        Assert.NotNull(action.GetCustomAttribute<ValidateAntiForgeryTokenAttribute>());
        var wrongKey = new FormFile(new MemoryStream([0xff, 0xd8, 0xff]), 0, 3, "file", "test.jpg")
            { Headers = new HeaderDictionary(), ContentType = "image/jpeg" };
        Assert.IsType<BadRequestResult>(await controller.Upload("Bad Key", wrongKey, default));
        var wrongMagic = new FormFile(new MemoryStream([0x00, 0x00, 0x00]), 0, 3, "file", "test.jpg")
            { Headers = new HeaderDictionary(), ContentType = "image/jpeg" };
        Assert.IsType<BadRequestResult>(await controller.Upload("tet", wrongMagic, default));
        var oversized = new FormFile(new MemoryStream(new byte[6_000_001]), 0, 6_000_001, "file", "test.jpg")
            { Headers = new HeaderDictionary(), ContentType = "image/jpeg" };
        Assert.IsType<BadRequestResult>(await controller.Upload("tet", oversized, default));
    }

    [Fact]
    public async Task Delete_RemovesImageThen404AndRequiresAdmin()
    {
        using var db = Db();
        db.BannerAnhCaches.Add(new BannerAnh { Hash = BannerImageService.HashFor("seed:tet"), Khoa = "tet",
            TuKhoa = "tet", NguonAnh = "seed", DuLieu = [0xff, 0xd8, 0xff] });
        await db.SaveChangesAsync();
        var controller = new BannerImagesController(new BannerImageStore(db)) { ControllerContext = new ControllerContext
            { HttpContext = new DefaultHttpContext() } };
        var result = Assert.IsType<OkObjectResult>(await controller.Delete("tet", default));
        Assert.Contains("nạp lại", result.Value!.ToString());
        Assert.Empty(db.BannerAnhCaches);
        Assert.IsType<NotFoundResult>(await controller.Delete("tet", default));
        var action = typeof(BannerImagesController).GetMethod(nameof(BannerImagesController.Delete))!;
        Assert.Equal(Roles.Admin, action.GetCustomAttribute<AuthorizeAttribute>()?.Roles);
        Assert.NotNull(action.GetCustomAttribute<ValidateAntiForgeryTokenAttribute>());
    }

    private sealed class Handler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(respond(request));
    }
}
