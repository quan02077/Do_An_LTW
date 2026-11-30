using DoAnLTW.Data;
using DoAnLTW.Models;
using Microsoft.EntityFrameworkCore;

namespace DoAnLTW.Services;

public record PromotionBanner(string Title, string Description, string Label, string CallToAction,
    string Url, DateTimeOffset? CountdownUntil, int? CampaignId, bool IsActive);

public interface IPromotionBannerService
{
    Task<PromotionBanner> GetAsync(CancellationToken ct = default);
}

public class PromotionBannerService(DbContext_TuiXach db, TimeProvider timeProvider) : IPromotionBannerService
{
    private static readonly TimeSpan VietnamOffset = TimeSpan.FromHours(7);

    public async Task<PromotionBanner> GetAsync(CancellationToken ct = default)
    {
        var today = timeProvider.GetUtcNow().ToOffset(VietnamOffset).Date;
        var campaigns = await db.KhuyenMais.AsNoTracking()
            .Where(x => x.trangThai && (x.TuiXachs.Any() || x.maGiamGia != null) && x.ngayKetThuc >= today)
            .ToListAsync(ct);
        return Select(campaigns, today);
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
                new DateTimeOffset(active.ngayKetThuc.Date.AddDays(1), VietnamOffset), active.maKM, true);
        }

        var upcoming = eligible.OrderBy(x => x.ngayBatDau).FirstOrDefault();
        if (upcoming != null)
        {
            return new PromotionBanner(upcoming.tenKM,
                upcoming.maGiamGia != null ? $"Sắp mở mã {upcoming.maGiamGia} giảm {upcoming.phanTramGiam:0}% cho đơn hàng đủ điều kiện."
                    : $"Sắp bắt đầu ưu đãi đến {upcoming.phanTramGiam:0}% cho các sản phẩm được chọn.",
                "Sắp diễn ra", "Xem chiến dịch", $"/FlashSale?kmId={upcoming.maKM}",
                new DateTimeOffset(upcoming.ngayBatDau.Date, VietnamOffset), upcoming.maKM, false);
        }

        return new PromotionBanner("KHÁM PHÁ ƯU ĐÃI TÚI XÁCH",
            "Xem các chiến dịch mới và chọn mẫu túi phù hợp với bạn.",
            "Khám phá", "Xem sản phẩm", "/Catalog", null, null, false);
    }
}
