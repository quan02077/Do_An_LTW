using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using DoAnLTW.Data;
using DoAnLTW.Models;
using Microsoft.EntityFrameworkCore;

namespace DoAnLTW.Services;

public sealed class TradeInInput
{
    [Required(ErrorMessage = "Vui lòng nhập loại túi."), StringLength(80)] public string LoaiTui { get; set; } = string.Empty;
    [Required(ErrorMessage = "Vui lòng nhập thương hiệu."), StringLength(80)] public string ThuongHieu { get; set; } = string.Empty;
    [Required(ErrorMessage = "Vui lòng chọn hạng túi.")] public string Hang { get; set; } = string.Empty;
    [Required(ErrorMessage = "Vui lòng chọn tình trạng.")] public string TinhTrang { get; set; } = string.Empty;
    [StringLength(1000)] public string? GhiChu { get; set; }
    public List<IFormFile> Anh { get; set; } = new();
}

public interface ITradeInService
{
    Task<decimal?> EstimateAsync(string hang, string tinhTrang, CancellationToken ct = default);
    Task<ServiceResult> CreateAsync(int customerId, TradeInInput input, CancellationToken ct = default);
    Task<List<YeuCauThuCu>> GetMineAsync(int customerId, CancellationToken ct = default);
    Task<YeuCauThuCu?> GetByCodeAsync(int customerId, string code, CancellationToken ct = default);
    Task<List<YeuCauThuCu>> GetAllAsync(CancellationToken ct = default);
    Task<YeuCauThuCu?> GetAsync(int id, CancellationToken ct = default);
    Task<bool> ApproveAsync(int id, decimal price, string? reply, CancellationToken ct = default);
    Task<bool> RejectAsync(int id, string reason, CancellationToken ct = default);
    Task<List<BangGiaThuCu>> GetPricesAsync(CancellationToken ct = default);
    Task<ServiceResult> UpsertPriceAsync(string hang, string tinhTrang, decimal price, CancellationToken ct = default);
    Task<(byte[] Bytes, string ContentType)?> ReadImageAsync(int imageId, int? customerId, bool staff, CancellationToken ct = default);
}

public sealed class TradeInService(DbContext_TuiXach db, IWebHostEnvironment env, TimeProvider? timeProvider = null) : ITradeInService
{
    public const int VoucherValidDays = 90;
    private DateTime UtcNow => (timeProvider ?? TimeProvider.System).GetUtcNow().UtcDateTime;
    private string StorageDirectory => Path.Combine(env.ContentRootPath, "App_Data", "TradeIn");

    public async Task<decimal?> EstimateAsync(string hang, string tinhTrang, CancellationToken ct = default) =>
        await db.BangGiaThuCus.AsNoTracking().Where(x => x.Hang == hang && x.TinhTrang == tinhTrang)
            .Select(x => (decimal?)x.GiaThu).FirstOrDefaultAsync(ct);

    public async Task<ServiceResult> CreateAsync(int customerId, TradeInInput input, CancellationToken ct = default)
    {
        if (!YeuCauThuCu.Hangs.Contains(input.Hang)) return ServiceResult.Fail("Hạng túi không hợp lệ.");
        if (!YeuCauThuCu.TinhTrangs.Contains(input.TinhTrang)) return ServiceResult.Fail("Tình trạng phải là A, B hoặc C.");
        var estimate = await EstimateAsync(input.Hang, input.TinhTrang, ct);
        if (estimate is null) return ServiceResult.Fail("Cửa hàng chưa có bảng giá thu cho hạng và tình trạng này. Vui lòng liên hệ hotline.");
        var (validated, error) = await ReferenceImageStorage.ValidateAsync(input.Anh, ct);
        if (error is not null) return ServiceResult.Fail(error);

        var saved = new List<string>();
        try
        {
            var request = new YeuCauThuCu
            {
                MaTra = Convert.ToHexString(RandomNumberGenerator.GetBytes(8)),
                MaKH = customerId, LoaiTui = input.LoaiTui.Trim(), ThuongHieu = input.ThuongHieu.Trim(),
                Hang = input.Hang, TinhTrang = input.TinhTrang, GhiChu = input.GhiChu?.Trim(),
                GiaUocTinh = estimate.Value, TaoLuc = UtcNow, CapNhatLuc = UtcNow
            };
            foreach (var image in validated)
            {
                var (name, type, path) = await ReferenceImageStorage.SaveAsync(StorageDirectory, image, ct);
                saved.Add(path);
                request.Anh.Add(new AnhThuCu { TenLuu = name, LoaiTep = type });
            }
            db.YeuCauThuCus.Add(request);
            await db.SaveChangesAsync(ct);
            return ServiceResult.Ok();
        }
        catch
        {
            foreach (var path in saved) File.Delete(path);
            throw;
        }
    }

    public Task<List<YeuCauThuCu>> GetMineAsync(int customerId, CancellationToken ct = default) =>
        db.YeuCauThuCus.AsNoTracking().Where(x => x.MaKH == customerId).OrderByDescending(x => x.TaoLuc).Take(100).ToListAsync(ct);

