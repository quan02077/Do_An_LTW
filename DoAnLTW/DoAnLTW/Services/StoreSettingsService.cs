using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text.RegularExpressions;
using DoAnLTW.Constants;
using DoAnLTW.Data;
using DoAnLTW.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace DoAnLTW.Services;

public static class StoreSettingKeys
{
    public const string Hotline = "shop.hotline";
    public const string Address = "shop.address";
    public const string OpeningHours = "shop.opening_hours";
    public const string Email = "shop.email";
    public const string BankId = "bank.id";
    public const string BankAccountNo = "bank.account_no";
    public const string BankAccountName = "bank.account_name";
    public const string GiftWrapFee = "gift.wrap_fee";
    public const string FreeShippingThreshold = "shipping.free_threshold";
    public const string LowStockThreshold = "inventory.low_stock_threshold";
    public const string WarrantyMonths = "warranty.months";
    public const string AnnouncementEnabled = "announcement.enabled";
    public const string AnnouncementText = "announcement.text";
    public const string AnnouncementLink = "announcement.link";

    public const string DefaultAddress = "140 Lê Trọng Tấn, P. Tây Thạnh, Q. Tân Phú, TP. Hồ Chí Minh";
    public const string DefaultOpeningHours = "08:00 – 21:30 (Thứ 2 – Chủ Nhật)";
    public const string DefaultEmail = "support@basaubags.vn";
    public const decimal DefaultGiftWrapFee = 20000m;
    public const decimal DefaultFreeShippingThreshold = 500000m;
    public const string DefaultAnnouncementText = "Miễn phí vận chuyển cho đơn từ 500.000đ — Hỗ trợ gói quà & viết thiệp theo yêu cầu";
    public const string DefaultAnnouncementLink = "/Catalog";

    private static readonly string[] ForbiddenSecretTokens = ["secret", "password", "apikey", "api_key", "token", "privatekey"];

    public static bool IsSecretKey(string? key) =>
        !string.IsNullOrWhiteSpace(key) &&
        ForbiddenSecretTokens.Any(t => key.Contains(t, StringComparison.OrdinalIgnoreCase));
}

public sealed record StoreSettingsSnapshot(
    string Hotline,
    string Address,
    string OpeningHours,
    string Email,
    string BankId,
    string BankAccountNo,
    string BankAccountName,
    decimal GiftWrapFee,
    decimal FreeShippingThreshold,
    bool AnnouncementEnabled,
    string AnnouncementText,
    string AnnouncementLink,
    int LowStockThreshold = 5,
    int WarrantyMonths = 12)
{
    public bool HasBankInfo =>
        VietQrPayloadBuilder.ResolveBankBin(BankId) is not null &&
        !string.IsNullOrWhiteSpace(BankAccountNo) &&
        !string.IsNullOrWhiteSpace(BankAccountName);
}

public sealed class StoreSettingsEditViewModel
{
    [Required(ErrorMessage = "Vui lòng nhập số hotline.")]
    [StringLength(60, ErrorMessage = "Hotline tối đa 60 ký tự.")]
    public string Hotline { get; set; } = ShopInfo.Hotline;

    [Required(ErrorMessage = "Vui lòng nhập địa chỉ cửa hàng.")]
    [StringLength(300, ErrorMessage = "Địa chỉ tối đa 300 ký tự.")]
    public string Address { get; set; } = StoreSettingKeys.DefaultAddress;

    [Required(ErrorMessage = "Vui lòng nhập giờ mở cửa.")]
    [StringLength(150, ErrorMessage = "Giờ mở cửa tối đa 150 ký tự.")]
    public string OpeningHours { get; set; } = StoreSettingKeys.DefaultOpeningHours;

    [StringLength(120, ErrorMessage = "Email tối đa 120 ký tự.")]
    [EmailAddress(ErrorMessage = "Email liên hệ không hợp lệ.")]
    public string Email { get; set; } = StoreSettingKeys.DefaultEmail;

    [StringLength(30, ErrorMessage = "Mã ngân hàng tối đa 30 ký tự.")]
    public string BankId { get; set; } = string.Empty;

    [StringLength(32, ErrorMessage = "Số tài khoản tối đa 32 ký tự.")]
    public string BankAccountNo { get; set; } = string.Empty;

    [StringLength(120, ErrorMessage = "Tên chủ tài khoản tối đa 120 ký tự.")]
    public string BankAccountName { get; set; } = string.Empty;

    [Range(typeof(decimal), "0", "10000000", ErrorMessage = "Phí gói quà phải từ 0 đến 10.000.000đ.")]
    public decimal GiftWrapFee { get; set; } = StoreSettingKeys.DefaultGiftWrapFee;

