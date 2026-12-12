using DoAnLTW.Models;
using DoAnLTW.Services;
using DoAnLTW.Tests.TestHelpers;
using Microsoft.Extensions.Caching.Memory;

namespace DoAnLTW.Tests.Services;

public class CommercialHolidaysTests
{
    [Theory]
    [InlineData(2026, "2026-11-26", "2026-11-27", "2026-09-25")]
    [InlineData(2027, "2027-11-25", "2027-11-26", "2027-09-15")]
    [InlineData(2028, "2028-11-23", "2028-11-24", "2028-10-03")]
    [InlineData(2029, "2029-11-22", "2029-11-23", "2029-09-22")]
    [InlineData(2030, "2030-11-28", "2030-11-29", "2030-09-12")]
    public void MovingDates_AreCorrect(int year, string thanksgiving, string blackFriday, string midAutumn)
    {
        var holidays = CommercialHolidays.ForYear(year);
        Assert.Equal(DateOnly.Parse(thanksgiving), Assert.Single(holidays, x => x.Name == "Thanksgiving").Date);
        Assert.Equal(DateOnly.Parse(blackFriday), Assert.Single(holidays, x => x.Name == "Black Friday").Date);
        Assert.Equal(DateOnly.Parse(midAutumn), Assert.Single(holidays, x => x.Name == "Rằm Trung thu").Date);
        Assert.Equal(9, holidays.Count);
    }

    [Theory]
    [InlineData("Valentine", "valentine")]
    [InlineData("Ngày Quốc tế Phụ nữ", "8-3")]
    [InlineData("Ngày Phụ nữ Việt Nam", "20-10")]
    [InlineData("Ngày Nhà giáo Việt Nam", "20-11")]
    [InlineData("Giáng sinh", "giang-sinh")]
    [InlineData("Halloween", "halloween")]
    [InlineData("Thanksgiving", "thanksgiving")]
    [InlineData("Black Friday", "black-friday")]
    [InlineData("Rằm Trung thu", "trung-thu")]
    public void Names_SelectTheirPreparedImage(string name, string key) =>
        Assert.Equal(key, BannerImageService.KeyFor(name));

    [Fact]
    public async Task Reader_DoesNotDuplicateMatchingDateAndImageKey()
    {
        using var db = TestDbContextFactory.Create();
        db.NgayLes.Add(new NgayLe { Ngay = new DateOnly(2026, 12, 25), Nam = 2026,
            Ten = "Noel", NguonDuLieu = "Tallyfy", CapNhatLuc = DateTime.UtcNow });
        await db.SaveChangesAsync();
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var holidays = await new VietnamHolidayService(db, cache).GetAsync(2026);
        Assert.Equal(9, holidays.Count);
        Assert.Single(holidays, x => x.Date == new DateOnly(2026, 12, 25) && BannerImageService.KeyFor(x.Name) == "giang-sinh");
        Assert.True(holidays.SequenceEqual(holidays.OrderBy(x => x.Date).ThenBy(x => x.Name, StringComparer.Ordinal)));
    }

    [Theory]
    [InlineData(2026, 12, 12, "GIÁNG SINH")]
    [InlineData(2026, 11, 20, "NGÀY NHÀ GIÁO VIỆT NAM")]
    public async Task HolidayBanner_SelectsCommercialDate(int year, int month, int day, string expected)
    {
        using var db = TestDbContextFactory.Create();
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var holidays = await new VietnamHolidayService(db, cache).GetAsync(year);
        Assert.Equal(expected, PromotionBannerService.SelectHoliday(holidays, new DateTime(year, month, day))!.Title);
    }
}