    public Task<YeuCauThuCu?> GetByCodeAsync(int customerId, string code, CancellationToken ct = default)
    {
        code = (code ?? string.Empty).Trim().ToUpperInvariant();
        return db.YeuCauThuCus.AsNoTracking().Include(x => x.Anh).FirstOrDefaultAsync(x => x.MaTra == code && x.MaKH == customerId, ct);
    }

    public Task<List<YeuCauThuCu>> GetAllAsync(CancellationToken ct = default) =>
        db.YeuCauThuCus.AsNoTracking().OrderByDescending(x => x.TaoLuc).Take(200).ToListAsync(ct);

    public Task<YeuCauThuCu?> GetAsync(int id, CancellationToken ct = default) =>
        db.YeuCauThuCus.AsNoTracking().Include(x => x.Anh).FirstOrDefaultAsync(x => x.Id == id, ct);

    /// <summary>Chốt giá bằng một lệnh UPDATE có điều kiện trạng thái: hai nhân viên cùng duyệt thì chỉ một người thành công, voucher chỉ sinh một lần.</summary>
    public async Task<bool> ApproveAsync(int id, decimal price, string? reply, CancellationToken ct = default)
    {
        if (price < 1000 || price > 1_000_000_000) return false;
        var now = UtcNow;
        var voucher = YeuCauThuCu.VoucherPrefix + Convert.ToHexString(RandomNumberGenerator.GetBytes(4));
        return await db.YeuCauThuCus.Where(x => x.Id == id && x.TrangThai == YeuCauThuCu.TrangThaiMoi)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.TrangThai, YeuCauThuCu.TrangThaiDaDuyet)
                .SetProperty(x => x.GiaChot, price).SetProperty(x => x.PhanHoi, reply == null ? null : reply.Trim())
                .SetProperty(x => x.MaVoucher, voucher).SetProperty(x => x.HanVoucher, now.AddDays(VoucherValidDays))
                .SetProperty(x => x.CapNhatLuc, now), ct) == 1;
    }

    public async Task<bool> RejectAsync(int id, string reason, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(reason) || reason.Length > 1000) return false;
        return await db.YeuCauThuCus.Where(x => x.Id == id && x.TrangThai == YeuCauThuCu.TrangThaiMoi)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.TrangThai, YeuCauThuCu.TrangThaiTuChoi)
                .SetProperty(x => x.PhanHoi, reason.Trim()).SetProperty(x => x.CapNhatLuc, UtcNow), ct) == 1;
    }

    public Task<List<BangGiaThuCu>> GetPricesAsync(CancellationToken ct = default) =>
        db.BangGiaThuCus.AsNoTracking().OrderBy(x => x.Hang).ThenBy(x => x.TinhTrang).ToListAsync(ct);

    public async Task<ServiceResult> UpsertPriceAsync(string hang, string tinhTrang, decimal price, CancellationToken ct = default)
    {
        if (!YeuCauThuCu.Hangs.Contains(hang) || !YeuCauThuCu.TinhTrangs.Contains(tinhTrang)) return ServiceResult.Fail("Hạng hoặc tình trạng không hợp lệ.");
        if (price < 1000 || price > 1_000_000_000) return ServiceResult.Fail("Giá thu phải từ 1.000 đến 1.000.000.000 đ.");
        var now = UtcNow;
        var updated = await db.BangGiaThuCus.Where(x => x.Hang == hang && x.TinhTrang == tinhTrang)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.GiaThu, price).SetProperty(x => x.CapNhatLuc, now), ct);
        if (updated == 0)
        {
            try
            {
                db.BangGiaThuCus.Add(new BangGiaThuCu { Hang = hang, TinhTrang = tinhTrang, GiaThu = price, CapNhatLuc = now });
                await db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException ex) when (ConcurrencyGuard.IsDuplicateKey(ex))
            {
                db.ChangeTracker.Clear(); // người khác vừa thêm cùng (hạng, tình trạng): cập nhật lại giá
                await db.BangGiaThuCus.Where(x => x.Hang == hang && x.TinhTrang == tinhTrang)
                    .ExecuteUpdateAsync(s => s.SetProperty(x => x.GiaThu, price).SetProperty(x => x.CapNhatLuc, now), ct);
            }
        }
        return ServiceResult.Ok();
    }

    public async Task<(byte[] Bytes, string ContentType)?> ReadImageAsync(int imageId, int? customerId, bool staff, CancellationToken ct = default)
    {
        var image = await db.AnhThuCus.AsNoTracking()
            .Where(x => x.Id == imageId && (staff || x.YeuCauThuCu.MaKH == customerId))
            .Select(x => new { x.TenLuu, x.LoaiTep }).FirstOrDefaultAsync(ct);
        if (image is null) return null;
        var path = Path.Combine(StorageDirectory, image.TenLuu);
        return File.Exists(path) ? (await File.ReadAllBytesAsync(path, ct), image.LoaiTep) : null;
    }
}
