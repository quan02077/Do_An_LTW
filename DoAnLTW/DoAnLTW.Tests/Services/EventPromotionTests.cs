using DoAnLTW.Data;
using DoAnLTW.Models;
using DoAnLTW.Services;
using DoAnLTW.ViewModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.AspNetCore.Hosting;
using Moq;
using System.Net;
using System.Net.Http.Headers;

namespace DoAnLTW.Tests.Services;

public class EventPromotionTests
{
    private static readonly DateTime Today = new(2026, 11, 30, 12, 0, 0);

    [Fact]
    public void Banner_SelectsActiveCampaignAndSwitchesAtDateBoundary()
    {
        var campaign = new KhuyenMai { maKM = 3, tenKM = "Black Friday", maGiamGia = "BLACKFRIDAY",
            trangThai = true, phanTramGiam = 20, ngayBatDau = Today.Date, ngayKetThuc = Today.Date.AddDays(1) };
        var upcoming = PromotionBannerService.Select([campaign], Today.Date.AddDays(-1));
        Assert.False(upcoming.IsActive);
        Assert.Equal("Black Friday", upcoming.Title);
        Assert.Equal(Today.Date, upcoming.CountdownUntil!.Value.Date);
        var live = PromotionBannerService.Select([campaign], Today);
        Assert.True(live.IsActive);
        Assert.Contains("BLACKFRIDAY", live.Description);
        Assert.Equal("/Catalog", live.Url);
        Assert.Null(PromotionBannerService.Select([campaign], Today.Date.AddDays(2)).CampaignId);
    }

    [Fact]
    public void HolidayBanner_ShowsOnlyWithinTwoWeeksWithoutInventingDiscount()
    {
        var holiday = new VietnamHoliday(new DateOnly(2027, 1, 1), "Tết Dương lịch");
        Assert.Null(PromotionBannerService.SelectHoliday([holiday], new DateTime(2026, 12, 1)));
        var upcoming = PromotionBannerService.SelectHoliday([holiday], new DateTime(2026, 12, 25));
        Assert.Equal("TẾT DƯƠNG LỊCH", upcoming!.Title);
        Assert.DoesNotContain("%", upcoming.Description);
        Assert.False(upcoming.IsActive);
        Assert.True(PromotionBannerService.SelectHoliday([holiday], new DateTime(2027, 1, 1))!.IsActive);
    }

    [Fact]
    public void SaleCards_CombineHolidayAndDoubleDayWithoutInventingOffer()
    {
        var today = new DateOnly(2026, 12, 20);
        var cards = SaleCalendarService.Build(today,
            [new VietnamHoliday(new DateOnly(2027, 1, 1), "Tết Dương lịch")], []);
        var newYear = Assert.Single(cards, x => x.Date == "2027-01-01");
        Assert.Contains("Tết Dương lịch", newYear.Title);
        Assert.Contains("Sale 1.1", newYear.Title);
        Assert.Null(newYear.DiscountPercent);
        Assert.Null(newYear.CouponCode);
        Assert.Equal("/Catalog", newYear.Url);
    }

    [Fact]
    public void SaleCards_ShowRealDiscountOnlyForMatchingActiveCampaign()
    {
        var today = new DateOnly(2026, 12, 2);
        var campaign = new KhuyenMai { maKM = 8, tenKM = "Siêu Sale 12.12", maGiamGia = "SALE1212",
            trangThai = true, phanTramGiam = 20, ngayBatDau = new DateTime(2026, 12, 12),
            ngayKetThuc = new DateTime(2026, 12, 12) };
        var card = Assert.Single(SaleCalendarService.Build(today, [], [campaign]), x => x.Date == "2026-12-12");
        Assert.Equal(20, card.DiscountPercent);
        Assert.Equal("SALE1212", card.CouponCode);
        Assert.Equal("/Catalog", card.Url);
        campaign.trangThai = false;
        Assert.Null(Assert.Single(SaleCalendarService.Build(today, [], [campaign]), x => x.Date == "2026-12-12").DiscountPercent);
    }

