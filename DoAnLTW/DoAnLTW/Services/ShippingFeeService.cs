using System.ComponentModel.DataAnnotations;
using DoAnLTW.Data;
using DoAnLTW.Models;
using DoAnLTW.Services.Chatbot;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace DoAnLTW.Services;

public sealed record ShippingZoneDto(
    int Id,
    string MaKhuVuc,
    string TenKhuVuc,
    string TinhThanh,
    string? QuanHuyen,
    decimal PhiShip,
    decimal? NguongMienPhi,
    string ThoiGianGiaoDuKien,
    bool HoatDong,
    int ThuTu)
{
    public string NhanHienThi => string.IsNullOrWhiteSpace(QuanHuyen)
        ? TinhThanh
        : $"{TinhThanh} - {QuanHuyen}";
}

public sealed record ShippingQuoteResult(
    int? ZoneId,
    string KhuVucGiao,
    decimal PhiGoc,
    decimal NguongMienPhi,
    bool MienPhi,
    decimal PhiApDung,
    string ThoiGianGiaoDuKien);

public sealed class ShippingZoneEditModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập mã khu vực.")]
    [StringLength(40, ErrorMessage = "Mã khu vực tối đa 40 ký tự.")]
    public string MaKhuVuc { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập tên khu vực.")]
    [StringLength(120, ErrorMessage = "Tên khu vực tối đa 120 ký tự.")]
    public string TenKhuVuc { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập tỉnh/thành phố.")]
    [StringLength(100, ErrorMessage = "Tỉnh/thành tối đa 100 ký tự.")]
    public string TinhThanh { get; set; } = string.Empty;

    [StringLength(100, ErrorMessage = "Quận/huyện tối đa 100 ký tự.")]
    public string? QuanHuyen { get; set; }

    [Range(typeof(decimal), "0", "5000000", ErrorMessage = "Phí ship phải từ 0 đến 5.000.000đ.")]
    public decimal PhiShip { get; set; }

    [Range(typeof(decimal), "0", "100000000", ErrorMessage = "Ngưỡng miễn phí phải từ 0 đến 100.000.000đ.")]
    public decimal? NguongMienPhi { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập thời gian giao dự kiến.")]
    [StringLength(60, ErrorMessage = "Thời gian giao dự kiến tối đa 60 ký tự.")]
    public string ThoiGianGiaoDuKien { get; set; } = "1 – 2 ngày";

    public bool HoatDong { get; set; } = true;
    public int ThuTu { get; set; }
}

public interface IShippingFeeService
{
    Task<IReadOnlyList<ShippingZoneDto>> GetActiveZonesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<ShippingZoneDto>> GetAllZonesAsync(CancellationToken ct = default);
    Task<ShippingQuoteResult?> CalculateAsync(int? zoneId, string? province, string? district, decimal orderAmount, CancellationToken ct = default);
    Task<ShippingZoneDto> SaveAsync(ShippingZoneEditModel model, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
    void InvalidateCache();
}

public class ShippingFeeService(
    DbContext_TuiXach db,
    IMemoryCache cache,
    IStoreSettingsService? storeSettings = null) : IShippingFeeService
{
    private const string ActiveCacheKey = "basau:shipping-zones:active";
    private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(10);

    public async Task<IReadOnlyList<ShippingZoneDto>> GetActiveZonesAsync(CancellationToken ct = default)
    {
        if (cache.TryGetValue(ActiveCacheKey, out IReadOnlyList<ShippingZoneDto>? cached) && cached is not null)
            return cached;

        var list = await db.PhiVanChuyenKhuVucs.AsNoTracking()
            .Where(x => x.HoatDong)
            .OrderBy(x => x.ThuTu).ThenBy(x => x.TinhThanh).ThenBy(x => x.QuanHuyen)
            .Select(x => new ShippingZoneDto(x.Id, x.MaKhuVuc, x.TenKhuVuc, x.TinhThanh, x.QuanHuyen, x.PhiShip, x.NguongMienPhi, x.ThoiGianGiaoDuKien, x.HoatDong, x.ThuTu))
            .ToListAsync(ct);

        cache.Set(ActiveCacheKey, list, CacheTtl);
        return list;
    }

    public async Task<IReadOnlyList<ShippingZoneDto>> GetAllZonesAsync(CancellationToken ct = default) =>
        await db.PhiVanChuyenKhuVucs.AsNoTracking()
            .OrderBy(x => x.ThuTu).ThenBy(x => x.TinhThanh).ThenBy(x => x.QuanHuyen)
            .Select(x => new ShippingZoneDto(x.Id, x.MaKhuVuc, x.TenKhuVuc, x.TinhThanh, x.QuanHuyen, x.PhiShip, x.NguongMienPhi, x.ThoiGianGiaoDuKien, x.HoatDong, x.ThuTu))
            .ToListAsync(ct);

    public async Task<ShippingQuoteResult?> CalculateAsync(int? zoneId, string? province, string? district, decimal orderAmount, CancellationToken ct = default)
    {
        var zones = await GetActiveZonesAsync(ct);
        if (zones.Count == 0) return null;

        ShippingZoneDto? matched = null;
        if (zoneId.HasValue && zoneId.Value > 0)
        {
            matched = zones.FirstOrDefault(z => z.Id == zoneId.Value);
        }

        if (matched is null && !string.IsNullOrWhiteSpace(province))
        {
            var pNorm = VietnameseText.Normalize(province);
            var dNorm = string.IsNullOrWhiteSpace(district) ? null : VietnameseText.Normalize(district);

            if (!string.IsNullOrEmpty(dNorm))
            {
                matched = zones.FirstOrDefault(z =>
                    VietnameseText.Normalize(z.TinhThanh) == pNorm &&
                    !string.IsNullOrWhiteSpace(z.QuanHuyen) &&
                    VietnameseText.Normalize(z.QuanHuyen) == dNorm);
            }

            matched ??= zones.FirstOrDefault(z =>
                VietnameseText.Normalize(z.TinhThanh) == pNorm &&
                string.IsNullOrWhiteSpace(z.QuanHuyen));

            matched ??= zones.FirstOrDefault(z => VietnameseText.Normalize(z.TinhThanh) == pNorm);
            matched ??= zones.FirstOrDefault(z => z.MaKhuVuc.Equals("TOAN-QUOC", StringComparison.OrdinalIgnoreCase));
        }

        if (matched is null) return null;

        var globalThreshold = storeSettings is not null
            ? (await storeSettings.GetAsync(ct)).FreeShippingThreshold
            : StoreSettingKeys.DefaultFreeShippingThreshold;
        var threshold = matched.NguongMienPhi ?? globalThreshold;
        var isFree = threshold > 0 && orderAmount >= threshold;
        var finalFee = isFree ? 0m : matched.PhiShip;

        return new ShippingQuoteResult(
            matched.Id,
            matched.NhanHienThi,
            matched.PhiShip,
            threshold,
            isFree,
            finalFee,
            matched.ThoiGianGiaoDuKien);
    }

    public async Task<ShippingZoneDto> SaveAsync(ShippingZoneEditModel model, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(model);
        var code = model.MaKhuVuc.Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(code))
            throw new InvalidOperationException("Mã khu vực không được để trống.");
        if (model.PhiShip < 0)
            throw new InvalidOperationException("Phí vận chuyển không được âm.");
        if (model.NguongMienPhi.HasValue && model.NguongMienPhi.Value < 0)
            throw new InvalidOperationException("Ngưỡng miễn phí không được âm.");

        var dto = await ConcurrencyGuard.RunSerializableAsync(db, async () =>
        {
            await ConcurrencyGuard.AppLockAsync(db, "basau:shipping-zones", ct);
            var duplicate = await db.PhiVanChuyenKhuVucs.AnyAsync(x => x.MaKhuVuc == code && x.Id != model.Id, ct);
            if (duplicate)
                throw new InvalidOperationException($"Mã khu vực '{code}' đã tồn tại.");

            PhiVanChuyenKhuVuc entity;
            if (model.Id > 0)
            {
                entity = await db.PhiVanChuyenKhuVucs.SingleOrDefaultAsync(x => x.Id == model.Id, ct)
                    ?? throw new KeyNotFoundException("Không tìm thấy khu vực vận chuyển.");
            }
            else
            {
                entity = new PhiVanChuyenKhuVuc();
                db.PhiVanChuyenKhuVucs.Add(entity);
            }

            entity.MaKhuVuc = code;
            entity.TenKhuVuc = model.TenKhuVuc.Trim();
            entity.TinhThanh = model.TinhThanh.Trim();
            entity.QuanHuyen = string.IsNullOrWhiteSpace(model.QuanHuyen) ? null : model.QuanHuyen.Trim();
            entity.PhiShip = decimal.Truncate(model.PhiShip);
            entity.NguongMienPhi = model.NguongMienPhi.HasValue ? decimal.Truncate(model.NguongMienPhi.Value) : null;
            entity.ThoiGianGiaoDuKien = model.ThoiGianGiaoDuKien.Trim();
            entity.HoatDong = model.HoatDong;
            entity.ThuTu = model.ThuTu;

            await db.SaveChangesAsync(ct);
            return new ShippingZoneDto(entity.Id, entity.MaKhuVuc, entity.TenKhuVuc, entity.TinhThanh, entity.QuanHuyen, entity.PhiShip, entity.NguongMienPhi, entity.ThoiGianGiaoDuKien, entity.HoatDong, entity.ThuTu);
        }, "Bảng phí vận chuyển đang được cập nhật, vui lòng thử lại.", ct: ct);

        InvalidateCache();
        return dto;
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        await ConcurrencyGuard.RunSerializableAsync(db, async () =>
        {
            await ConcurrencyGuard.AppLockAsync(db, "basau:shipping-zones", ct);
            var entity = await db.PhiVanChuyenKhuVucs.SingleOrDefaultAsync(x => x.Id == id, ct)
                ?? throw new KeyNotFoundException("Không tìm thấy khu vực vận chuyển.");
            db.PhiVanChuyenKhuVucs.Remove(entity);
            await db.SaveChangesAsync(ct);
        }, "Bảng phí vận chuyển đang được cập nhật, vui lòng thử lại.", ct: ct);

        InvalidateCache();
    }

    public void InvalidateCache() => cache.Remove(ActiveCacheKey);

    public static IReadOnlyList<PhiVanChuyenKhuVuc> BuildDefaultSeedZones() =>
    [
        new() { MaKhuVuc = "HCM-Q1", TenKhuVuc = "Nội thành TP.HCM", TinhThanh = "TP. Hồ Chí Minh", QuanHuyen = "Quận 1", PhiShip = 20000, ThoiGianGiaoDuKien = "Trong ngày – 1 ngày", ThuTu = 1 },
        new() { MaKhuVuc = "HCM-Q3", TenKhuVuc = "Nội thành TP.HCM", TinhThanh = "TP. Hồ Chí Minh", QuanHuyen = "Quận 3", PhiShip = 20000, ThoiGianGiaoDuKien = "Trong ngày – 1 ngày", ThuTu = 2 },
        new() { MaKhuVuc = "HCM-Q5", TenKhuVuc = "Nội thành TP.HCM", TinhThanh = "TP. Hồ Chí Minh", QuanHuyen = "Quận 5", PhiShip = 20000, ThoiGianGiaoDuKien = "Trong ngày – 1 ngày", ThuTu = 3 },
        new() { MaKhuVuc = "HCM-Q7", TenKhuVuc = "Nội thành TP.HCM", TinhThanh = "TP. Hồ Chí Minh", QuanHuyen = "Quận 7", PhiShip = 20000, ThoiGianGiaoDuKien = "Trong ngày – 1 ngày", ThuTu = 4 },
        new() { MaKhuVuc = "HCM-Q10", TenKhuVuc = "Nội thành TP.HCM", TinhThanh = "TP. Hồ Chí Minh", QuanHuyen = "Quận 10", PhiShip = 20000, ThoiGianGiaoDuKien = "Trong ngày – 1 ngày", ThuTu = 5 },
        new() { MaKhuVuc = "HCM-BINHTHANH", TenKhuVuc = "Nội thành TP.HCM", TinhThanh = "TP. Hồ Chí Minh", QuanHuyen = "Quận Bình Thạnh", PhiShip = 20000, ThoiGianGiaoDuKien = "Trong ngày – 1 ngày", ThuTu = 6 },
        new() { MaKhuVuc = "HCM-PHUNHUAN", TenKhuVuc = "Nội thành TP.HCM", TinhThanh = "TP. Hồ Chí Minh", QuanHuyen = "Quận Phú Nhuận", PhiShip = 20000, ThoiGianGiaoDuKien = "Trong ngày – 1 ngày", ThuTu = 7 },
        new() { MaKhuVuc = "HCM-TANBINH", TenKhuVuc = "Nội thành TP.HCM", TinhThanh = "TP. Hồ Chí Minh", QuanHuyen = "Quận Tân Bình", PhiShip = 20000, ThoiGianGiaoDuKien = "Trong ngày – 1 ngày", ThuTu = 8 },
        new() { MaKhuVuc = "HCM-TANPHU", TenKhuVuc = "Nội thành TP.HCM", TinhThanh = "TP. Hồ Chí Minh", QuanHuyen = "Quận Tân Phú", PhiShip = 20000, ThoiGianGiaoDuKien = "Trong ngày – 1 ngày", ThuTu = 9 },
        new() { MaKhuVuc = "HCM-THUDUC", TenKhuVuc = "Nội thành TP.HCM", TinhThanh = "TP. Hồ Chí Minh", QuanHuyen = "TP. Thủ Đức", PhiShip = 25000, ThoiGianGiaoDuKien = "1 ngày", ThuTu = 10 },
        new() { MaKhuVuc = "HCM-NGOAITHANH", TenKhuVuc = "Ngoại thành TP.HCM", TinhThanh = "TP. Hồ Chí Minh", QuanHuyen = "Huyện Bình Chánh / Hóc Môn / Củ Chi / Nhà Bè", PhiShip = 30000, ThoiGianGiaoDuKien = "1 – 2 ngày", ThuTu = 11 },
        new() { MaKhuVuc = "BINH-DUONG", TenKhuVuc = "Lân cận TP.HCM", TinhThanh = "Bình Dương", QuanHuyen = null, PhiShip = 30000, ThoiGianGiaoDuKien = "1 – 2 ngày", ThuTu = 20 },
        new() { MaKhuVuc = "DONG-NAI", TenKhuVuc = "Lân cận TP.HCM", TinhThanh = "Đồng Nai", QuanHuyen = null, PhiShip = 30000, ThoiGianGiaoDuKien = "1 – 2 ngày", ThuTu = 21 },
        new() { MaKhuVuc = "LONG-AN", TenKhuVuc = "Lân cận TP.HCM", TinhThanh = "Long An", QuanHuyen = null, PhiShip = 30000, ThoiGianGiaoDuKien = "1 – 2 ngày", ThuTu = 22 },
        new() { MaKhuVuc = "HA-NOI", TenKhuVuc = "Thành phố lớn", TinhThanh = "Hà Nội", QuanHuyen = null, PhiShip = 35000, ThoiGianGiaoDuKien = "2 – 3 ngày", ThuTu = 30 },
        new() { MaKhuVuc = "DA-NANG", TenKhuVuc = "Thành phố lớn", TinhThanh = "Đà Nẵng", QuanHuyen = null, PhiShip = 35000, ThoiGianGiaoDuKien = "2 – 3 ngày", ThuTu = 31 },
        new() { MaKhuVuc = "CAN-THO", TenKhuVuc = "Thành phố lớn", TinhThanh = "Cần Thơ", QuanHuyen = null, PhiShip = 35000, ThoiGianGiaoDuKien = "2 – 3 ngày", ThuTu = 32 },
        new() { MaKhuVuc = "TOAN-QUOC", TenKhuVuc = "Tỉnh/thành khác", TinhThanh = "Tỉnh/thành khác", QuanHuyen = null, PhiShip = 40000, ThoiGianGiaoDuKien = "3 – 4 ngày", ThuTu = 99 }
    ];
}
