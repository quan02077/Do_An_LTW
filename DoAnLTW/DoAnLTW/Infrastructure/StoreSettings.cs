using System.ComponentModel.DataAnnotations;

namespace DoAnLTW.Infrastructure;

public sealed class StoreSettings
{
    public const string SectionName = "StoreSettings";
    public string StoreName { get; set; } = "Basau Bags";
    public string Hotline { get; set; } = "(028) 3816 3318";
    [EmailAddress] public string Email { get; set; } = "support@basaubags.vn";
    public string Address { get; set; } = "140 Lê Trọng Tấn, P. Tây Thạnh, Q. Tân Phú, TP. Hồ Chí Minh";
    public string OpeningHours { get; set; } = "08:00 – 21:30 (Thứ 2 – Chủ Nhật)";
    [Range(typeof(decimal), "0", "999999999")] public decimal GiftWrapFee { get; set; } = 20000m;
    [Range(0, 1000)] public int LowStockThreshold { get; set; } = 5;
    [Range(1, 120)] public int WarrantyMonths { get; set; } = 12;
    public StoreAnnouncement Announcement { get; set; } = new();
}

public sealed class StoreAnnouncement
{
    public bool Enabled { get; set; } = true;
    public string Text { get; set; } = "Miễn phí vận chuyển cho mọi đơn hàng — Hỗ trợ gói quà & viết thiệp theo yêu cầu";
    [RegularExpression("^(/.*)?$")] public string Link { get; set; } = "/Catalog";
}
