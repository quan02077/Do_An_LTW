using System.Globalization;

namespace DoAnLTW.Services;

/// <summary>Ngày mua sắm và ngày kỷ niệm tính tại chỗ, độc lập với dữ liệu Tallyfy.</summary>
public static class CommercialHolidays
{
    private static readonly (int Month, int Day, string Name)[] FixedDates =
    [
        (2, 3, "Ngày Thành lập Đảng Cộng sản Việt Nam"),
        (2, 14, "Valentine"),
        (2, 27, "Ngày Thầy thuốc Việt Nam"),
        (3, 8, "Ngày Quốc tế Phụ nữ"),
        (3, 14, "Valentine Trắng"),
        (6, 1, "Ngày Quốc tế Thiếu nhi"),
        (6, 6, "Siêu sale 6/6"),
        (6, 21, "Ngày Báo chí Cách mạng Việt Nam"),
        (6, 28, "Ngày Gia đình Việt Nam"),
        (7, 27, "Ngày Thương binh Liệt sĩ"),
        (9, 9, "Siêu sale 9/9"),
        (10, 10, "Siêu sale 10/10"),
        (10, 20, "Ngày Phụ nữ Việt Nam"),
        (10, 31, "Halloween"),
        (11, 11, "Ngày Độc thân 11/11"),
        (11, 20, "Ngày Nhà giáo Việt Nam"),
        (12, 12, "Siêu sale 12/12"),
        (12, 22, "Ngày Quân đội Nhân dân Việt Nam"),
        (12, 25, "Giáng sinh")
    ];

    private static readonly (int Month, int Day, string Name)[] LunarDates =
    [
        (1, 15, "Rằm tháng Giêng"),
        (3, 3, "Lễ Hàn thực"),
        (5, 5, "Lễ Đoan Ngọ"),
        (7, 15, "Lễ Vu Lan"),
        (8, 15, "Rằm Trung thu")
    ];

    public static IReadOnlyList<VietnamHoliday> ForYear(int year)
    {
        if (year is < VietnamHolidayService.MinYear or > VietnamHolidayService.MaxYear) return [];

        var holidays = FixedDates.Select(x => new VietnamHoliday(new DateOnly(year, x.Month, x.Day), x.Name)).ToList();
        var lunar = new ChineseLunisolarCalendar();
        var leapMonth = lunar.GetLeapMonth(year);
        foreach (var (month, day, name) in LunarDates)
        {
            var calendarMonth = leapMonth > 0 && leapMonth <= month ? month + 1 : month;
            holidays.Add(new VietnamHoliday(DateOnly.FromDateTime(lunar.ToDateTime(year, calendarMonth, day, 0, 0, 0, 0)), name));
        }

        static DateOnly NthSunday(int year, int month, int ordinal)
        {
            var first = new DateOnly(year, month, 1);
            return first.AddDays(((int)DayOfWeek.Sunday - (int)first.DayOfWeek + 7) % 7 + 7 * (ordinal - 1));
        }
        holidays.Add(new VietnamHoliday(NthSunday(year, 5, 2), "Ngày của Mẹ"));
        holidays.Add(new VietnamHoliday(NthSunday(year, 6, 3), "Ngày của Cha"));

        var thanksgiving = new DateOnly(year, 11, 1);
        while (thanksgiving.DayOfWeek != DayOfWeek.Thursday) thanksgiving = thanksgiving.AddDays(1);
        thanksgiving = thanksgiving.AddDays(21);
        holidays.Add(new VietnamHoliday(thanksgiving, "Thanksgiving"));
        holidays.Add(new VietnamHoliday(thanksgiving.AddDays(1), "Black Friday"));
        return holidays;
    }
}
