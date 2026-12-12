using DoAnLTW.Data;
using DoAnLTW.ViewModels;
using DoAnLTW.Models;
using DoAnLTW.Services;
using Microsoft.EntityFrameworkCore;

namespace DoAnLTW.Areas.Admin.Services
{
    public interface ICategoryService
    {
        Task<CategoryIndexViewModel> GetAllAsync(CancellationToken cancellationToken = default);
        Task<TypeViewModel?> GetLoaiTuiByIdAsync(int maLoai, CancellationToken cancellationToken = default);
        Task<BrandViewModel?> GetThuongHieuByIdAsync(int maThuongHieu, CancellationToken cancellationToken = default);
        Task<bool> AddLoaiTuiAsync(TypeViewModel loaiTui, CancellationToken cancellationToken = default);
        Task<bool> AddThuongHieuAsync(BrandViewModel thuongHieu, CancellationToken cancellationToken = default);
        Task<bool> UpdateLoaiTuiAsync(int maLoai, TypeViewModel loaiTui, CancellationToken cancellationToken = default);
        Task<bool> UpdateThuongHieuAsync(int maThuongHieu, BrandViewModel thuongHieu, CancellationToken cancellationToken = default);
        Task<bool> DeleteLoaiTuiAsync(int maLoai, CancellationToken cancellationToken = default);
        Task<bool> DeleteThuongHieuAsync(int maThuongHieu, CancellationToken cancellationToken = default);

        // tên đã có chưa (không phân biệt chữ hoa/thường, bỏ khoảng trắng hai đầu); excludeId = mã đang sửa để không tự trùng chính nó
        Task<bool> LoaiTuiNameExistsAsync(string tenLoai, int? excludeId = null, CancellationToken cancellationToken = default);
        Task<bool> ThuongHieuNameExistsAsync(string tenThuongHieu, int? excludeId = null, CancellationToken cancellationToken = default);
    }

    public class CategoryService(DbContext_TuiXach db) : ICategoryService
    {
        // 1. lấy toàn bộ danh mục cho trang index
        public async Task<CategoryIndexViewModel> GetAllAsync(CancellationToken cancellationToken = default)
        {
            return new CategoryIndexViewModel
            {
                LoaiTuis = await db.LoaiTuis.Select(lt => new TypeViewModel
                {
                    MaLoai = lt.maLoai,
                    TenLoai = lt.tenLoai,
                    SoLuongSanPham = lt.TuiXachs.Count
                }).ToListAsync(cancellationToken),

                ThuongHieus = await db.ThuongHieus.Select(th => new BrandViewModel
                {
                    MaThuongHieu = th.maThuongHieu,
                    TenThuongHieu = th.tenThuongHieu,
                    SoLuongSanPham = th.TuiXachs.Count
                }).ToListAsync(cancellationToken)
            };
        }

        // 2. lấy chi tiết theo id để đưa lên form sửa
        public async Task<TypeViewModel?> GetLoaiTuiByIdAsync(int maLoai, CancellationToken cancellationToken = default)
        {
            return await db.LoaiTuis
                .Where(lt => lt.maLoai == maLoai)
                .Select(lt => new TypeViewModel
                {
                    MaLoai = lt.maLoai,
                    TenLoai = lt.tenLoai,
                    SoLuongSanPham = lt.TuiXachs.Count
                })
                .FirstOrDefaultAsync(cancellationToken);
        }

        public async Task<BrandViewModel?> GetThuongHieuByIdAsync(int maThuongHieu, CancellationToken cancellationToken = default)
        {
            return await db.ThuongHieus
                .Where(th => th.maThuongHieu == maThuongHieu)
                .Select(th => new BrandViewModel
                {
                    MaThuongHieu = th.maThuongHieu,
                    TenThuongHieu = th.tenThuongHieu,
                    SoLuongSanPham = th.TuiXachs.Count
                })
                .FirstOrDefaultAsync(cancellationToken);
        }

        // 3. thêm mới
        public async Task<bool> AddLoaiTuiAsync(TypeViewModel loaiTui, CancellationToken cancellationToken = default)
        {
            if (await LoaiTuiNameExistsAsync(loaiTui.TenLoai, null, cancellationToken)) return false;

            db.LoaiTuis.Add(new LoaiTui { tenLoai = loaiTui.TenLoai.Trim() });
            return await TrySaveUniqueAsync(cancellationToken);
        }

        public async Task<bool> AddThuongHieuAsync(BrandViewModel thuongHieu, CancellationToken cancellationToken = default)
        {
            if (await ThuongHieuNameExistsAsync(thuongHieu.TenThuongHieu, null, cancellationToken)) return false;

            db.ThuongHieus.Add(new ThuongHieu { tenThuongHieu = thuongHieu.TenThuongHieu.Trim() });
            return await TrySaveUniqueAsync(cancellationToken);
        }

