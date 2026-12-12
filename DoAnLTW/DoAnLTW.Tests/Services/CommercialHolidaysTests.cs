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
        Assert.Equal(28, holidays.Count);
    }

    [Theory]
    [InlineData(2026, "2026-05-10", "2026-06-21", "2026-03-03", "2026-04-19", "2026-06-19", "2026-08-27")]
    [InlineData(2027, "2027-05-09", "2027-06-20", "2027-02-20", "2027-04-09", "2027-06-09", "2027-08-16")]
    [InlineData(2028, "2028-05-14", "2028-06-18", "2028-02-09", "2028-03-28", "2028-05-28", "2028-09-03")]
    [InlineData(2029, "2029-05-13", "2029-06-17", "2029-02-27", "2029-04-16", "2029-06-16", "2029-08-24")]
    [InlineData(2030, "2030-05-12", "2030-06-16", "2030-02-17", "2030-04-05", "2030-06-05", "2030-08-13")]
    public void NewMovingDates_AreCorrect(int year, string mother, string father, string firstFullMoon,
        string coldFood, string dragonBoat, string vuLan)
    {
        var holidays = CommercialHolidays.ForYear(year);
        foreach (var (name, date) in new[]
        {
            ("Ngày của Mẹ", mother), ("Ngày của Cha", father), ("Rằm tháng Giêng", firstFullMoon),
            ("Lễ Hàn thực", coldFood), ("Lễ Đoan Ngọ", dragonBoat), ("Lễ Vu Lan", vuLan)
        })
            Assert.Equal(DateOnly.Parse(date), Assert.Single(holidays, x => x.Name == name).Date);
        Assert.Equal(holidays.Count, holidays.Select(x => (x.Date, x.Name)).Distinct().Count());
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
    [InlineData("Ngày của Mẹ", "me")]
    [InlineData("Ngày của Cha", "cha")]
    [InlineData("Ngày Quốc tế Thiếu nhi", "thieu-nhi")]
    [InlineData("Ngày Gia đình Việt Nam", "gia-dinh")]
    [InlineData("Siêu sale 6/6", "mua-sam-online")]
    [InlineData("Siêu sale 9/9", "mua-sam-online")]
    [InlineData("Siêu sale 10/10", "mua-sam-online")]
    [InlineData("Siêu sale 12/12", "mua-sam-online")]
    [InlineData("Ngày Độc thân 11/11", "doc-than")]
    [InlineData("Valentine Trắng", "valentine-trang")]
    [InlineData("Ngày Thầy thuốc Việt Nam", "thay-thuoc")]
    [InlineData("Ngày Thành lập Đảng Cộng sản Việt Nam", "tri-an")]
    [InlineData("Ngày Báo chí Cách mạng Việt Nam", "tri-an")]
    [InlineData("Ngày Thương binh Liệt sĩ", "tri-an")]
    [InlineData("Ngày Quân đội Nhân dân Việt Nam", "tri-an")]
    [InlineData("Rằm tháng Giêng", "ram-thang-gieng")]
    [InlineData("Lễ Hàn thực", "han-thuc")]
    [InlineData("Lễ Đoan Ngọ", "doan-ngo")]
    [InlineData("Lễ Vu Lan", "vu-lan")]
    [InlineData("Tết Dương lịch", "duong-lich")]
    [InlineData("Tết Nguyên Đán", "tet")]
    [InlineData("Giỗ Tổ Hùng Vương", "hung-vuong")]
    [InlineData("Ngày Giải phóng miền Nam", "30-4")]
    [InlineData("Ngày Quốc tế Lao động", "1-5")]
    [InlineData("Quốc khánh", "quoc-khanh")]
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
        Assert.Equal(28, holidays.Count);
        Assert.Single(holidays, x => x.Date == new DateOnly(2026, 12, 25) && BannerImageService.KeyFor(x.Name) == "giang-sinh");
        Assert.True(holidays.SequenceEqual(holidays.OrderBy(x => x.Date).ThenBy(x => x.Name, StringComparer.Ordinal)));
    }

    [Theory]
    [InlineData(2026, 12, 12, "SIÊU SALE 12/12")]
    [InlineData(2026, 11, 20, "NGÀY NHÀ GIÁO VIỆT NAM")]
    public async Task HolidayBanner_SelectsCommercialDate(int year, int month, int day, string expected)
    {
        using var db = TestDbContextFactory.Create();
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var holidays = await new VietnamHolidayService(db, cache).GetAsync(year);
        Assert.Equal(expected, PromotionBannerService.SelectHoliday(holidays, new DateTime(year, month, day))!.Title);
    }
}
