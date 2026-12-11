using DoAnLTW.Data;
using DoAnLTW.Models;
using Microsoft.EntityFrameworkCore;

namespace DoAnLTW.Services;

public record PromotionBanner(string Title, string Description, string Label, string CallToAction,
    string Url, DateTimeOffset? CountdownUntil, int? CampaignId, bool IsActive,
    string ImageUrl = BannerImageService.FallbackUrl, string? ImageCreditUrl = null)
{
    public bool ShowBackgroundImage => ImageUrl.StartsWith("/api/banner-images/", StringComparison.Ordinal)
        || ImageCreditUrl != null || Label.StartsWith("Ngày lễ", StringComparison.Ordinal);
}

public interface IPromotionBannerService
{
    Task<PromotionBanner> GetAsync(CancellationToken ct = default);
}

public class PromotionBannerService(DbContext_TuiXach db, TimeProvider timeProvider, IVietnamHolidayService holidays,
    IBannerImageService images) : IPromotionBannerService
{
    private static readonly TimeSpan VietnamOffset = TimeSpan.FromHours(7);

    public async Task<PromotionBanner> GetAsync(CancellationToken ct = default)
    {
        var today = timeProvider.GetUtcNow().ToOffset(VietnamOffset).Date;
        var campaigns = await db.KhuyenMais.AsNoTracking()
            .Where(x => x.trangThai && (x.TuiXachs.Any() || x.maGiamGia != null) && x.ngayKetThuc >= today)
            .ToListAsync(ct);
        var campaignBanner = Select(campaigns, today);
        PromotionBanner banner;
        if (campaignBanner.IsActive || (campaignBanner.CountdownUntil.HasValue
            && campaignBanner.CountdownUntil.Value.Date <= today.AddDays(14))) banner = campaignBanner;
        else
        {
            var dates = (await holidays.GetAsync(today.Year, ct)).AsEnumerable();
            if (today.Month == 12) dates = dates.Concat(await holidays.GetAsync(today.Year + 1, ct));
            banner = SelectHoliday(dates, today) ?? campaignBanner;
        }

        var image = await images.GetAsync(banner.Title, ct);
        return banner with { ImageUrl = image.Url, ImageCreditUrl = image.CreditUrl };
    }

    public static PromotionBanner? SelectHoliday(IEnumerable<VietnamHoliday> holidays, DateTime today)
    {
        var date = DateOnly.FromDateTime(today);
        var holiday = holidays.Where(x => x.Date >= date && x.Date <= date.AddDays(14))
            .OrderBy(x => x.Date).FirstOrDefault();
        if (holiday == null) return null;
        var active = holiday.Date == date;
        return new PromotionBanner(holiday.Name.ToUpperInvariant(),
            active ? "Khám phá bộ sưu tập túi xách cho dịp lễ. Xem các ưu đãi đang có tại cửa hàng."
                : $"Ngày {holiday.Date:dd/MM/yyyy} sắp đến. Khám phá túi xách cho dịp lễ và theo dõi ưu đãi mới.",
            active ? "Ngày lễ hôm nay" : "Ngày lễ sắp tới", "Khám phá sản phẩm", "/Catalog",
            active ? new DateTimeOffset(DateTime.SpecifyKind(today.Date.AddDays(1), DateTimeKind.Unspecified), VietnamOffset)
                : new DateTimeOffset(holiday.Date.ToDateTime(TimeOnly.MinValue), VietnamOffset), null, active);
    }

    public static PromotionBanner Select(IEnumerable<KhuyenMai> campaigns, DateTime today)
    {
        var eligible = campaigns.Where(x => x.trangThai && x.ngayKetThuc.Date >= today.Date).ToList();
        var active = eligible.Where(x => x.ngayBatDau.Date <= today.Date)
            .OrderByDescending(x => x.phanTramGiam).ThenBy(x => x.ngayKetThuc).FirstOrDefault();
        if (active != null)
        {
            return new PromotionBanner(active.tenKM,
                active.maGiamGia != null ? $"Dùng mã {active.maGiamGia} giảm {active.phanTramGiam:0}% cho đơn hàng đủ điều kiện."
                    : $"Túi xách và balo trong chương trình giảm đến {active.phanTramGiam:0}%.",
                "Đang diễn ra", active.maGiamGia != null ? "Mua sắm ngay" : "Xem ưu đãi",
                active.maGiamGia != null ? "/Catalog" : $"/FlashSale?kmId={active.maKM}",
                new DateTimeOffset(DateTime.SpecifyKind(active.ngayKetThuc.Date.AddDays(1), DateTimeKind.Unspecified), VietnamOffset), active.maKM, true);
        }

        var upcoming = eligible.OrderBy(x => x.ngayBatDau).FirstOrDefault();
        if (upcoming != null)
        {
            return new PromotionBanner(upcoming.tenKM,
                upcoming.maGiamGia != null ? $"Sắp mở mã {upcoming.maGiamGia} giảm {upcoming.phanTramGiam:0}% cho đơn hàng đủ điều kiện."
                    : $"Sắp bắt đầu ưu đãi đến {upcoming.phanTramGiam:0}% cho các sản phẩm được chọn.",
                "Sắp diễn ra", "Xem chiến dịch", $"/FlashSale?kmId={upcoming.maKM}",
                new DateTimeOffset(DateTime.SpecifyKind(upcoming.ngayBatDau.Date, DateTimeKind.Unspecified), VietnamOffset), upcoming.maKM, false);
        }

        return new PromotionBanner("KHÁM PHÁ ƯU ĐÃI TÚI XÁCH",
            "Xem các chiến dịch mới và chọn mẫu túi phù hợp với bạn.",
            "Khám phá", "Xem sản phẩm", "/Catalog", null, null, false);
    }
}
