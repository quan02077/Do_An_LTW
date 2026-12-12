using System.Globalization;

namespace DoAnLTW.Services;

/// <summary>Ngày mua sắm và ngày kỷ niệm tính tại chỗ, độc lập với dữ liệu Tallyfy.</summary>
public static class CommercialHolidays
{
    public static IReadOnlyList<VietnamHoliday> ForYear(int year)
    {
        if (year is < VietnamHolidayService.MinYear or > VietnamHolidayService.MaxYear) return [];

        var thanksgiving = new DateOnly(year, 11, 1);
        while (thanksgiving.DayOfWeek != DayOfWeek.Thursday) thanksgiving = thanksgiving.AddDays(1);
        thanksgiving = thanksgiving.AddDays(21);

        var lunar = new ChineseLunisolarCalendar();
        var lunarMonth = 8;
        var leapMonth = lunar.GetLeapMonth(year);
        if (leapMonth > 0 && leapMonth <= lunarMonth) lunarMonth++;
        var midAutumn = DateOnly.FromDateTime(lunar.ToDateTime(year, lunarMonth, 15, 0, 0, 0, 0));

        return
        [
            new(new DateOnly(year, 2, 14), "Valentine"),
            new(new DateOnly(year, 3, 8), "Ngày Quốc tế Phụ nữ"),
            new(midAutumn, "Rằm Trung thu"),
            new(new DateOnly(year, 10, 20), "Ngày Phụ nữ Việt Nam"),
            new(new DateOnly(year, 10, 31), "Halloween"),
            new(new DateOnly(year, 11, 20), "Ngày Nhà giáo Việt Nam"),
            new(thanksgiving, "Thanksgiving"),
            new(thanksgiving.AddDays(1), "Black Friday"),
            new(new DateOnly(year, 12, 25), "Giáng sinh")
        ];
    }
}
