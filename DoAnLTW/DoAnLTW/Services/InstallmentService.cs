using DoAnLTW.Data;
using DoAnLTW.Models;
using Microsoft.EntityFrameworkCore;

namespace DoAnLTW.Services;

public sealed record InstallmentQuote(int SoThang, decimal LaiSuatNam, decimal PhiPhanTram, decimal PhiTraTruoc, decimal TongLai, decimal TongPhaiTra, decimal MoiThang);

public interface IInstallmentService
{
    Task<IReadOnlyList<InstallmentQuote>> QuoteAsync(decimal price, CancellationToken ct = default);
    Task<List<GoiTraGop>> GetAllAsync(CancellationToken ct = default);
    Task<ServiceResult> SaveAsync(int soThang, decimal laiSuat, decimal phi, bool kichHoat, CancellationToken ct = default);
}

public sealed class InstallmentService(DbContext_TuiXach db) : IInstallmentService
{
    /// <summary>Chỉ hiện máy tính trả góp cho sản phẩm từ ngưỡng này.</summary>
    public const decimal MinPrice = 3_000_000m;
    public const decimal RoundingStep = 1_000m;

    /// <summary>
    /// Lãi đơn theo năm: lãi = giá × lãi_năm% × tháng/12; phí = giá × phí%. Tiền góp mỗi tháng = (giá + lãi + phí) / tháng,
    /// làm tròn LÊN bội 1.000 đ để khách không bị hiểu nhầm thấp hơn thực tế. Mọi phép tính dùng decimal.
    /// </summary>
    public static InstallmentQuote Calculate(decimal price, GoiTraGop plan)
    {
        var fee = Math.Round(price * plan.PhiPhanTram / 100m, 0, MidpointRounding.AwayFromZero);
        var interest = Math.Round(price * plan.LaiSuatNamPhanTram / 100m * plan.SoThang / 12m, 0, MidpointRounding.AwayFromZero);
        var total = price + fee + interest;
        var monthly = Math.Ceiling(total / plan.SoThang / RoundingStep) * RoundingStep;
        return new InstallmentQuote(plan.SoThang, plan.LaiSuatNamPhanTram, plan.PhiPhanTram, fee, interest, total, monthly);
    }

    public async Task<IReadOnlyList<InstallmentQuote>> QuoteAsync(decimal price, CancellationToken ct = default)
    {
        if (price < MinPrice) return [];
        var plans = await db.GoiTraGops.AsNoTracking().Where(x => x.KichHoat).OrderBy(x => x.SoThang).ToListAsync(ct);
        return plans.Select(p => Calculate(price, p)).ToList();
    }

    public Task<List<GoiTraGop>> GetAllAsync(CancellationToken ct = default) =>
        db.GoiTraGops.AsNoTracking().OrderBy(x => x.SoThang).ToListAsync(ct);

    public async Task<ServiceResult> SaveAsync(int soThang, decimal laiSuat, decimal phi, bool kichHoat, CancellationToken ct = default)
    {
        if (!GoiTraGop.AllowedMonths.Contains(soThang)) return ServiceResult.Fail("Chỉ hỗ trợ gói 3, 6 hoặc 12 tháng.");
        if (laiSuat < 0 || laiSuat > 100) return ServiceResult.Fail("Lãi suất phải từ 0 đến 100%/năm.");
        if (phi < 0 || phi > 20) return ServiceResult.Fail("Phí phải từ 0 đến 20%.");
        var plan = await db.GoiTraGops.SingleOrDefaultAsync(x => x.SoThang == soThang, ct);
        if (plan is null) db.GoiTraGops.Add(plan = new GoiTraGop { SoThang = soThang });
        plan.LaiSuatNamPhanTram = laiSuat; plan.PhiPhanTram = phi; plan.KichHoat = kichHoat; plan.CapNhatLuc = DateTime.UtcNow;
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException ex) when (ConcurrencyGuard.IsDuplicateKey(ex))
        {
            db.ChangeTracker.Clear(); // hai Admin cùng thêm một gói: lần lưu sau ghi đè lên bản vừa tạo
            var existing = await db.GoiTraGops.SingleAsync(x => x.SoThang == soThang, ct);
            existing.LaiSuatNamPhanTram = laiSuat; existing.PhiPhanTram = phi; existing.KichHoat = kichHoat; existing.CapNhatLuc = DateTime.UtcNow;
            await db.SaveChangesAsync(ct);
        }
        return ServiceResult.Ok();
    }
}
