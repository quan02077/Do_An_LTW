using DoAnLTW.Data;
using DoAnLTW.Models;
using Microsoft.EntityFrameworkCore;

namespace DoAnLTW.Services;

public record SaleCalendarCard(string Date, string Title, string Kind, int DaysUntil,
    decimal? DiscountPercent, string? CouponCode, string Url);

public interface ISaleCalendarService
{
    Task<IReadOnlyList<SaleCalendarCard>> GetAsync(CancellationToken ct = default);
}

public class SaleCalendarService(DbContext_TuiXach db, IVietnamHolidayService holidays, TimeProvider timeProvider) : ISaleCalendarService
{
    private static readonly TimeSpan VietnamOffset = TimeSpan.FromHours(7);

    public async Task<IReadOnlyList<SaleCalendarCard>> GetAsync(CancellationToken ct = default)
    {
        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().ToOffset(VietnamOffset).Date);
        var holidayDates = (await holidays.GetAsync(today.Year, ct)).AsEnumerable();
        if (today.AddDays(45).Year != today.Year)
            holidayDates = holidayDates.Concat(await holidays.GetAsync(today.Year + 1, ct));
        var campaigns = await db.KhuyenMais.AsNoTracking()
            .Where(x => x.trangThai && (x.TuiXachs.Any() || x.maGiamGia != null)
                && x.ngayKetThuc >= today.ToDateTime(TimeOnly.MinValue))
            .ToListAsync(ct);
        return Build(today, holidayDates, campaigns);
    }

    public static IReadOnlyList<SaleCalendarCard> Build(DateOnly today, IEnumerable<VietnamHoliday> holidays,
        IEnumerable<KhuyenMai> campaigns)
    {
        var events = new List<(DateOnly Date, string Name, string Kind)>();
        foreach (var holiday in holidays) events.Add((holiday.Date, holiday.Name, "Ngày lễ"));
        for (var monthOffset = 0; monthOffset <= 2; monthOffset++)
        {
            var first = new DateOnly(today.Year, today.Month, 1).AddMonths(monthOffset);
            events.Add((new DateOnly(first.Year, first.Month, first.Month), $"Sale {first.Month}.{first.Month}", "Ngày đôi"));
            events.Add((new DateOnly(first.Year, first.Month, 15), "Sale ngày lương 15", "Ngày lương"));
            events.Add((new DateOnly(first.Year, first.Month, 25), "Sale ngày lương 25", "Ngày lương"));
            if (first.Month == 12) events.Add((new DateOnly(first.Year, 12, 25), "Giáng sinh", "Sự kiện mua sắm"));
            if (first.Month == 11)
            {
                var last = new DateOnly(first.Year, 11, 30);
                var daysBack = ((int)last.DayOfWeek - (int)DayOfWeek.Friday + 7) % 7;
                events.Add((last.AddDays(-daysBack), "Black Friday", "Sự kiện mua sắm"));
            }
        }

        var available = campaigns.Where(x => x.trangThai).ToList();
        return events.Where(x => x.Date >= today && x.Date <= today.AddDays(45))
            .GroupBy(x => x.Date)
            .OrderBy(x => x.Key)
            .Select(group =>
            {
                var names = group.Select(x => x.Name).Distinct().ToArray();
                var campaign = available.Where(x => DateOnly.FromDateTime(x.ngayBatDau) <= group.Key
                        && DateOnly.FromDateTime(x.ngayKetThuc) >= group.Key
                        && names.Any(name => x.tenKM.Contains(name, StringComparison.OrdinalIgnoreCase)))
                    .OrderByDescending(x => x.phanTramGiam).FirstOrDefault();
                return new SaleCalendarCard(group.Key.ToString("yyyy-MM-dd"), string.Join(" · ", names),
                    string.Join(" / ", group.Select(x => x.Kind).Distinct()), group.Key.DayNumber - today.DayNumber,
                    campaign?.phanTramGiam, campaign?.maGiamGia,
                    campaign == null || campaign.maGiamGia != null ? "/Catalog" : $"/FlashSale?kmId={campaign.maKM}");
            // Quy tắc chọn 6 thẻ: ưu tiên ngày có ưu đãi trước, rồi theo ngày gần nhất; kết quả hiển thị lại theo thứ tự ngày.
            }).OrderByDescending(x => x.DiscountPercent.HasValue).ThenBy(x => x.Date)
            .Take(6).OrderBy(x => x.Date).ToArray();
    }
}