        // 4. cập nhật
        public async Task<bool> UpdateLoaiTuiAsync(int maLoai, TypeViewModel loaiTui, CancellationToken cancellationToken = default)
        {
            var entity = await db.LoaiTuis.FindAsync([maLoai], cancellationToken);
            if (entity == null) return false;
            if (await LoaiTuiNameExistsAsync(loaiTui.TenLoai, maLoai, cancellationToken)) return false;

            entity.tenLoai = loaiTui.TenLoai.Trim();
            return await TrySaveUniqueAsync(cancellationToken);
        }

        public async Task<bool> UpdateThuongHieuAsync(int maThuongHieu, BrandViewModel thuongHieu, CancellationToken cancellationToken = default)
        {
            var entity = await db.ThuongHieus.FindAsync([maThuongHieu], cancellationToken);
            if (entity == null) return false;
            if (await ThuongHieuNameExistsAsync(thuongHieu.TenThuongHieu, maThuongHieu, cancellationToken)) return false;

            entity.tenThuongHieu = thuongHieu.TenThuongHieu.Trim();
            return await TrySaveUniqueAsync(cancellationToken);
        }

        public async Task<bool> LoaiTuiNameExistsAsync(string tenLoai, int? excludeId = null, CancellationToken cancellationToken = default)
        {
            var ten = (tenLoai ?? string.Empty).Trim().ToLower();
            return await db.LoaiTuis.AnyAsync(x => x.tenLoai.ToLower() == ten && (excludeId == null || x.maLoai != excludeId), cancellationToken);
        }

        public async Task<bool> ThuongHieuNameExistsAsync(string tenThuongHieu, int? excludeId = null, CancellationToken cancellationToken = default)
        {
            var ten = (tenThuongHieu ?? string.Empty).Trim().ToLower();
            return await db.ThuongHieus.AnyAsync(x => x.tenThuongHieu.ToLower() == ten && (excludeId == null || x.maThuongHieu != excludeId), cancellationToken);
        }

        // hai Admin thêm/sửa cùng một tên song song: chỉ số duy nhất ở CSDL chặn bản thứ hai -> trả false như "tên đã tồn tại".
        private async Task<bool> TrySaveUniqueAsync(CancellationToken ct)
        {
            try
            {
                await db.SaveChangesAsync(ct);
                return true;
            }
            catch (DbUpdateException ex) when (ConcurrencyGuard.IsDuplicateKey(ex))
            {
                db.ChangeTracker.Clear();
                return false;
            }
        }

        // 5. xóa: kiểm tra "còn sản phẩm" và xóa nằm trong CÙNG một giao dịch Serializable (khóa khoảng trên chỉ số
        // maLoai/maThuongHieu), nên Admin khác không thể chèn sản phẩm vào giữa; khóa ngoại Restrict là lưới an toàn cuối.
        public Task<bool> DeleteLoaiTuiAsync(int maLoai, CancellationToken cancellationToken = default) =>
            DeleteCategoryAsync(async () =>
            {
                var loaiTui = await db.LoaiTuis.FindAsync([maLoai], cancellationToken);
                if (loaiTui == null) return false;
                if (await db.TuiXachs.AnyAsync(tx => tx.maLoai == maLoai, cancellationToken)) return false;
                db.LoaiTuis.Remove(loaiTui);
                await db.SaveChangesAsync(cancellationToken);
                return true;
            });

        public Task<bool> DeleteThuongHieuAsync(int maThuongHieu, CancellationToken cancellationToken = default) =>
            DeleteCategoryAsync(async () =>
            {
                var thuongHieu = await db.ThuongHieus.FindAsync([maThuongHieu], cancellationToken);
                if (thuongHieu == null) return false;
                if (await db.TuiXachs.AnyAsync(tx => tx.maThuongHieu == maThuongHieu, cancellationToken)) return false;
                db.ThuongHieus.Remove(thuongHieu);
                await db.SaveChangesAsync(cancellationToken);
                return true;
            });

        private async Task<bool> DeleteCategoryAsync(Func<Task<bool>> work)
        {
            try
            {
                return await ConcurrencyGuard.RunSerializableAsync(db, work, "Danh mục đang được cập nhật ở nơi khác, vui lòng thử lại.");
            }
            catch (DbUpdateException ex) when (ConcurrencyGuard.IsForeignKeyViolation(ex))
            {
                db.ChangeTracker.Clear();
                return false;
            }
        }
    }
}
