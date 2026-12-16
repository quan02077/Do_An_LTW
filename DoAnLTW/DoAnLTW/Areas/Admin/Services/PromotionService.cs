using DoAnLTW.Areas.Admin.ViewModels;
using DoAnLTW.Data;
using DoAnLTW.Models;
using DoAnLTW.Services;
using Microsoft.EntityFrameworkCore;

namespace DoAnLTW.Areas.Admin.Services
{
    public interface IPromotionService
    {
        Task<List<PromotionViewModel>> GetAllAsync(CancellationToken cancellationToken = default);
        Task<PromotionFormViewModel?> GetByIdAsync(int maKM, CancellationToken cancellationToken = default);
        // trả về số sản phẩm thực sự được áp dụng (mã túi không tồn tại bị bỏ qua)
        Task<int> AddAsync(PromotionFormViewModel model, CancellationToken cancellationToken = default);
        // null = không tìm thấy khuyến mãi
        Task<int?> UpdateAsync(int maKM, PromotionFormViewModel model, CancellationToken cancellationToken = default);
        Task<bool> DeleteAsync(int maKM, CancellationToken cancellationToken = default);
        Task PopulateProductOptionsAsync(PromotionFormViewModel model, CancellationToken cancellationToken = default);
    }

    public class PromotionService(DbContext_TuiXach db) : IPromotionService
    {
        public async Task<List<PromotionViewModel>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            return await db.KhuyenMais
                .OrderByDescending(km => km.maKM)
                .Select(km => new PromotionViewModel
                {
                    MaKM = km.maKM,
                    TenKM = km.tenKM,
                    MaGiamGia = km.maGiamGia,
                    PhanTramGiam = (int)km.phanTramGiam,
                    NgayBatDau = km.ngayBatDau,
                    NgayKetThuc = km.ngayKetThuc,
                    TrangThai = km.trangThai ? "Hoạt động" : "Ngừng hoạt động",
                    SoSanPham = km.TuiXachs.Count
                })
                .ToListAsync(cancellationToken);
        }

        public async Task<PromotionFormViewModel?> GetByIdAsync(int maKM, CancellationToken cancellationToken = default)
        {
            var model = await db.KhuyenMais
                .Where(km => km.maKM == maKM)
                .Select(km => new PromotionFormViewModel
                {
                    MaKM = km.maKM,
                    TenKM = km.tenKM,
                    MaGiamGia = km.maGiamGia,
                    PhanTramGiam = (int)km.phanTramGiam,
                    NgayBatDau = km.ngayBatDau,
                    NgayKetThuc = km.ngayKetThuc,
                    TrangThai = km.trangThai,
                    GioiHanMoiNguoi = km.GioiHanMoiNguoi, TongLuotToiDa = km.TongLuotToiDa, DonToiThieu = km.DonToiThieu,
                    // tick sẵn những túi đang thuộc khuyến mãi này
                    SelectedMaTui = km.TuiXachs.Select(t => t.maTui).ToList()
                })
                .FirstOrDefaultAsync(cancellationToken);

            if (model != null)
            {
                await PopulateProductOptionsAsync(model, cancellationToken);
            }
            return model;
        }

        private const string PromotionBusy = "Khuyến mãi hoặc sản phẩm vừa được thay đổi bởi người khác. Vui lòng tải lại trang rồi thử lại.";

        private static void ValidateBusinessRules(PromotionFormViewModel model)
        {
            if (model.NgayKetThuc < model.NgayBatDau)
                throw new InvalidOperationException("Ngày kết thúc phải lớn hơn hoặc bằng ngày bắt đầu.");
            if (model.TongLuotToiDa.HasValue && model.TongLuotToiDa.Value < model.GioiHanMoiNguoi)
                throw new InvalidOperationException("Tổng lượt dùng tối đa phải lớn hơn hoặc bằng số lần tối đa mỗi khách.");
        }

