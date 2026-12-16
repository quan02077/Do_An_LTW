using DoAnLTW.Data;
using DoAnLTW.Models;
using DoAnLTW.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace DoAnLTW.Services;

public interface IReadApiService
{
    Task<PageDto<ProductDto>> GetProductsAsync(int page, int pageSize, int? categoryId, int? brandId,
        string? q, string? sort, CancellationToken ct);
    Task<ProductDto?> GetProductAsync(int id, CancellationToken ct);
    Task<List<LookupDto>> GetCategoriesAsync(CancellationToken ct);
    Task<List<LookupDto>> GetBrandsAsync(CancellationToken ct);
    Task<PageDto<OrderDto>> GetCustomerOrdersAsync(int customerId, int page, int pageSize, CancellationToken ct);
    Task<OrderDto?> GetCustomerOrderAsync(int customerId, int id, CancellationToken ct);
}

public sealed class ReadApiService(DbContext_TuiXach db, IProductPricingService pricingService) : IReadApiService
{
    private ProductDto ToDto(TuiXach product)
    {
        var price = pricingService.GetPrice(product);
        return new ProductDto(product.maTui, product.tenTui, product.maLoai, product.maThuongHieu,
            price.DonGiaGoc, price.DonGiaApDung, product.soLuong);
    }

    public async Task<PageDto<ProductDto>> GetProductsAsync(int page, int pageSize, int? categoryId, int? brandId,
        string? q, string? sort, CancellationToken ct)
    {
        var query = db.TuiXachs.AsNoTracking();
        if (categoryId.HasValue) query = query.Where(x => x.maLoai == categoryId);
        if (brandId.HasValue) query = query.Where(x => x.maThuongHieu == brandId);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim().ToLower();
            query = query.Where(x => x.tenTui.ToLower().Contains(term));
        }
        query = sort switch
        {
            "price-asc" => query.OrderBy(x => x.donGia).ThenBy(x => x.maTui),
            "price-desc" => query.OrderByDescending(x => x.donGia).ThenBy(x => x.maTui),
            "stock-desc" => query.OrderByDescending(x => x.soLuong).ThenBy(x => x.maTui),
            _ => query.OrderByDescending(x => x.maTui)
        };
        var total = await query.CountAsync(ct);
        var products = await query.Include(x => x.KhuyenMai).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        var items = products.Select(ToDto).ToList();
        return new PageDto<ProductDto>(items, page, pageSize, total);
    }

    public async Task<ProductDto?> GetProductAsync(int id, CancellationToken ct)
    {
        var item = await db.TuiXachs.AsNoTracking().Include(x => x.KhuyenMai).SingleOrDefaultAsync(x => x.maTui == id, ct);
        return item is null ? null : ToDto(item);
    }

    public Task<List<LookupDto>> GetCategoriesAsync(CancellationToken ct) =>
        db.LoaiTuis.AsNoTracking().OrderBy(x => x.maLoai)
            .Select(x => new LookupDto(x.maLoai, x.tenLoai)).ToListAsync(ct);

    public Task<List<LookupDto>> GetBrandsAsync(CancellationToken ct) =>
        db.ThuongHieus.AsNoTracking().OrderBy(x => x.maThuongHieu)
            .Select(x => new LookupDto(x.maThuongHieu, x.tenThuongHieu)).ToListAsync(ct);

    private IQueryable<DonHang> CustomerOrders(int customerId) =>
        db.DonHangs.AsNoTracking().Where(x => x.maKH == customerId);

    public async Task<PageDto<OrderDto>> GetCustomerOrdersAsync(int customerId, int page, int pageSize, CancellationToken ct)
    {
        var query = CustomerOrders(customerId);
        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(x => x.ngayDat).ThenByDescending(x => x.maDH)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(x => new OrderDto(x.maDH, x.ngayDat, x.tongTien, x.trangThai, x.trangThaiThanhToan))
            .ToListAsync(ct);
        return new PageDto<OrderDto>(items, page, pageSize, total);
    }

    public Task<OrderDto?> GetCustomerOrderAsync(int customerId, int id, CancellationToken ct) =>
        CustomerOrders(customerId).Where(x => x.maDH == id)
            .Select(x => new OrderDto(x.maDH, x.ngayDat, x.tongTien, x.trangThai, x.trangThaiThanhToan))
            .SingleOrDefaultAsync(ct);
}
