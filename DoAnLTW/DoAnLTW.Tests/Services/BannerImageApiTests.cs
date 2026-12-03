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
    public void KeyFor_RecognizesHoliday(string name, string expected) => Assert.Equal(expected, BannerImageService.KeyFor(name));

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
    public async Task Api_Returns404EtagAnd304()
    {
        using var db = Db();
        var controller = new BannerImagesController(db) { ControllerContext = new ControllerContext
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
    }

    [Fact]
    public async Task Upload_RejectsNonJpegAndRequiresAdminAndCsrf()
    {
        using var db = Db();
        var controller = new BannerImagesController(db) { ControllerContext = new ControllerContext
            { HttpContext = new DefaultHttpContext() } };
        var file = new FormFile(new MemoryStream([0xff, 0xd8, 0xff]), 0, 3, "file", "test.png")
            { Headers = new HeaderDictionary(), ContentType = "image/png" };
        Assert.IsType<BadRequestResult>(await controller.Upload("tet", file, default));
        var action = typeof(BannerImagesController).GetMethod(nameof(BannerImagesController.Upload))!;
        Assert.Equal(Roles.Admin, action.GetCustomAttribute<AuthorizeAttribute>()?.Roles);
        Assert.NotNull(action.GetCustomAttribute<ValidateAntiForgeryTokenAttribute>());
    }

    private sealed class Handler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(respond(request));
    }
}
