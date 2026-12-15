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
    [RegularExpression("^[A-Z0-9]{2,12}$")] public string BankId { get; set; } = "970407";
    [RegularExpression("^[0-9]{6,20}$")] public string AccountNo { get; set; } = "0123456789";
    public string AccountName { get; set; } = "NGUYEN VAN A";
    public StoreAnnouncement Announcement { get; set; } = new();
}

public sealed class StoreAnnouncement
{
    public bool Enabled { get; set; } = true;
    public string Text { get; set; } = "Hỗ trợ gói quà & viết thiệp theo yêu cầu";
    [RegularExpression("^(/.*)?$")] public string Link { get; set; } = "/Catalog";
}