    [Range(typeof(decimal), "0", "100000000", ErrorMessage = "Ngưỡng miễn phí vận chuyển phải từ 0 đến 100.000.000đ.")]
    public decimal FreeShippingThreshold { get; set; } = StoreSettingKeys.DefaultFreeShippingThreshold;

    [Range(1, 1000, ErrorMessage = "Ngưỡng tồn thấp phải từ 1 đến 1.000.")]
    public int LowStockThreshold { get; set; } = 5;

    [Range(1, 120, ErrorMessage = "Thời hạn bảo hành phải từ 1 đến 120 tháng.")]
    public int WarrantyMonths { get; set; } = 12;

    public bool AnnouncementEnabled { get; set; } = true;

    [StringLength(250, ErrorMessage = "Nội dung thông báo tối đa 250 ký tự.")]
    public string AnnouncementText { get; set; } = StoreSettingKeys.DefaultAnnouncementText;

    [StringLength(200, ErrorMessage = "Liên kết thông báo tối đa 200 ký tự.")]
    public string AnnouncementLink { get; set; } = StoreSettingKeys.DefaultAnnouncementLink;

    public static StoreSettingsEditViewModel FromSnapshot(StoreSettingsSnapshot s) => new()
    {
        Hotline = s.Hotline,
        Address = s.Address,
        OpeningHours = s.OpeningHours,
        Email = s.Email,
        BankId = s.BankId,
        BankAccountNo = s.BankAccountNo,
        BankAccountName = s.BankAccountName,
        GiftWrapFee = s.GiftWrapFee,
        FreeShippingThreshold = s.FreeShippingThreshold,
        LowStockThreshold = s.LowStockThreshold,
        WarrantyMonths = s.WarrantyMonths,
        AnnouncementEnabled = s.AnnouncementEnabled,
        AnnouncementText = s.AnnouncementText,
        AnnouncementLink = s.AnnouncementLink
    };
}

public sealed record StoreSettingAuditItem(
    int Id,
    string Khoa,
    string? GiaTriCu,
    string? GiaTriMoi,
    string NguoiSuaTen,
    DateTime SuaLuc);

public interface IStoreSettingsService
{
    Task<StoreSettingsSnapshot> GetAsync(CancellationToken ct = default);
    Task<StoreSettingsSnapshot> UpdateAsync(StoreSettingsEditViewModel input, int adminAccountId, string adminUsername, CancellationToken ct = default);
    Task<IReadOnlyList<StoreSettingAuditItem>> GetAuditLogsAsync(int take = 50, CancellationToken ct = default);
    void InvalidateCache();
}

