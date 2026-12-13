using System.ComponentModel.DataAnnotations;
using DoAnLTW.Data;
using DoAnLTW.Models;
using Microsoft.EntityFrameworkCore;

namespace DoAnLTW.Services;

public sealed class AddressInput : IValidatableObject
{
    [Required(ErrorMessage = "Vui lòng chọn nhãn.")] public string Nhan { get; set; } = "Nhà";
    [Required(ErrorMessage = "Vui lòng nhập tên người nhận."), StringLength(100)] public string TenNguoiNhan { get; set; } = string.Empty;
    [Required(ErrorMessage = "Vui lòng nhập số điện thoại."), RegularExpression(@"^0\d{9}$", ErrorMessage = "Số điện thoại phải gồm 10 chữ số và bắt đầu bằng số 0.")]
    public string Sdt { get; set; } = string.Empty;
    [Required(ErrorMessage = "Vui lòng nhập địa chỉ."), StringLength(255)] public string DiaChi { get; set; } = string.Empty;
    [StringLength(100)] public string? TinhThanh { get; set; }
    public bool MacDinh { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (string.IsNullOrWhiteSpace(TenNguoiNhan))
            yield return new ValidationResult("Vui lòng nhập tên người nhận.", [nameof(TenNguoiNhan)]);
        if (string.IsNullOrWhiteSpace(DiaChi))
            yield return new ValidationResult("Vui lòng nhập địa chỉ.", [nameof(DiaChi)]);
        if (TinhThanh is not null && TinhThanh.Length > 0 && string.IsNullOrWhiteSpace(TinhThanh))
            yield return new ValidationResult("Tỉnh/thành không được chỉ chứa khoảng trắng.", [nameof(TinhThanh)]);
    }
}

public interface IAddressBookService
{
    Task<List<DiaChiGiaoHang>> ListAsync(int maKh, CancellationToken ct = default);
    Task<DiaChiGiaoHang?> GetDefaultAsync(int maKh, CancellationToken ct = default);
    Task<ServiceResult> AddAsync(int maKh, AddressInput input, CancellationToken ct = default);
    Task<ServiceResult> UpdateAsync(int maKh, int id, AddressInput input, CancellationToken ct = default);
    Task<bool> DeleteAsync(int maKh, int id, CancellationToken ct = default);
    Task<bool> SetDefaultAsync(int maKh, int id, CancellationToken ct = default);
}

/// <summary>Mọi thao tác chạy trong giao tác Serializable và giữ khóa theo khách: giới hạn 10 địa chỉ và "một mặc định" không bị đua.</summary>
public sealed class AddressBookService(DbContext_TuiXach db) : IAddressBookService
{
    private const string Busy = "Hệ thống đang bận, vui lòng thử lại sau ít giây.";

    public Task<List<DiaChiGiaoHang>> ListAsync(int maKh, CancellationToken ct = default) =>
        db.DiaChiGiaoHangs.AsNoTracking().Where(x => x.MaKH == maKh).OrderByDescending(x => x.MacDinh).ThenBy(x => x.Id).ToListAsync(ct);

    public Task<DiaChiGiaoHang?> GetDefaultAsync(int maKh, CancellationToken ct = default) =>
        db.DiaChiGiaoHangs.AsNoTracking().FirstOrDefaultAsync(x => x.MaKH == maKh && x.MacDinh, ct);

    private static string? Validate(AddressInput input) =>
        !Validator.TryValidateObject(input, new ValidationContext(input), new List<ValidationResult>(), true)
            ? "Thông tin địa chỉ chưa hợp lệ."
            : !DiaChiGiaoHang.Nhans.Contains(input.Nhan) ? "Nhãn địa chỉ không hợp lệ." : null;

