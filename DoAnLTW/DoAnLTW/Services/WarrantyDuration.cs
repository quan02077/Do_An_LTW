using DoAnLTW.Constants;

namespace DoAnLTW.Services;

public sealed record WarrantyCoverage(DateTime Expires, bool Active, int Months, int Days, string RemainingText);

public static class WarrantyDuration
{
    public static WarrantyCoverage? Calculate(DateTime ordered, int warrantyMonths, string orderStatus, TimeProvider? timeProvider = null) =>
        Calculate(ordered, warrantyMonths, orderStatus, VietnamTime.GetNow(timeProvider));

    public static WarrantyCoverage? Calculate(DateTime ordered, int warrantyMonths, string orderStatus, DateTime now)
    {
        if (orderStatus != OrderStatus.HoanTat)
        {
            return null;
        }

        var expires = ordered.AddMonths(warrantyMonths);
        var today = DateOnly.FromDateTime(now);
        var expiryDate = DateOnly.FromDateTime(expires);

        if (today == expiryDate)
        {
            return new WarrantyCoverage(expires, true, 0, 0, "Hết hạn hôm nay");
        }

        if (today < expiryDate)
        {
            var (months, days) = DiffMonthsAndDays(today, expiryDate);
            return new WarrantyCoverage(expires, true, months, days, $"Còn {FormatSpan(months, days)}");
        }

        var (expiredMonths, expiredDays) = DiffMonthsAndDays(expiryDate, today);
        return new WarrantyCoverage(expires, false, expiredMonths, expiredDays, $"Hết hạn {FormatSpan(expiredMonths, expiredDays)} trước");
    }

    public static (int Months, int Days) DiffMonthsAndDays(DateOnly start, DateOnly end)
    {
        if (end <= start)
        {
            return (0, 0);
        }

        var months = (end.Year - start.Year) * 12 + (end.Month - start.Month);
        var anchor = start.AddMonths(months);
        if (anchor > end)
        {
            months--;
            anchor = start.AddMonths(months);
        }

        return (months, end.DayNumber - anchor.DayNumber);
    }

    private static string FormatSpan(int months, int days) => (months, days) switch
    {
        (> 0, > 0) => $"{months} tháng {days} ngày",
        (> 0, 0) => $"{months} tháng",
        _ => $"{days} ngày"
    };
}