        public Task<int> AddAsync(PromotionFormViewModel model, CancellationToken cancellationToken = default)
        {
            ValidateBusinessRules(model);
            return ConcurrencyGuard.RunSerializableAsync(db, async () =>
            {
                var normalizedCode = model.MaGiamGia?.Trim().ToUpperInvariant();
                if (!string.IsNullOrEmpty(normalizedCode))
                {
                    await ConcurrencyGuard.LockPromotionCodeAsync(db, normalizedCode, cancellationToken);
                }
                var code = await ValidateCodeAsync(model.MaGiamGia, null, cancellationToken);
                var selectedIds = model.SelectedMaTui.Distinct().ToList();
                await ConcurrencyGuard.LockProductsAsync(db, selectedIds, cancellationToken);

                var promotion = new KhuyenMai
                {
                    tenKM = model.TenKM.Trim(),
                    maGiamGia = code,
                    phanTramGiam = model.PhanTramGiam,
                    ngayBatDau = model.NgayBatDau,
                    ngayKetThuc = model.NgayKetThuc,
                    trangThai = model.TrangThai,
                    GioiHanMoiNguoi = model.GioiHanMoiNguoi, TongLuotToiDa = model.TongLuotToiDa, DonToiThieu = model.DonToiThieu
                };

                var selectedBags = await LoadSelectedBagsAsync(selectedIds, cancellationToken);
                foreach (var bag in selectedBags)
                {
                    bag.KhuyenMai = promotion;
                }

                db.KhuyenMais.Add(promotion);
                await SaveAsync(cancellationToken);
                return selectedBags.Count;
            }, PromotionBusy, ct: cancellationToken);
        }

        public Task<int?> UpdateAsync(int maKM, PromotionFormViewModel model, CancellationToken cancellationToken = default)
        {
            ValidateBusinessRules(model);
            return ConcurrencyGuard.RunSerializableAsync(db, async () =>
            {
                await ConcurrencyGuard.LockPromotionAsync(db, maKM, cancellationToken);
                var normalizedCode = model.MaGiamGia?.Trim().ToUpperInvariant();
                if (!string.IsNullOrEmpty(normalizedCode))
                {
                    await ConcurrencyGuard.LockPromotionCodeAsync(db, normalizedCode, cancellationToken);
                }
                var selectedIds = model.SelectedMaTui.Distinct().ToList();
                var currentIds = await db.TuiXachs.AsNoTracking()
                    .Where(t => t.maKM == maKM)
                    .Select(t => t.maTui)
                    .ToListAsync(cancellationToken);
                await ConcurrencyGuard.LockProductsAsync(db, selectedIds.Concat(currentIds), cancellationToken);

                var promotion = await db.KhuyenMais.FirstOrDefaultAsync(km => km.maKM == maKM, cancellationToken);
                if (promotion == null)
                {
                    return (int?)null;
                }

                var code = await ValidateCodeAsync(model.MaGiamGia, maKM, cancellationToken);

                promotion.tenKM = model.TenKM.Trim();
                promotion.maGiamGia = code;
                promotion.phanTramGiam = model.PhanTramGiam;
                promotion.ngayBatDau = model.NgayBatDau;
                promotion.ngayKetThuc = model.NgayKetThuc;
                promotion.trangThai = model.TrangThai;
                promotion.GioiHanMoiNguoi = model.GioiHanMoiNguoi;
                promotion.TongLuotToiDa = model.TongLuotToiDa;
                promotion.DonToiThieu = model.DonToiThieu;

                var removedBags = await db.TuiXachs
                    .Where(t => t.maKM == maKM && !selectedIds.Contains(t.maTui))
                    .ToListAsync(cancellationToken);
                foreach (var bag in removedBags)
                {
                    bag.maKM = null;
                }

                var selectedBags = await LoadSelectedBagsAsync(selectedIds, cancellationToken);
                foreach (var bag in selectedBags)
                {
                    bag.maKM = maKM;
                }

                await SaveAsync(cancellationToken);
                return (int?)selectedBags.Count;
            }, PromotionBusy, ct: cancellationToken);
        }

