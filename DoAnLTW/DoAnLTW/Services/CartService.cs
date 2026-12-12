using DoAnLTW.Data;
using DoAnLTW.Models;
using DoAnLTW.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace DoAnLTW.Services;

public interface ICartService
{
    Task<CartViewModel> GetAsync(int maKh, CancellationToken cancellationToken = default);
    Task<CartViewModel> AddAsync(int maKh, AddCartItemViewModel request, CancellationToken cancellationToken = default);
    Task<CartViewModel> UpdateAsync(int maKh, int maTui, UpdateCartItemViewModel request, CancellationToken cancellationToken = default);
    Task<CartViewModel> RemoveAsync(int maKh, int maTui, CancellationToken cancellationToken = default);
}

public class CartService(DbContext_TuiXach db, IProductPricingService pricingService) : ICartService
{
    public async Task<CartViewModel> GetAsync(int maKh, CancellationToken ct = default)
    {
        var cart = await GetOrCreateAsync(maKh, ct);
        await db.Entry(cart).Collection(x => x.ChiTietGioHangs).Query()
            .Include(x => x.TuiXach).ThenInclude(x => x!.HinhAnhTuis)
            .Include(x => x.TuiXach).ThenInclude(x => x!.KhuyenMai)
            .LoadAsync(ct);

        var items = cart.ChiTietGioHangs.Select(x =>
        {
            var gia = pricingService.GetPrice(x.TuiXach!);
            return new CartItemViewModel(
                x.maTui,
                x.TuiXach!.tenTui,
                x.soLuong,
                gia.DonGiaApDung,
                gia.DonGiaApDung * x.soLuong,
                x.TuiXach.HinhAnhTuis.OrderBy(a => a.thuTu).FirstOrDefault()?.tenHinhAnh,
                x.TuiXach.soLuong);
        }).ToList();
        return new CartViewModel(items, items.Sum(x => x.SoLuong), items.Sum(x => x.ThanhTien));
    }

    private const string CartBusy = "Giỏ hàng đang được cập nhật ở nơi khác, vui lòng thử lại.";

    public async Task<CartViewModel> AddAsync(int maKh, AddCartItemViewModel request, CancellationToken ct = default)
    {
        EnsureValidQuantity(request.SoLuong);
        // mọi thao tác ghi giỏ của cùng một khách xếp hàng theo khóa khách: hai request "thêm cùng sản phẩm" song song
        // cộng dồn đủ (không mất cập nhật) và không vi phạm khóa chính ghép (maGioHang, maTui).
        await ConcurrencyGuard.RunSerializableAsync(db, async () =>
        {
            await ConcurrencyGuard.LockCustomerAsync(db, maKh, ct);
            var product = await db.TuiXachs.FindAsync([request.MaTui], ct) ?? throw new KeyNotFoundException("Không tìm thấy túi xách.");
            var cart = await GetOrCreateAsync(maKh, ct);
            var item = await db.ChiTietGioHangs.FindAsync([cart.maGioHang, request.MaTui], ct);
            var quantity = (item?.soLuong ?? 0) + request.SoLuong;
            EnsureValidQuantity(quantity);
            if (quantity > product.soLuong) throw new InvalidOperationException("Số lượng vượt quá tồn kho.");
            if (item is null)
            {
                db.ChiTietGioHangs.Add(new ChiTietGioHang { maGioHang = cart.maGioHang, maTui = request.MaTui, soLuong = request.SoLuong });
            }
            else
            {
                item.soLuong = quantity;
            }
            await SaveCartAsync(ct);
        }, CartBusy, ct: ct);
        return await GetAsync(maKh, ct);
    }

    public async Task<CartViewModel> UpdateAsync(int maKh, int maTui, UpdateCartItemViewModel request, CancellationToken ct = default)
    {
        EnsureValidQuantity(request.SoLuong);
        await ConcurrencyGuard.RunSerializableAsync(db, async () =>
        {
            await ConcurrencyGuard.LockCustomerAsync(db, maKh, ct);
            var cart = await GetOrCreateAsync(maKh, ct);
            var item = await db.ChiTietGioHangs.FindAsync([cart.maGioHang, maTui], ct) ?? throw new KeyNotFoundException("Sản phẩm không có trong giỏ.");
            var product = await db.TuiXachs.FindAsync([maTui], ct) ?? throw new KeyNotFoundException("Không tìm thấy túi xách.");
            if (request.SoLuong > product.soLuong) throw new InvalidOperationException("Số lượng vượt quá tồn kho.");
            item.soLuong = request.SoLuong;
            await SaveCartAsync(ct);
        }, CartBusy, ct: ct);
        return await GetAsync(maKh, ct);
    }

    public async Task<CartViewModel> RemoveAsync(int maKh, int maTui, CancellationToken ct = default)
    {
        await ConcurrencyGuard.RunSerializableAsync(db, async () =>
        {
            await ConcurrencyGuard.LockCustomerAsync(db, maKh, ct);
            var cart = await GetOrCreateAsync(maKh, ct);
            var item = await db.ChiTietGioHangs.FindAsync([cart.maGioHang, maTui], ct);
            if (item is not null)
            {
                db.ChiTietGioHangs.Remove(item);
                await SaveCartAsync(ct);
            }
        }, CartBusy, ct: ct);
        return await GetAsync(maKh, ct);
    }

    // sản phẩm bị Admin xóa đúng lúc khách thêm vào giỏ: khóa ngoại chặn dòng mồ côi, báo như "không tìm thấy".
    private async Task SaveCartAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ConcurrencyGuard.IsForeignKeyViolation(ex))
        {
            db.ChangeTracker.Clear();
            throw new KeyNotFoundException("Sản phẩm vừa bị gỡ khỏi cửa hàng.");
        }
    }

    // giới hạn trùng với [Range(1, 99)] trong ViewModel.
    private const int MaxQuantityPerItem = 99;

    // lớp bảo vệ thứ hai: service không tin dữ liệu đầu vào, kể cả khi controller quên kiểm tra ModelState.
    private static void EnsureValidQuantity(int soLuong)
    {
        if (soLuong < 1 || soLuong > MaxQuantityPerItem)
        {
            throw new InvalidOperationException($"Số lượng mỗi sản phẩm phải từ 1 đến {MaxQuantityPerItem}.");
        }
    }

    private async Task<GioHang> GetOrCreateAsync(int maKh, CancellationToken ct)
    {
        var cart = await db.GioHangs.SingleOrDefaultAsync(x => x.maKH == maKh, ct);
        if (cart is not null) return cart;

        cart = new GioHang { maKH = maKh };
        db.GioHangs.Add(cart);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ConcurrencyGuard.IsDuplicateKey(ex))
        {
            // hai request đầu tiên của khách cùng tạo giỏ: chỉ số duy nhất theo khách chặn bản thứ hai, dùng giỏ đã có.
            db.Entry(cart).State = EntityState.Detached;
            cart = await db.GioHangs.SingleAsync(x => x.maKH == maKh, ct);
        }
        return cart;
    }
}
