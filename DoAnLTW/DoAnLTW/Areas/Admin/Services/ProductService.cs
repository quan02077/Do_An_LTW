using System.Text.RegularExpressions;
using DoAnLTW.Data;
using DoAnLTW.ViewModels;
using DoAnLTW.Models;
using DoAnLTW.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace DoAnLTW.Areas.Admin.Services
{
    public interface IProductService
    {
        Task<ProductIndexViewModel> GetAllAsync(string? keyword, CancellationToken cancellationToken = default, int page = 1);
        Task<ProductFormViewModel?> GetByIdAsync(int maTui, CancellationToken cancellationToken = default);
        Task<ServiceResult> AddAsync(ProductFormViewModel model, CancellationToken cancellationToken = default);
        Task<ServiceResult> UpdateAsync(int maTui, ProductFormViewModel model, CancellationToken cancellationToken = default);
        Task<ServiceResult> DeleteAsync(int maTui, CancellationToken cancellationToken = default);
        Task PopulateFormOptionsAsync(ProductFormViewModel model, CancellationToken cancellationToken = default);
    }

    public class ProductService(DbContext_TuiXach db, IWebHostEnvironment env) : IProductService
    {
        private const string ImageFolder = "HinhAnh";
        private const long MaxImageBytes = 2 * 1024 * 1024; // 2MB
        private static readonly string[] AllowedExtensions = [".jpg", ".jpeg", ".png", ".webp"];

        // ảnh do trang quản trị tải lên luôn có tên bắt đầu bằng Guid 32 ký tự hex.
        // chỉ những file này mới được xóa khỏi ổ đĩa, ảnh mẫu (tui1_1.png...) dùng chung trong repo được giữ lại.
        private static readonly Regex UploadedFileName = new("^[0-9a-f]{32}", RegexOptions.Compiled);

        // 1. danh sách sản phẩm (có tìm theo tên)
        public async Task<ProductIndexViewModel> GetAllAsync(string? keyword, CancellationToken cancellationToken = default, int page = 1)
        {
            keyword = SearchText.Clean(keyword);   // từ khóa quá dài từng làm trang trả lỗi 500
            var query = db.TuiXachs.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(keyword))
            {
                var kw = keyword.Trim();
                query = query.Where(p => p.tenTui.Contains(kw));
            }

            var total = await query.CountAsync(cancellationToken);
            page = Math.Clamp(page, 1, Math.Max(1, (total + 14) / 15));
            var items = await query
                .OrderBy(p => p.maTui)
                .Skip((page - 1) * 15).Take(15)
                .Select(p => new ProductViewModel
            {
                MaTui = p.maTui,
                TenTui = p.tenTui,
                TenLoai = p.LoaiTui != null ? p.LoaiTui.tenLoai : "",
                TenThuongHieu = p.ThuongHieu != null ? p.ThuongHieu.tenThuongHieu : "",
                DonGia = p.donGia,
                SoLuong = p.soLuong,
                Badge = p.badge,
                HinhAnhChinh = p.HinhAnhTuis.Where(i => i.laAnhChinh).Select(i => i.tenHinhAnh).FirstOrDefault()
            }).ToListAsync(cancellationToken);

            return new ProductIndexViewModel
            {
                SanPhams = items,
                TotalResults = total,
                Page = page,
                Keyword = keyword
            };
        }

        // 2. lấy thông tin sản phẩm để sửa
        public async Task<ProductFormViewModel?> GetByIdAsync(int maTui, CancellationToken cancellationToken = default)
        {
            return await db.TuiXachs
                .Where(p => p.maTui == maTui)
                .Select(p => new ProductFormViewModel
                {
                    MaTui = p.maTui,
                    TenTui = p.tenTui,
                    MaLoai = p.maLoai,
                    MaThuongHieu = p.maThuongHieu,
                    DonGia = p.donGia,
                    SoLuong = p.soLuong,
                    MoTa = p.moTa,
                    Badge = p.badge,
                    DipTangIds = p.DipTangs.Select(d => d.Id).ToList(),
                    ChatLieu = p.ThongSo != null ? p.ThongSo.ChatLieu : null,
                    MauSac = p.ThongSo != null ? p.ThongSo.MauSac : null,
                    RongCm = p.ThongSo != null ? p.ThongSo.RongCm : null,
                    CaoCm = p.ThongSo != null ? p.ThongSo.CaoCm : null,
                    SauCm = p.ThongSo != null ? p.ThongSo.SauCm : null,
                    TrongLuongGram = p.ThongSo != null ? p.ThongSo.TrongLuongGram : null,
                    SoLuongGoc = p.soLuong,
                    RowVersion = p.RowVersion == null ? null : Convert.ToBase64String(p.RowVersion),
                    HinhAnhHienTai = p.HinhAnhTuis.Where(i => i.laAnhChinh).Select(i => i.tenHinhAnh).FirstOrDefault()
                })
                .FirstOrDefaultAsync(cancellationToken);
        }

        // 3. thêm sản phẩm mới
        public async Task<ServiceResult> AddAsync(ProductFormViewModel model, CancellationToken cancellationToken = default)
        {
            // kiểm tra ảnh TRƯỚC khi ghi CSDL để không tạo sản phẩm "mồ côi" khi ảnh không hợp lệ.
            var imageError = ValidateImage(model.FileHinhAnh);
            if (imageError != null) return ServiceResult.Fail(imageError, nameof(model.FileHinhAnh));

            var refError = await ValidateReferencesAsync(model, cancellationToken);
            if (refError != null) return refError;
            var occasions = await db.DipTangs.Where(d => model.DipTangIds.Contains(d.Id)).ToListAsync(cancellationToken);
            if (occasions.Count != model.DipTangIds.Distinct().Count()) return ServiceResult.Fail("Dịp tặng không hợp lệ.", nameof(model.DipTangIds));

            var p = new TuiXach
            {
                tenTui = model.TenTui.Trim(),
                maLoai = model.MaLoai,
                maThuongHieu = model.MaThuongHieu,
                donGia = model.DonGia,
                soLuong = model.SoLuong,
                moTa = model.MoTa,
                badge = model.Badge
            };
            foreach (var occasion in occasions) p.DipTangs.Add(occasion);
            p.ThongSo = ToSpecs(model);

            string? savedFile = null;
            if (HasFile(model.FileHinhAnh))
            {
                savedFile = await SaveImageAsync(model.FileHinhAnh!, cancellationToken);
                p.HinhAnhTuis.Add(new HinhAnhTui { tenHinhAnh = savedFile, laAnhChinh = true, thuTu = 1 });
            }

            try
            {
                db.TuiXachs.Add(p);
                await db.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException ex) when (ConcurrencyGuard.IsForeignKeyViolation(ex))
            {
                // loại túi/thương hiệu vừa bị Admin khác xóa: khóa ngoại từ chối thay vì để sản phẩm mồ côi.
                DeleteUploadedImage(savedFile);
                db.ChangeTracker.Clear();
                return ServiceResult.Fail("Loại túi hoặc thương hiệu vừa bị xóa bởi người khác. Vui lòng chọn lại.", nameof(model.MaLoai));
            }
            catch
            {
                // ghi CSDL thất bại thì dọn file vừa lưu để không để rác trên ổ đĩa.
                DeleteUploadedImage(savedFile);
                throw;
            }

            return ServiceResult.Ok();
        }

        // 4. cập nhật sản phẩm
        public async Task<ServiceResult> UpdateAsync(int maTui, ProductFormViewModel model, CancellationToken cancellationToken = default)
        {
            var imageError = ValidateImage(model.FileHinhAnh);
            if (imageError != null) return ServiceResult.Fail(imageError, nameof(model.FileHinhAnh));

            var refError = await ValidateReferencesAsync(model, cancellationToken);
            if (refError != null) return refError;
            var occasions = await db.DipTangs.Where(d => model.DipTangIds.Contains(d.Id)).ToListAsync(cancellationToken);
            if (occasions.Count != model.DipTangIds.Distinct().Count()) return ServiceResult.Fail("Dịp tặng không hợp lệ.", nameof(model.DipTangIds));

            var p = await db.TuiXachs.Include(x => x.HinhAnhTuis).Include(x => x.DipTangs).Include(x => x.ThongSo).FirstOrDefaultAsync(x => x.maTui == maTui, cancellationToken);
            if (p == null) return ServiceResult.Fail("Không tìm thấy sản phẩm.");

            // khóa lạc quan: dòng đã đổi kể từ lúc admin mở form (khách đặt/hủy đơn, người khác sửa) thì từ chối lưu.
            if (TryDecodeRowVersion(model.RowVersion) is { } formVersion)
            {
                if (p.RowVersion is not null && !p.RowVersion.AsSpan().SequenceEqual(formVersion))
                {
                    return ServiceResult.Fail(ProductConflictMessage);
                }
                db.Entry(p).Property(x => x.RowVersion).OriginalValue = formVersion;
            }

            // chống ghi đè tồn kho: giữa lúc admin mở form và bấm lưu, khách có thể đã đặt/hủy đơn làm tồn kho đổi.
            // - admin KHÔNG sửa ô tồn kho (giá trị gửi lên = giá trị lúc mở form): giữ nguyên tồn kho hiện tại trong CSDL.
            // - admin CÓ sửa ô tồn kho nhưng CSDL cũng vừa đổi: báo xung đột, để admin xem lại số mới rồi lưu lần nữa.
            var keepCurrentStock = false;
            if (model.SoLuongGoc.HasValue && model.SoLuongGoc.Value != p.soLuong)
            {
                if (model.SoLuong != model.SoLuongGoc.Value)
                {
                    return ServiceResult.Fail(
                        $"Tồn kho vừa thay đổi trong lúc bạn chỉnh sửa (hiện còn {p.soLuong}). Hãy kiểm tra lại số lượng rồi lưu lần nữa.",
                        nameof(model.SoLuong));
                }

                keepCurrentStock = true;
            }

            p.tenTui = model.TenTui.Trim();
            p.maLoai = model.MaLoai;
            p.maThuongHieu = model.MaThuongHieu;
            p.donGia = model.DonGia;
            if (!keepCurrentStock) p.soLuong = model.SoLuong;
            p.moTa = model.MoTa;
            p.badge = model.Badge;
            p.DipTangs.Clear();
            foreach (var occasion in occasions) p.DipTangs.Add(occasion);
            var specs = ToSpecs(model);
            if (specs is null && p.ThongSo is not null) db.ThongSoTuis.Remove(p.ThongSo);
            else if (specs is not null)
            {
                p.ThongSo ??= new ThongSoTui();
                p.ThongSo.ChatLieu = specs.ChatLieu;
                p.ThongSo.MauSac = specs.MauSac;
                p.ThongSo.RongCm = specs.RongCm;
                p.ThongSo.CaoCm = specs.CaoCm;
                p.ThongSo.SauCm = specs.SauCm;
                p.ThongSo.TrongLuongGram = specs.TrongLuongGram;
            }

            string? savedFile = null;
            string? oldFile = null;
            if (HasFile(model.FileHinhAnh))
            {
                savedFile = await SaveImageAsync(model.FileHinhAnh!, cancellationToken);

                var img = p.HinhAnhTuis.FirstOrDefault(i => i.laAnhChinh);
                if (img != null)
                {
                    oldFile = img.tenHinhAnh;
                    img.tenHinhAnh = savedFile;
                }
                else
                {
                    p.HinhAnhTuis.Add(new HinhAnhTui { maTui = p.maTui, tenHinhAnh = savedFile, laAnhChinh = true, thuTu = 1 });
                }
            }

            try
            {
                await db.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException ex) when (ConcurrencyGuard.IsForeignKeyViolation(ex))
            {
                DeleteUploadedImage(savedFile);
                db.ChangeTracker.Clear();
                return ServiceResult.Fail("Loại túi hoặc thương hiệu vừa bị xóa bởi người khác. Vui lòng chọn lại.", nameof(model.MaLoai));
            }
            catch (DbUpdateConcurrencyException)
            {
                // có đơn vừa đặt/hủy ngay giữa lúc đọc và lưu: không ghi đè, báo admin tải lại trang.
                DeleteUploadedImage(savedFile);
                return ServiceResult.Fail(ProductConflictMessage);
            }
            catch
            {
                DeleteUploadedImage(savedFile);
                throw;
            }

            // chỉ xóa ảnh cũ SAU khi CSDL đã lưu thành công tên ảnh mới.
            DeleteUploadedImage(oldFile);
            return ServiceResult.Ok();
        }

        internal const string ProductConflictMessage =
            "Sản phẩm vừa được thay đổi bởi người khác (ví dụ có đơn vừa đặt), vui lòng tải lại trang rồi sửa lại.";

        private static ThongSoTui? ToSpecs(ProductFormViewModel model) =>
            string.IsNullOrWhiteSpace(model.ChatLieu) && string.IsNullOrWhiteSpace(model.MauSac) &&
            model.RongCm is null && model.CaoCm is null && model.SauCm is null && model.TrongLuongGram is null
                ? null
                : new ThongSoTui
                {
                    ChatLieu = model.ChatLieu?.Trim(), MauSac = model.MauSac?.Trim(),
                    RongCm = model.RongCm, CaoCm = model.CaoCm, SauCm = model.SauCm,
                    TrongLuongGram = model.TrongLuongGram
                };

        private static byte[]? TryDecodeRowVersion(string? value)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;
            try { return Convert.FromBase64String(value); }
            catch (FormatException) { return null; }
        }

        // 5. xóa sản phẩm
        public async Task<ServiceResult> DeleteAsync(int maTui, CancellationToken cancellationToken = default)
        {
            // kiểm tra "đã có đơn" và xóa nằm trong CÙNG một giao dịch Serializable (và khóa ghi dòng sản phẩm, cùng thứ tự khóa với
            // đặt hàng): khách không thể đặt đơn chứa sản phẩm này giữa chừng. Khóa ngoại Restrict của chi tiết đơn là lưới an toàn cuối.
            List<string> imageFiles = [];
            ServiceResult result;
            try
            {
                result = await ConcurrencyGuard.RunSerializableAsync(db, async () =>
                {
                    await ConcurrencyGuard.LockProductsAsync(db, [maTui], cancellationToken);
                    var p = await db.TuiXachs.Include(x => x.HinhAnhTuis).FirstOrDefaultAsync(x => x.maTui == maTui, cancellationToken);
                    if (p == null) return ServiceResult.Fail("Không tìm thấy sản phẩm.");

                    // chi tiết đơn hàng là chứng từ bán hàng: không được xóa, nên sản phẩm cũng không được xóa.
                    if (await db.ChiTietDonHangs.AnyAsync(x => x.maTui == maTui, cancellationToken))
                    {
                        return ServiceResult.Fail("Sản phẩm đã phát sinh đơn hàng, không thể xóa.");
                    }

                    imageFiles = p.HinhAnhTuis.Select(i => i.tenHinhAnh).ToList();

                    // giỏ hàng chỉ là dữ liệu tạm: gỡ sản phẩm khỏi mọi giỏ rồi mới xóa sản phẩm.
                    var cartItems = await db.ChiTietGioHangs.Where(x => x.maTui == maTui).ToListAsync(cancellationToken);
                    db.ChiTietGioHangs.RemoveRange(cartItems);
                    db.HinhAnhTuis.RemoveRange(p.HinhAnhTuis);
                    db.TuiXachs.Remove(p);
                    await db.SaveChangesAsync(cancellationToken);
                    return ServiceResult.Ok();
                }, "Sản phẩm đang được cập nhật ở nơi khác, vui lòng thử lại.", ct: cancellationToken);
            }
            catch (DbUpdateException ex) when (ConcurrencyGuard.IsForeignKeyViolation(ex))
            {
                db.ChangeTracker.Clear();
                return ServiceResult.Fail("Sản phẩm vừa phát sinh đơn hàng hoặc đang được sử dụng, không thể xóa.");
            }
            catch (InvalidOperationException ex) when (ex.InnerException is not null && ConcurrencyGuard.IsTransient(ex.InnerException))
            {
                return ServiceResult.Fail(ex.Message);
            }

            if (result.Success)
            {
                foreach (var file in imageFiles)
                {
                    DeleteUploadedImage(file);
                }
            }

            return result;
        }

        // 6. nap danh sach loai tui va thuong hieu cho form them / sua
        public async Task PopulateFormOptionsAsync(ProductFormViewModel model, CancellationToken cancellationToken = default)
        {
            model.LoaiTuiOptions = await db.LoaiTuis
                .Select(lt => new SelectListItem { Value = lt.maLoai.ToString(), Text = lt.tenLoai })
                .ToListAsync(cancellationToken);

            model.ThuongHieuOptions = await db.ThuongHieus
                .Select(th => new SelectListItem { Value = th.maThuongHieu.ToString(), Text = th.tenThuongHieu })
                .ToListAsync(cancellationToken);
            model.DipTangOptions = await db.DipTangs.OrderBy(x => x.Id)
                .Select(x => new SelectListItem { Value = x.Id.ToString(), Text = x.Ten })
                .ToListAsync(cancellationToken);
        }

        private static bool HasFile(IFormFile? file) => file != null && file.Length > 0;

        // trả về thông báo lỗi, hoặc null nếu ảnh hợp lệ (không chọn ảnh cũng là hợp lệ).
        // loại túi và thương hiệu phải có thật: form chỉ kiểm tra "đã chọn", không kiểm tra mã có tồn tại,
        // nên mã giả (0, âm, 9999) từng làm vỡ khóa ngoại và trả lỗi 500.
        private async Task<ServiceResult?> ValidateReferencesAsync(ProductFormViewModel model, CancellationToken cancellationToken)
        {
            if (!await db.LoaiTuis.AnyAsync(x => x.maLoai == model.MaLoai, cancellationToken))
            {
                return ServiceResult.Fail("Loại túi không tồn tại. Vui lòng chọn lại.", nameof(model.MaLoai));
            }

            if (!await db.ThuongHieus.AnyAsync(x => x.maThuongHieu == model.MaThuongHieu, cancellationToken))
            {
                return ServiceResult.Fail("Thương hiệu không tồn tại. Vui lòng chọn lại.", nameof(model.MaThuongHieu));
            }

            return null;
        }

        private static string? ValidateImage(IFormFile? file)
        {
            if (!HasFile(file)) return null;

            var extension = Path.GetExtension(file!.FileName).ToLowerInvariant();
            if (!AllowedExtensions.Contains(extension))
            {
                return "Chỉ chấp nhận ảnh định dạng .jpg, .jpeg, .png hoặc .webp.";
            }

            if (file.Length > MaxImageBytes)
            {
                return "Dung lượng ảnh tối đa là 2MB.";
            }

            if (!HasValidSignature(file, extension))
            {
                return $"Nội dung tệp không phải ảnh hợp lệ (không khớp định dạng {extension}).";
            }

            return null;
        }

        // kiểm tra "chữ ký" ở đầu tệp để chắc đây thật sự là ảnh, không phải tệp khác (html, exe...) chỉ đổi đuôi thành .png/.jpg
        private static bool HasValidSignature(IFormFile file, string extension)
        {
            Span<byte> head = stackalloc byte[12];
            using var stream = file.OpenReadStream();
            if (stream.ReadAtLeast(head, 12, throwOnEndOfStream: false) < 12) return false;

            return extension switch
            {
                ".png" => head[..8].SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }),
                ".jpg" or ".jpeg" => head[0] == 0xFF && head[1] == 0xD8 && head[2] == 0xFF,
                ".webp" => head[..4].SequenceEqual("RIFF"u8) && head[8..12].SequenceEqual("WEBP"u8),
                _ => false
            };
        }

        // lưu ảnh với tên mới = Guid + đuôi file; không dùng FileName gốc của client
        // (tên gốc có thể chứa ký tự lạ hoặc "../" để ghi file ra ngoài thư mục).
        private async Task<string> SaveImageAsync(IFormFile file, CancellationToken cancellationToken)
        {
            var folder = Path.Combine(env.WebRootPath, ImageFolder);
            Directory.CreateDirectory(folder);

            var fileName = $"{Guid.NewGuid():N}{Path.GetExtension(file.FileName).ToLowerInvariant()}";
            var path = Path.Combine(folder, fileName);

            await using var stream = new FileStream(path, FileMode.CreateNew);
            await file.CopyToAsync(stream, cancellationToken);
            return fileName;
        }

        private void DeleteUploadedImage(string? fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName) || !UploadedFileName.IsMatch(fileName)) return;

            var folder = Path.GetFullPath(Path.Combine(env.WebRootPath, ImageFolder)) + Path.DirectorySeparatorChar;
            var fullPath = Path.GetFullPath(Path.Combine(folder, fileName));

            // chặn xóa file nằm ngoài wwwroot/HinhAnh
            if (fullPath.StartsWith(folder, StringComparison.OrdinalIgnoreCase) && File.Exists(fullPath))
            {
                File.Delete(fullPath);
            }
        }
    }
}