        public Task<bool> DeleteAsync(int maKM, CancellationToken cancellationToken = default) =>
            ConcurrencyGuard.RunSerializableAsync(db, async () =>
            {
                await ConcurrencyGuard.LockPromotionAsync(db, maKM, cancellationToken);
                var relatedIds = await db.TuiXachs.AsNoTracking()
                    .Where(t => t.maKM == maKM)
                    .Select(t => t.maTui)
                    .ToListAsync(cancellationToken);
                await ConcurrencyGuard.LockProductsAsync(db, relatedIds, cancellationToken);

                var promotion = await db.KhuyenMais.FirstOrDefaultAsync(km => km.maKM == maKM, cancellationToken);
                if (promotion == null)
                {
                    return false;
                }

                var relatedBags = await db.TuiXachs.Where(t => t.maKM == maKM).ToListAsync(cancellationToken);
                foreach (var bag in relatedBags)
                {
                    bag.maKM = null;
                }

                db.KhuyenMais.Remove(promotion);
                await SaveAsync(cancellationToken);
                return true;
            }, PromotionBusy, ct: cancellationToken);

        private async Task SaveAsync(CancellationToken ct)
        {
            try
            {
                await db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException ex) when (ConcurrencyGuard.IsDuplicateKey(ex))
            {
                db.ChangeTracker.Clear();
                throw new InvalidOperationException("Mã giảm giá đã tồn tại.");
            }
            catch (DbUpdateException ex) when (ConcurrencyGuard.IsForeignKeyViolation(ex))
            {
                db.ChangeTracker.Clear();
                throw new InvalidOperationException(PromotionBusy);
            }
        }

        // nạp danh sách túi xách cho checkbox; gọi lại mỗi khi hiển thị form (kể cả khi validate lỗi)
        public async Task PopulateProductOptionsAsync(PromotionFormViewModel model, CancellationToken cancellationToken = default)
        {
            model.SanPhamOptions = await db.TuiXachs
                .AsNoTracking()
                .OrderBy(t => t.maTui)
                .Select(t => new PromotionProductOption
                {
                    MaTui = t.maTui,
                    TenTui = t.tenTui,
                    DonGia = t.donGia,
                    HinhAnh = t.HinhAnhTuis.Where(h => h.laAnhChinh).Select(h => h.tenHinhAnh).FirstOrDefault(),
                    MaKMHienTai = t.maKM,
                    TenKMHienTai = t.KhuyenMai != null ? t.KhuyenMai.tenKM : null
                })
                .ToListAsync(cancellationToken);
        }

        // chỉ lấy những mã túi thật sự tồn tại; mã lạ gửi từ form bị bỏ qua
        private async Task<List<TuiXach>> LoadSelectedBagsAsync(IEnumerable<int> selectedMaTui, CancellationToken cancellationToken)
        {
            var ids = selectedMaTui.Distinct().ToList();
            if (ids.Count == 0) return new List<TuiXach>();

            return await db.TuiXachs.Where(t => ids.Contains(t.maTui)).ToListAsync(cancellationToken);
        }

        private async Task<string?> ValidateCodeAsync(string? value, int? currentId, CancellationToken ct)
        {
            var code = value?.Trim().ToUpperInvariant();
            if (string.IsNullOrEmpty(code)) return null;
            if (code == "SINHNHAT") throw new InvalidOperationException("SINHNHAT là mã dành riêng cho sinh nhật khách hàng.");
            if (await db.KhuyenMais.AnyAsync(x => x.maGiamGia == code && x.maKM != currentId, ct))
                throw new InvalidOperationException("Mã giảm giá đã tồn tại.");
            return code;
        }
    }
}