public class StoreSettingsService(
    DbContext_TuiXach db,
    IMemoryCache cache,
    IConfiguration configuration,
    TimeProvider? timeProvider = null) : IStoreSettingsService
{
    private const string CacheKey = "basau:store-settings";
    private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(5);

    private static readonly (string Key, string Type, string Desc)[] Schema =
    [
        (StoreSettingKeys.Hotline, "string", "Số hotline cửa hàng"),
        (StoreSettingKeys.Address, "string", "Địa chỉ cửa hàng"),
        (StoreSettingKeys.OpeningHours, "string", "Giờ mở cửa"),
        (StoreSettingKeys.Email, "string", "Email hỗ trợ"),
        (StoreSettingKeys.BankId, "string", "Mã ngân hàng / BIN VietQR"),
        (StoreSettingKeys.BankAccountNo, "string", "Số tài khoản ngân hàng"),
        (StoreSettingKeys.BankAccountName, "string", "Tên chủ tài khoản ngân hàng"),
        (StoreSettingKeys.GiftWrapFee, "decimal", "Phí gói quà mặc định (VNĐ)"),
        (StoreSettingKeys.FreeShippingThreshold, "decimal", "Ngưỡng miễn phí vận chuyển (VNĐ)"),
        (StoreSettingKeys.LowStockThreshold, "int", "Ngưỡng cảnh báo tồn thấp"),
        (StoreSettingKeys.WarrantyMonths, "int", "Số tháng bảo hành túi xách"),
        (StoreSettingKeys.AnnouncementEnabled, "bool", "Bật/tắt thanh thông báo đầu trang"),
        (StoreSettingKeys.AnnouncementText, "string", "Nội dung thanh thông báo đầu trang"),
        (StoreSettingKeys.AnnouncementLink, "string", "Đường dẫn nội bộ của thanh thông báo")
    ];

    public async Task<StoreSettingsSnapshot> GetAsync(CancellationToken ct = default)
    {
        if (cache.TryGetValue(CacheKey, out StoreSettingsSnapshot? cached) && cached is not null)
            return cached;

        var rows = await db.CauHinhCuaHangs.AsNoTracking().ToDictionaryAsync(x => x.Khoa, x => x.GiaTri, StringComparer.OrdinalIgnoreCase, ct);
        var snapshot = BuildSnapshot(rows);
        cache.Set(CacheKey, snapshot, CacheTtl);
        return snapshot;
    }

    public async Task<StoreSettingsSnapshot> UpdateAsync(StoreSettingsEditViewModel input, int adminAccountId, string adminUsername, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(input);
        ValidateInput(input);

        var actorName = string.IsNullOrWhiteSpace(adminUsername) ? $"admin#{adminAccountId}" : adminUsername.Trim();
        var now = VietnamTime.GetNow(timeProvider);

        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [StoreSettingKeys.Hotline] = input.Hotline.Trim(),
            [StoreSettingKeys.Address] = input.Address.Trim(),
            [StoreSettingKeys.OpeningHours] = input.OpeningHours.Trim(),
            [StoreSettingKeys.Email] = (input.Email ?? string.Empty).Trim(),
            [StoreSettingKeys.BankId] = (input.BankId ?? string.Empty).Trim(),
            [StoreSettingKeys.BankAccountNo] = (input.BankAccountNo ?? string.Empty).Trim(),
            [StoreSettingKeys.BankAccountName] = (input.BankAccountName ?? string.Empty).Trim(),
            [StoreSettingKeys.GiftWrapFee] = decimal.Truncate(input.GiftWrapFee).ToString("0", CultureInfo.InvariantCulture),
            [StoreSettingKeys.FreeShippingThreshold] = decimal.Truncate(input.FreeShippingThreshold).ToString("0", CultureInfo.InvariantCulture),
            [StoreSettingKeys.LowStockThreshold] = input.LowStockThreshold.ToString(CultureInfo.InvariantCulture),
            [StoreSettingKeys.WarrantyMonths] = input.WarrantyMonths.ToString(CultureInfo.InvariantCulture),
            [StoreSettingKeys.AnnouncementEnabled] = input.AnnouncementEnabled ? "true" : "false",
            [StoreSettingKeys.AnnouncementText] = (input.AnnouncementText ?? string.Empty).Trim(),
            [StoreSettingKeys.AnnouncementLink] = (input.AnnouncementLink ?? string.Empty).Trim()
        };

        var snapshot = await ConcurrencyGuard.RunSerializableAsync(db, async () =>
        {
            await ConcurrencyGuard.AppLockAsync(db, "basau:store-settings", ct);
            var existing = await db.CauHinhCuaHangs.ToDictionaryAsync(x => x.Khoa, StringComparer.OrdinalIgnoreCase, ct);
            var oldEffective = BuildEffectiveMap(existing.ToDictionary(k => k.Key, v => v.Value.GiaTri, StringComparer.OrdinalIgnoreCase));

            foreach (var (key, type, desc) in Schema)
            {
                if (StoreSettingKeys.IsSecretKey(key))
                    throw new InvalidOperationException($"Không được lưu khóa bí mật '{key}' trong cấu hình cửa hàng.");

                var newVal = values[key];
                var oldVal = oldEffective[key];

                if (existing.TryGetValue(key, out var entity))
                {
                    if (!string.Equals(entity.GiaTri, newVal, StringComparison.Ordinal))
                    {
                        entity.GiaTri = newVal;
                        entity.KieuDuLieu = type;
                        entity.MoTa = desc;
                        entity.CapNhatLuc = now;
                        entity.CapNhatBoi = adminAccountId > 0 ? adminAccountId : null;
                        db.NhatKyCauHinhs.Add(new NhatKyCauHinh
                        {
                            Khoa = key,
                            GiaTriCu = oldVal,
                            GiaTriMoi = newVal,
                            NguoiSuaId = adminAccountId > 0 ? adminAccountId : null,
                            NguoiSuaTen = actorName,
                            SuaLuc = now
                        });
                    }
                }
                else
                {
                    db.CauHinhCuaHangs.Add(new CauHinhCuaHang
                    {
                        Khoa = key,
                        GiaTri = newVal,
                        KieuDuLieu = type,
                        MoTa = desc,
                        CapNhatLuc = now,
                        CapNhatBoi = adminAccountId > 0 ? adminAccountId : null
                    });
                    if (!string.Equals(oldVal, newVal, StringComparison.Ordinal))
                    {
                        db.NhatKyCauHinhs.Add(new NhatKyCauHinh
                        {
                            Khoa = key,
                            GiaTriCu = oldVal,
                            GiaTriMoi = newVal,
                            NguoiSuaId = adminAccountId > 0 ? adminAccountId : null,
                            NguoiSuaTen = actorName,
                            SuaLuc = now
                        });
                    }
                }
            }

            await db.SaveChangesAsync(ct);
            return BuildSnapshot(values);
        }, "Cấu hình đang được quản trị viên khác cập nhật. Vui lòng thử lại.", ct: ct);

        InvalidateCache();
        cache.Set(CacheKey, snapshot, CacheTtl);
        return snapshot;
    }

    public async Task<IReadOnlyList<StoreSettingAuditItem>> GetAuditLogsAsync(int take = 50, CancellationToken ct = default)
    {
        var limit = Math.Clamp(take, 1, 200);
        return await db.NhatKyCauHinhs.AsNoTracking()
            .OrderByDescending(x => x.SuaLuc)
            .ThenByDescending(x => x.Id)
            .Take(limit)
            .Select(x => new StoreSettingAuditItem(x.Id, x.Khoa, x.GiaTriCu, x.GiaTriMoi, x.NguoiSuaTen, x.SuaLuc))
            .ToListAsync(ct);
    }

    public void InvalidateCache() => cache.Remove(CacheKey);

    private static void ValidateInput(StoreSettingsEditViewModel input)
    {
        if (string.IsNullOrWhiteSpace(input.Hotline))
            throw new InvalidOperationException("Hotline không được để trống.");
        if (string.IsNullOrWhiteSpace(input.Address))
            throw new InvalidOperationException("Địa chỉ cửa hàng không được để trống.");
        if (string.IsNullOrWhiteSpace(input.OpeningHours))
            throw new InvalidOperationException("Giờ mở cửa không được để trống.");
        if (input.GiftWrapFee < 0 || input.GiftWrapFee > 10_000_000m)
            throw new InvalidOperationException("Phí gói quà phải từ 0 đến 10.000.000đ.");
        if (input.FreeShippingThreshold < 0 || input.FreeShippingThreshold > 100_000_000m)
            throw new InvalidOperationException("Ngưỡng miễn phí vận chuyển phải từ 0 đến 100.000.000đ.");
        // Thanh thông báo là văn bản tự do, nhưng khi nó công bố một ngưỡng ship
        // thì không được lưu con số khác với cấu hình tính phí thực tế.
        var announcement = input.AnnouncementText ?? string.Empty;
        var advertisedThreshold = Regex.Match(announcement,
            @"Miễn phí vận chuyển cho đơn từ\s+([\d.,]+)\s*đ",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        if (advertisedThreshold.Success &&
            decimal.TryParse(advertisedThreshold.Groups[1].Value.Replace(".", "").Replace(",", ""),
                NumberStyles.Integer, CultureInfo.InvariantCulture, out var advertisedAmount) &&
            advertisedAmount != decimal.Truncate(input.FreeShippingThreshold))
            throw new InvalidOperationException("Nội dung thông báo đang ghi ngưỡng miễn phí vận chuyển khác cấu hình. Vui lòng sửa cả hai giá trị cho khớp.");
        if (input.LowStockThreshold is < 1 or > 1000)
            throw new InvalidOperationException("Ngưỡng tồn thấp phải từ 1 đến 1.000.");
        if (input.WarrantyMonths is < 1 or > 120)
            throw new InvalidOperationException("Thời hạn bảo hành phải từ 1 đến 120 tháng.");

        var bankId = (input.BankId ?? string.Empty).Trim();
        var accountNo = (input.BankAccountNo ?? string.Empty).Trim();
        var accountName = (input.BankAccountName ?? string.Empty).Trim();
        var anyBank = !string.IsNullOrEmpty(bankId) || !string.IsNullOrEmpty(accountNo) || !string.IsNullOrEmpty(accountName);
        if (anyBank)
        {
            if (VietQrPayloadBuilder.ResolveBankBin(bankId) is null)
                throw new InvalidOperationException("Mã ngân hàng / BIN VietQR không hợp lệ (ví dụ: 970407, VCB, TCB, MB).");
            if (string.IsNullOrEmpty(accountNo) || accountNo.Length > 32 || !Regex.IsMatch(accountNo, @"^[A-Za-z0-9]+$"))
                throw new InvalidOperationException("Số tài khoản chỉ gồm chữ cái và chữ số (tối đa 32 ký tự).");
            if (string.IsNullOrEmpty(accountName))
                throw new InvalidOperationException("Vui lòng nhập tên chủ tài khoản ngân hàng.");
        }

        var link = (input.AnnouncementLink ?? string.Empty).Trim();
        if (!string.IsNullOrEmpty(link) && (!link.StartsWith('/') || link.StartsWith("//") || link.Contains('\\')))
            throw new InvalidOperationException("Đường dẫn thông báo phải là đường dẫn nội bộ bắt đầu bằng '/'.");
    }

    private StoreSettingsSnapshot BuildSnapshot(IReadOnlyDictionary<string, string> rows)
    {
        var map = BuildEffectiveMap(rows);
        var giftWrapFee = ParseDecimal(map[StoreSettingKeys.GiftWrapFee], StoreSettingKeys.DefaultGiftWrapFee);
        var freeThreshold = ParseDecimal(map[StoreSettingKeys.FreeShippingThreshold], StoreSettingKeys.DefaultFreeShippingThreshold);
        var enabled = !string.Equals(map[StoreSettingKeys.AnnouncementEnabled], "false", StringComparison.OrdinalIgnoreCase);

        return new StoreSettingsSnapshot(
            map[StoreSettingKeys.Hotline],
            map[StoreSettingKeys.Address],
            map[StoreSettingKeys.OpeningHours],
            map[StoreSettingKeys.Email],
            map[StoreSettingKeys.BankId],
            map[StoreSettingKeys.BankAccountNo],
            map[StoreSettingKeys.BankAccountName],
            giftWrapFee,
            freeThreshold,
            enabled,
            map[StoreSettingKeys.AnnouncementText],
            map[StoreSettingKeys.AnnouncementLink],
            int.TryParse(map[StoreSettingKeys.LowStockThreshold], out var threshold) && threshold is >= 1 and <= 1000 ? threshold : 5,
            int.TryParse(map[StoreSettingKeys.WarrantyMonths], out var months) && months is >= 1 and <= 120 ? months : 12);
    }

    private Dictionary<string, string> BuildEffectiveMap(IReadOnlyDictionary<string, string> rows)
    {
        string Get(string key, string fallback) =>
            rows.TryGetValue(key, out var val) ? val : fallback;

        return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [StoreSettingKeys.Hotline] = Get(StoreSettingKeys.Hotline, ShopInfo.Hotline),
            [StoreSettingKeys.Address] = Get(StoreSettingKeys.Address, StoreSettingKeys.DefaultAddress),
            [StoreSettingKeys.OpeningHours] = Get(StoreSettingKeys.OpeningHours, StoreSettingKeys.DefaultOpeningHours),
            [StoreSettingKeys.Email] = Get(StoreSettingKeys.Email, StoreSettingKeys.DefaultEmail),
            [StoreSettingKeys.BankId] = Get(StoreSettingKeys.BankId, configuration["BankTransfer:BankId"]?.Trim() ?? string.Empty),
            [StoreSettingKeys.BankAccountNo] = Get(StoreSettingKeys.BankAccountNo, configuration["BankTransfer:AccountNo"]?.Trim() ?? string.Empty),
            [StoreSettingKeys.BankAccountName] = Get(StoreSettingKeys.BankAccountName, configuration["BankTransfer:AccountName"]?.Trim() ?? string.Empty),
            [StoreSettingKeys.GiftWrapFee] = Get(StoreSettingKeys.GiftWrapFee, StoreSettingKeys.DefaultGiftWrapFee.ToString("0", CultureInfo.InvariantCulture)),
            [StoreSettingKeys.FreeShippingThreshold] = Get(StoreSettingKeys.FreeShippingThreshold, StoreSettingKeys.DefaultFreeShippingThreshold.ToString("0", CultureInfo.InvariantCulture)),
            [StoreSettingKeys.LowStockThreshold] = Get(StoreSettingKeys.LowStockThreshold, "5"),
            [StoreSettingKeys.WarrantyMonths] = Get(StoreSettingKeys.WarrantyMonths, "12"),
            [StoreSettingKeys.AnnouncementEnabled] = Get(StoreSettingKeys.AnnouncementEnabled, "true"),
            [StoreSettingKeys.AnnouncementText] = Get(StoreSettingKeys.AnnouncementText, StoreSettingKeys.DefaultAnnouncementText),
            [StoreSettingKeys.AnnouncementLink] = Get(StoreSettingKeys.AnnouncementLink, StoreSettingKeys.DefaultAnnouncementLink)
        };
    }

    private static decimal ParseDecimal(string? raw, decimal fallback) =>
        decimal.TryParse(raw, NumberStyles.Number, CultureInfo.InvariantCulture, out var parsed) && parsed >= 0
            ? parsed
            : fallback;
}
