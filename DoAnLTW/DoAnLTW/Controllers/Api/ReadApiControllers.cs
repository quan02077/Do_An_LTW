using DoAnLTW.Data;
using DoAnLTW.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace DoAnLTW.Controllers.Api;

public record PageDto<T>(IReadOnlyList<T> Items, int Page, int PageSize, int Total);
public record ProductDto(int Id, string Name, int CategoryId, int BrandId, decimal ListPrice, decimal EffectivePrice, int Stock);
public record LookupDto(int Id, string Name);
public record OrderDto(int Id, DateTime PlacedAt, decimal Total, string Status, string PaymentStatus);

[ApiController]
[Route("api/v1/products")]
[EnableRateLimiting("api-read")]
public class ProductsApiController(DbContext_TuiXach db, IProductPricingService pricingService) : ControllerBase
{
    private ProductDto ToDto(DoAnLTW.Models.TuiXach product)
    {
        var price = pricingService.GetPrice(product);
        return new ProductDto(product.maTui, product.tenTui, product.maLoai, product.maThuongHieu,
            price.DonGiaGoc, price.DonGiaApDung, product.soLuong);
    }

    /// <summary>Danh sách sản phẩm trong catalog, có lọc và phân trang.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(PageDto<ProductDto>), 200)]
    [ProducesResponseType(typeof(ProblemDetails), 400)]
    public async Task<IActionResult> List(int page = 1, int pageSize = 20, int? categoryId = null, int? brandId = null, string? q = null, string? sort = null, CancellationToken ct = default)
    {
        if (page is < 1 or > 100000 || pageSize is < 1 or > 50 || categoryId is <= 0 || brandId is <= 0 || q?.Length > 150 || sort is not (null or "newest" or "price-asc" or "price-desc" or "stock-desc"))
            return Problem(statusCode: 400, title: "Tham số không hợp lệ", detail: "page phải từ 1 đến 100000; pageSize từ 1 đến 50; mã bộ lọc dương; q tối đa 150 ký tự; sort là newest, price-asc, price-desc hoặc stock-desc.");
        var query = db.TuiXachs.AsNoTracking();
        if (categoryId.HasValue) query = query.Where(x => x.maLoai == categoryId);
        if (brandId.HasValue) query = query.Where(x => x.maThuongHieu == brandId);
        if (!string.IsNullOrWhiteSpace(q)) { var term = q.Trim().ToLower(); query = query.Where(x => x.tenTui.ToLower().Contains(term)); }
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
        return Ok(new PageDto<ProductDto>(items, page, pageSize, total));
    }

    /// <summary>Chi tiết công khai của một sản phẩm.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ProductDto), 200)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    public async Task<IActionResult> Detail(int id, CancellationToken ct)
    {
        var item = await db.TuiXachs.AsNoTracking().Include(x => x.KhuyenMai).SingleOrDefaultAsync(x => x.maTui == id, ct);
        return item is null ? Problem(statusCode: 404, title: "Không tìm thấy sản phẩm") : Ok(ToDto(item));
    }
}

[ApiController]
[Route("api/v1")]
[EnableRateLimiting("api-read")]
public class CatalogLookupsApiController(DbContext_TuiXach db) : ControllerBase
{
    /// <summary>Danh mục sản phẩm.</summary>
    [HttpGet("categories")]
    [ProducesResponseType(typeof(List<LookupDto>), 200)]
    public async Task<IActionResult> Categories(CancellationToken ct) => Ok(await db.LoaiTuis.AsNoTracking().OrderBy(x => x.maLoai).Select(x => new LookupDto(x.maLoai, x.tenLoai)).ToListAsync(ct));

    /// <summary>Thương hiệu sản phẩm.</summary>
    [HttpGet("brands")]
    [ProducesResponseType(typeof(List<LookupDto>), 200)]
    public async Task<IActionResult> Brands(CancellationToken ct) => Ok(await db.ThuongHieus.AsNoTracking().OrderBy(x => x.maThuongHieu).Select(x => new LookupDto(x.maThuongHieu, x.tenThuongHieu)).ToListAsync(ct));
}

[ApiController]
[Authorize]
[Route("api/v1/orders/mine")]
[EnableRateLimiting("api-read")]
public class MyOrdersApiController(DbContext_TuiXach db, ICurrentCustomerService currentCustomer) : ControllerBase
{
    /// <summary>Đơn hàng của khách đang đăng nhập.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(PageDto<OrderDto>), 200)]
    [ProducesResponseType(typeof(ProblemDetails), 400)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> List(int page = 1, int pageSize = 20, CancellationToken ct = default)
    {
        if (page is < 1 or > 100000 || pageSize is < 1 or > 50) return Problem(statusCode: 400, title: "Tham số không hợp lệ", detail: "page phải từ 1 đến 100000 và pageSize từ 1 đến 50.");
        var customerId = await currentCustomer.GetCustomerIdAsync(ct);
        if (customerId is null) return Problem(statusCode: 403, title: "Tài khoản chưa có hồ sơ khách hàng");
        var query = db.DonHangs.AsNoTracking().Where(x => x.maKH == customerId);
        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(x => x.ngayDat).ThenByDescending(x => x.maDH).Skip((page - 1) * pageSize).Take(pageSize)
            .Select(x => new OrderDto(x.maDH, x.ngayDat, x.tongTien, x.trangThai, x.trangThaiThanhToan)).ToListAsync(ct);
        return Ok(new PageDto<OrderDto>(items, page, pageSize, total));
    }

    /// <summary>Chi tiết đơn hàng thuộc khách đang đăng nhập.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(OrderDto), 200)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> Detail(int id, CancellationToken ct)
    {
        var customerId = await currentCustomer.GetCustomerIdAsync(ct);
        if (customerId is null) return Problem(statusCode: 403, title: "Tài khoản chưa có hồ sơ khách hàng");
        var item = await db.DonHangs.AsNoTracking().Where(x => x.maKH == customerId && x.maDH == id)
            .Select(x => new OrderDto(x.maDH, x.ngayDat, x.tongTien, x.trangThai, x.trangThaiThanhToan)).SingleOrDefaultAsync(ct);
        return item is null ? Problem(statusCode: 404, title: "Không tìm thấy đơn hàng") : Ok(item);
    }
}
