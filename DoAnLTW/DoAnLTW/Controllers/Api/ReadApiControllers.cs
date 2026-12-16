using DoAnLTW.Services;
using DoAnLTW.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace DoAnLTW.Controllers.Api;

[ApiController]
[Route("api/v1/products")]
[EnableRateLimiting("api-read")]
public class ProductsApiController(IReadApiService readApi) : ControllerBase
{
    /// <summary>Danh sách sản phẩm trong catalog, có lọc và phân trang.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(PageDto<ProductDto>), 200)]
    [ProducesResponseType(typeof(ProblemDetails), 400)]
    public async Task<IActionResult> List(int page = 1, int pageSize = 20, int? categoryId = null, int? brandId = null, string? q = null, string? sort = null, CancellationToken ct = default)
    {
        if (page is < 1 or > 100000 || pageSize is < 1 or > 50 || categoryId is <= 0 || brandId is <= 0 || q?.Length > 150 || sort is not (null or "newest" or "price-asc" or "price-desc" or "stock-desc"))
            return Problem(statusCode: 400, title: "Tham số không hợp lệ", detail: "page phải từ 1 đến 100000; pageSize từ 1 đến 50; mã bộ lọc dương; q tối đa 150 ký tự; sort là newest, price-asc, price-desc hoặc stock-desc.");
        return Ok(await readApi.GetProductsAsync(page, pageSize, categoryId, brandId, q, sort, ct));
    }

    /// <summary>Chi tiết công khai của một sản phẩm.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ProductDto), 200)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    public async Task<IActionResult> Detail(int id, CancellationToken ct)
    {
        var item = await readApi.GetProductAsync(id, ct);
        return item is null ? Problem(statusCode: 404, title: "Không tìm thấy sản phẩm") : Ok(item);
    }
}

[ApiController]
[Route("api/v1")]
[EnableRateLimiting("api-read")]
public class CatalogLookupsApiController(IReadApiService readApi) : ControllerBase
{
    /// <summary>Danh mục sản phẩm.</summary>
    [HttpGet("categories")]
    [ProducesResponseType(typeof(List<LookupDto>), 200)]
    public async Task<IActionResult> Categories(CancellationToken ct) => Ok(await readApi.GetCategoriesAsync(ct));

    /// <summary>Thương hiệu sản phẩm.</summary>
    [HttpGet("brands")]
    [ProducesResponseType(typeof(List<LookupDto>), 200)]
    public async Task<IActionResult> Brands(CancellationToken ct) => Ok(await readApi.GetBrandsAsync(ct));
}

[ApiController]
[Authorize]
[Route("api/v1/orders/mine")]
[EnableRateLimiting("api-read")]
public class MyOrdersApiController(IReadApiService readApi, ICurrentCustomerService currentCustomer) : ControllerBase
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
        return Ok(await readApi.GetCustomerOrdersAsync(customerId.Value, page, pageSize, ct));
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
        var item = await readApi.GetCustomerOrderAsync(customerId.Value, id, ct);
        return item is null ? Problem(statusCode: 404, title: "Không tìm thấy đơn hàng") : Ok(item);
    }
}