    public async Task<ServiceResult> AddAsync(int maKh, AddressInput input, CancellationToken ct = default)
    {
        if (Validate(input) is { } error) return ServiceResult.Fail(error);
        return await ConcurrencyGuard.RunSerializableAsync(db, async () =>
        {
            await ConcurrencyGuard.LockCustomerAsync(db, maKh, ct);
            var existing = await db.DiaChiGiaoHangs.Where(x => x.MaKH == maKh).ToListAsync(ct);
            if (existing.Count >= DiaChiGiaoHang.MaxPerCustomer)
                return ServiceResult.Fail($"Mỗi khách chỉ lưu tối đa {DiaChiGiaoHang.MaxPerCustomer} địa chỉ.");
            var makeDefault = input.MacDinh || existing.Count == 0;
            if (makeDefault) await ClearDefaultAsync(existing, ct);
            db.DiaChiGiaoHangs.Add(new DiaChiGiaoHang { MaKH = maKh, Nhan = input.Nhan, TenNguoiNhan = input.TenNguoiNhan.Trim(),
                Sdt = input.Sdt.Trim(), DiaChi = input.DiaChi.Trim(), TinhThanh = input.TinhThanh?.Trim(), MacDinh = makeDefault });
            await db.SaveChangesAsync(ct);
            return ServiceResult.Ok();
        }, Busy, null, ct);
    }

    public async Task<ServiceResult> UpdateAsync(int maKh, int id, AddressInput input, CancellationToken ct = default)
    {
        if (Validate(input) is { } error) return ServiceResult.Fail(error);
        return await ConcurrencyGuard.RunSerializableAsync(db, async () =>
        {
            await ConcurrencyGuard.LockCustomerAsync(db, maKh, ct);
            var all = await db.DiaChiGiaoHangs.Where(x => x.MaKH == maKh).ToListAsync(ct);
            var item = all.FirstOrDefault(x => x.Id == id);
            if (item is null) return ServiceResult.Fail("Không tìm thấy địa chỉ.");
            if (input.MacDinh && !item.MacDinh) await ClearDefaultAsync(all, ct);
            item.Nhan = input.Nhan; item.TenNguoiNhan = input.TenNguoiNhan.Trim(); item.Sdt = input.Sdt.Trim();
            item.DiaChi = input.DiaChi.Trim(); item.TinhThanh = input.TinhThanh?.Trim();
            if (input.MacDinh) item.MacDinh = true;
            await db.SaveChangesAsync(ct);
            return ServiceResult.Ok();
        }, Busy, null, ct);
    }

    public async Task<bool> DeleteAsync(int maKh, int id, CancellationToken ct = default) =>
        await ConcurrencyGuard.RunSerializableAsync(db, async () =>
        {
            await ConcurrencyGuard.LockCustomerAsync(db, maKh, ct);
            var all = await db.DiaChiGiaoHangs.Where(x => x.MaKH == maKh).OrderBy(x => x.Id).ToListAsync(ct);
            var item = all.FirstOrDefault(x => x.Id == id);
            if (item is null) return false;
            db.DiaChiGiaoHangs.Remove(item);
            await db.SaveChangesAsync(ct);
            if (item.MacDinh && all.FirstOrDefault(x => x.Id != id) is { } next) // xóa mặc định: chuyển mặc định cho địa chỉ cũ nhất còn lại
            {
                next.MacDinh = true;
                await db.SaveChangesAsync(ct);
            }
            return true;
        }, Busy, null, ct);

    public async Task<bool> SetDefaultAsync(int maKh, int id, CancellationToken ct = default) =>
        await ConcurrencyGuard.RunSerializableAsync(db, async () =>
        {
            await ConcurrencyGuard.LockCustomerAsync(db, maKh, ct);
            var all = await db.DiaChiGiaoHangs.Where(x => x.MaKH == maKh).ToListAsync(ct);
            var item = all.FirstOrDefault(x => x.Id == id);
            if (item is null) return false;
            if (item.MacDinh) return true;
            await ClearDefaultAsync(all, ct);
            item.MacDinh = true;
            await db.SaveChangesAsync(ct);
            return true;
        }, Busy, null, ct);

    // bỏ mặc định cũ và lưu TRƯỚC khi đặt mặc định mới để không vi phạm chỉ mục unique lọc IsDefault=1
    private async Task ClearDefaultAsync(List<DiaChiGiaoHang> all, CancellationToken ct)
    {
        var current = all.Where(x => x.MacDinh).ToList();
        if (current.Count == 0) return;
        foreach (var x in current) x.MacDinh = false;
        await db.SaveChangesAsync(ct);
    }
}
