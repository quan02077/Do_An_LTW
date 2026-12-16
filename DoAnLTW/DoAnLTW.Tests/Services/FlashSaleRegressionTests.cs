using DoAnLTW.Models;
using DoAnLTW.Services;
using DoAnLTW.Tests.TestHelpers;
using Microsoft.Extensions.Caching.Memory;
using Moq;
using Microsoft.EntityFrameworkCore;

namespace DoAnLTW.Tests.Services;

public class FlashSaleRegressionTests
{
    private sealed class Clock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    [Fact]
    public void Pricing_UsesVietnamDateAndClampsAndRounds()
    {
        var campaign = new KhuyenMai { trangThai = true, ngayBatDau = new(2026, 12, 4), ngayKetThuc = new(2026, 12, 4), phanTramGiam = 100 };
        var bag = new TuiXach { donGia = 11m, KhuyenMai = campaign };
        var before = new ProductPricingService(new Clock(new(2026, 12, 3, 16, 59, 0, TimeSpan.Zero)));
        var after = new ProductPricingService(new Clock(new(2026, 12, 3, 17, 0, 0, TimeSpan.Zero)));
        Assert.Equal(11m, before.GetPrice(bag).DonGiaApDung);
        Assert.Equal(0, after.GetPrice(bag).DonGiaApDung);
        campaign.phanTramGiam = 0;
        Assert.Equal(11m, after.GetPrice(bag).DonGiaApDung);
        campaign.phanTramGiam = 50;
        Assert.Equal(5m, after.GetPrice(bag).DonGiaApDung);
        bag.donGia = 199_990m;
        campaign.phanTramGiam = 15;
        Assert.Equal(169_991m, after.GetPrice(bag).DonGiaApDung);
    }

    [Fact]
    public async Task FlashSale_FiltersCampaignStateStockAndSelection()
    {
        using var db = TestDbContextFactory.Create();
        var today = new DateTime(2026, 12, 4);
        var campaigns = new[]
        {
            new KhuyenMai { maKM = 1, tenKM = "Live", trangThai = true, ngayBatDau = today, ngayKetThuc = today, phanTramGiam = 20 },
            new KhuyenMai { maKM = 2, tenKM = "Soon", trangThai = true, ngayBatDau = today.AddDays(1), ngayKetThuc = today.AddDays(2) },
            new KhuyenMai { maKM = 3, tenKM = "Old", trangThai = true, ngayBatDau = today.AddDays(-2), ngayKetThuc = today.AddDays(-1) },
            new KhuyenMai { maKM = 4, tenKM = "Off", trangThai = false, ngayBatDau = today, ngayKetThuc = today }
        };
        db.KhuyenMais.AddRange(campaigns);
        db.ThuongHieus.Add(new ThuongHieu { maThuongHieu = 1, tenThuongHieu = "Test" });
        db.LoaiTuis.Add(new LoaiTui { maLoai = 1, tenLoai = "Test" });
        for (var i = 1; i <= 5; i++) db.TuiXachs.Add(new TuiXach { maTui = i, tenTui = $"Bag {i}", maLoai = 1, maThuongHieu = 1, donGia = 100, soLuong = i == 5 ? 0 : 1, KhuyenMai = campaigns[i == 5 ? 0 : i - 1] });
        await db.SaveChangesAsync();
        Assert.Equal(1, db.TuiXachs.Single(x => x.maTui == 1).maKM);
        Assert.Equal(new DateTime(2026, 12, 4), db.KhuyenMais.Single(x => x.maKM == 1).ngayBatDau);
        Assert.True(db.TuiXachs.Any(x => x.maKM == 1 && x.soLuong > 0));
        var service = new CatalogService(db, new ProductPricingService(), new Clock(new(2026, 12, 3, 17, 0, 0, TimeSpan.Zero)));
        var result = await service.GetFlashSaleAsync(null);
        Assert.Equal(new[] { 1, 2 }, result.Campaigns.Select(x => x.maKM).Order());
        Assert.Equal(1, Assert.Single(result.Products).MaTui);
        Assert.Empty((await service.GetFlashSaleAsync(999)).Products);
    }

