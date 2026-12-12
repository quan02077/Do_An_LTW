using DoAnLTW.Services;

namespace DoAnLTW.ViewModels;

public record FlashSaleBannerViewModel(
    PromotionBanner Banner,
    string? ModelUrl,
    string PosterUrl,
    IReadOnlyList<string> FrameUrls);