    [Fact]
    public async Task HolidayApi_ParsesLocalNameAndCachesYear()
    {
        var requests = 0;
        var dbName = Guid.NewGuid().ToString("N");
        var services = new ServiceCollection();
        services.AddDbContext<DbContext_TuiXach>(o => o.UseInMemoryDatabase(dbName));
        await using var sp = services.BuildServiceProvider();
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var httpFactory = CreateStubHttpClientFactory(_ =>
        {
            requests++;
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""{"year":2026,"holidays":[{"date":"2026-09-02","name":"National Day","local_name":"Quốc khánh"}]}""")
            };
        });
        var clock = new FixedTimeProvider(new DateTimeOffset(2026, 8, 1, 0, 0, 0, TimeSpan.Zero));
        var sync = new NgayLeSyncService(httpFactory, sp.GetRequiredService<IServiceScopeFactory>(), cache, clock,
            NullLogger<NgayLeSyncService>.Instance);

        await sync.SyncYearAsync(2026);

        using var scope = sp.CreateScope();
        var reader = new VietnamHolidayService(scope.ServiceProvider.GetRequiredService<DbContext_TuiXach>(), cache);
        Assert.Contains(await reader.GetAsync(2026), x => x.Date == new DateOnly(2026, 9, 2) && x.Name == "Quốc khánh");
        Assert.Equal(29, (await reader.GetAsync(2026)).Count);
        Assert.Equal(1, requests);
    }

    [Fact]
    public async Task HolidayApi_FailureDoesNotBreakBannerFallback()
    {
        var dbName = Guid.NewGuid().ToString("N");
        var services = new ServiceCollection();
        services.AddDbContext<DbContext_TuiXach>(o => o.UseInMemoryDatabase(dbName));
        await using var sp = services.BuildServiceProvider();
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var httpFactory = CreateStubHttpClientFactory(_ => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
        var clock = new FixedTimeProvider(new DateTimeOffset(2026, 8, 1, 0, 0, 0, TimeSpan.Zero));
        var sync = new NgayLeSyncService(httpFactory, sp.GetRequiredService<IServiceScopeFactory>(), cache, clock,
            NullLogger<NgayLeSyncService>.Instance);

        Assert.Equal(0, await sync.SyncYearAsync(2026));

        using var scope = sp.CreateScope();
        var reader = new VietnamHolidayService(scope.ServiceProvider.GetRequiredService<DbContext_TuiXach>(), cache);
        Assert.Equal(28, (await reader.GetAsync(2026)).Count);
        Assert.Equal(28, (await reader.GetAsync(2026)).Count);
    }

    [Theory]
    [InlineData("Tết Nguyên Đán", "lunar new year vietnam lantern")]
    [InlineData("Christmas Sale", "christmas luxury gift")]
    [InlineData("Black Friday", "black friday shopping fashion")]
    public void BannerImage_MapsEventToImageQuery(string name, string expected) =>
        Assert.Equal(expected, BannerImageService.QueryFor(name));

    [Fact]
    public async Task BannerImage_DownloadsPixabayPhotoLocallyAndReusesIt()
    {
        var root = Path.Combine(Path.GetTempPath(), "holiday-image-test-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var count = 0;
            using var http = new HttpClient(new StubHandler(request =>
            {
                count++;
                if (request.RequestUri!.Host == "pixabay.com")
                    return new HttpResponseMessage(HttpStatusCode.OK)
                    {
                        Content = new StringContent("""{"hits":[{"webformatURL":"https://cdn.pixabay.com/holiday.jpg","pageURL":"https://pixabay.com/photos/holiday-123/"}]}""")
                    };
                var photo = new ByteArrayContent([0xff, 0xd8, 0xff, 0xd9]);
                photo.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = photo };
            })) { BaseAddress = new Uri("https://pixabay.com/api/") };
            using var cache = new MemoryCache(new MemoryCacheOptions());
            var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
                { ["Pixabay:ApiKey"] = "test-key" }).Build();
            var environment = Mock.Of<IWebHostEnvironment>(x => x.WebRootPath == root);
            using var db = new DbContext_TuiXach(new DbContextOptionsBuilder<DbContext_TuiXach>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString("N")).Options);
            var service = new BannerImageService(http, config, environment, cache, NullLogger<BannerImageService>.Instance, db);
            var image = await service.GetAsync("Tết Nguyên Đán");
            Assert.StartsWith("/images/holiday-cache/", image.Url);
            Assert.Equal("https://pixabay.com/photos/holiday-123/", image.CreditUrl);
            Assert.True(File.Exists(Path.Combine(root, image.Url.TrimStart('/').Replace('/', Path.DirectorySeparatorChar))));
            Assert.Equal(image, await service.GetAsync("Tết Nguyên Đán"));
            Assert.Equal(2, count);
        }
        finally { Directory.Delete(root, recursive: true); }
    }

    [Fact]
    public void Pricing_AppliesThroughLastDayOfCampaign()
    {
        var campaign = new KhuyenMai { trangThai = true, phanTramGiam = 20,
            ngayBatDau = Today.Date.AddDays(-1), ngayKetThuc = Today.Date };
        var bag = new TuiXach { donGia = 1000, KhuyenMai = campaign };
        Assert.Equal(800, new ProductPricingService().GetPrice(bag, Today).DonGiaApDung);
    }

    private static (Data.DbContext_TuiXach Db, CartService Cart, OrderService Orders) Create()
    {
        var db = LegacyTestHelpers.CreateInMemoryDbContext();
        db.KhachHangs.Add(new KhachHang { maKH = 1, maTK = 1, hoTen = "Buyer", ngaySinh = new DateTime(2000, 11, 3) });
        db.TuiXachs.Add(new TuiXach { maTui = 1, tenTui = "Bag", maThuongHieu = 1, maLoai = 1, donGia = 1000, soLuong = 5 });
        db.SaveChanges();
        var pricing = new ProductPricingService();
        var clock = new FixedTimeProvider(new DateTimeOffset(2026, 11, 30, 5, 0, 0, TimeSpan.Zero));
        return (db, new CartService(db, pricing), new OrderService(db, pricing, Mock.Of<INotificationService>(),
            Mock.Of<IOrderEmailQueue>(), NullLogger<OrderService>.Instance, clock));
    }

    private static CheckoutViewModel Request(string code) => new()
    {
        SelectedMaTui = [1], TenNguoiNhan = "Buyer", SdtNguoiNhan = "0901234567",
        DiaChiNhan = "HCM", PhuongThucThanhToan = PaymentMethod.COD, MaGiamGia = code
    };

    [Fact]
    public async Task BirthdayCode_DiscountsOnceAndPreservesStockOnReuse()
    {
        var (db, cart, orders) = Create(); using (db)
        {
            await cart.AddAsync(1, new() { MaTui = 1, SoLuong = 1 });
            var first = await orders.CheckoutAsync(1, Request("sinhnhat"));
            Assert.Equal(900, first.TongTien);
            Assert.Equal(100, Assert.Single(db.DonHangs).soTienGiamGia);
            await cart.AddAsync(1, new() { MaTui = 1, SoLuong = 1 });
            await Assert.ThrowsAsync<InvalidOperationException>(() => orders.CheckoutAsync(1, Request("SINHNHAT")));
            Assert.Single(db.DonHangs);
            Assert.Equal(4, db.TuiXachs.Single().soLuong);
        }
    }

    [Fact]
    public async Task EventCode_RejectsExpiredAndAppliesOnceWhenActive()
    {
        var (db, cart, orders) = Create(); using (db)
        {
            var campaign = new KhuyenMai { tenKM = "Sale", maGiamGia = "BLACKFRIDAY", trangThai = true,
                phanTramGiam = 25, ngayBatDau = Today.Date.AddDays(1), ngayKetThuc = Today.Date.AddDays(2) };
            db.KhuyenMais.Add(campaign);
            await db.SaveChangesAsync();
            await cart.AddAsync(1, new() { MaTui = 1, SoLuong = 1 });
            await Assert.ThrowsAsync<InvalidOperationException>(() => orders.CheckoutAsync(1, Request("BLACKFRIDAY")));
            Assert.Empty(db.DonHangs);
            Assert.Equal(5, db.TuiXachs.Single().soLuong);
            campaign.ngayBatDau = Today.Date;
            await db.SaveChangesAsync();
            Assert.Equal(750, (await orders.CheckoutAsync(1, Request("blackfriday"))).TongTien);
            await cart.AddAsync(1, new() { MaTui = 1, SoLuong = 1 });
            await Assert.ThrowsAsync<InvalidOperationException>(() => orders.CheckoutAsync(1, Request("BLACKFRIDAY")));
            Assert.Single(db.DonHangs);
            Assert.Equal(4, db.TuiXachs.Single().soLuong);
        }
    }

    private static IHttpClientFactory CreateStubHttpClientFactory(Func<HttpRequestMessage, HttpResponseMessage> respond)
    {
        var mock = new Mock<IHttpClientFactory>();
        mock.Setup(f => f.CreateClient(It.IsAny<string>()))
            .Returns(() => new HttpClient(new StubHandler(respond)) { BaseAddress = new Uri("https://tallyfy.com/") });
        return mock.Object;
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct) =>
            Task.FromResult(respond(request));
    }
}