    [Fact]
    public void Calendar_PrioritizesCampaignBeyondSixthEvent()
    {
        var today = new DateOnly(2026, 12, 1);
        var holidays = Enumerable.Range(1, 7).Select(i => new VietnamHoliday(today.AddDays(i), $"Lễ {i}"));
        var campaign = new KhuyenMai { maKM = 7, tenKM = "Lễ 7", trangThai = true, ngayBatDau = today.AddDays(7).ToDateTime(TimeOnly.MinValue), ngayKetThuc = today.AddDays(7).ToDateTime(TimeOnly.MinValue), phanTramGiam = 20 };
        Assert.Contains(SaleCalendarService.Build(today, holidays, [campaign]), x => x.Date == "2026-12-08" && x.DiscountPercent == 20);
    }

    [Fact]
    public void Banner_AcceptsUtcAndLocalDateKinds()
    {
        var date = new DateTime(2026, 12, 4, 0, 0, 0, DateTimeKind.Utc);
        var campaign = new KhuyenMai { maKM = 1, tenKM = "Sale", trangThai = true, ngayBatDau = date, ngayKetThuc = date };
        Assert.True(PromotionBannerService.Select([campaign], date).IsActive);
        Assert.NotNull(PromotionBannerService.SelectHoliday([new VietnamHoliday(new(2026, 12, 4), "Lễ")], DateTime.SpecifyKind(date, DateTimeKind.Local)));
    }

    [Fact]
    public async Task HolidayReader_ReturnsSnapshotAndCommercialDatesWithoutDatabase()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        Assert.NotEmpty(await new VietnamHolidayService(cache).GetAsync(2026));
    }

    [Fact]
    public async Task FlashSale_IsEmptyBeforeVietnamMidnightAndWithoutData()
    {
        using var db = TestDbContextFactory.Create();
        var before = new CatalogService(db, new ProductPricingService(), new Clock(new(2026, 12, 3, 16, 59, 0, TimeSpan.Zero)));
        Assert.Empty((await before.GetFlashSaleAsync(null)).Campaigns);
        Assert.Empty((await before.GetFlashSaleAsync(null)).Products);
    }

    [Fact]
    public async Task CalendarGetAsync_IgnoresCampaignWithoutProductsOrCoupon()
    {
        using var db = TestDbContextFactory.Create();
        db.KhuyenMais.Add(new KhuyenMai { maKM = 1, tenKM = "Sale 12.12", trangThai = true,
            ngayBatDau = new(2026, 12, 12), ngayKetThuc = new(2026, 12, 12), phanTramGiam = 50 });
        await db.SaveChangesAsync();
        var holidays = Mock.Of<IVietnamHolidayService>(x => x.GetAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()) == Task.FromResult<IReadOnlyList<VietnamHoliday>>(Array.Empty<VietnamHoliday>()));
        var cards = await new SaleCalendarService(db, holidays, new Clock(new(2026, 12, 2, 17, 0, 0, TimeSpan.Zero))).GetAsync();
        Assert.Null(Assert.Single(cards, x => x.Date == "2026-12-12").DiscountPercent);
    }

    [Fact]
    public async Task BannerGetAsync_UsesActiveCampaign()
    {
        using var db = TestDbContextFactory.Create();
        db.KhuyenMais.Add(new KhuyenMai { maKM = 1, tenKM = "Sale", maGiamGia = "SALE",
            trangThai = true, ngayBatDau = new(2026, 12, 4), ngayKetThuc = new(2026, 12, 4), phanTramGiam = 20 });
        await db.SaveChangesAsync();
        var holidays = Mock.Of<IVietnamHolidayService>();
        var images = Mock.Of<IBannerImageService>(x => x.GetAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()) == Task.FromResult(new BannerImage(BannerImageService.FallbackUrl, null)));
        var banner = await new PromotionBannerService(db, new Clock(new(2026, 12, 3, 17, 0, 0, TimeSpan.Zero)), holidays, images).GetAsync();
        Assert.True(banner.IsActive);
        Assert.Equal("Sale", banner.Title);
    }
}
