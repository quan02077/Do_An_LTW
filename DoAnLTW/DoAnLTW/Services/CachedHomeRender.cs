using DoAnLTW.ViewModels;
using Microsoft.Extensions.Caching.Memory;

namespace DoAnLTW.Services;

// Cache only the user-independent view model. The view contains per-request antiforgery tokens.
public sealed class CachedHomeRender : IHomeRender
{
    private const string CacheKey = "home:index:view-model";
    private readonly HomeRender _inner;
    private readonly IMemoryCache _cache;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly TimeSpan _ttl;

    public CachedHomeRender(HomeRender inner, IMemoryCache cache,
        IHttpContextAccessor httpContextAccessor, IConfiguration configuration)
    {
        _inner = inner;
        _cache = cache;
        _httpContextAccessor = httpContextAccessor;
        _ttl = GetTtl(configuration);
    }

    public static TimeSpan GetTtl(IConfiguration configuration)
    {
        var seconds = configuration.GetValue<int?>("HomeCacheSeconds") ?? 45;
        return TimeSpan.FromSeconds(Math.Clamp(seconds, 0, 60));
    }

    public static bool CanCache(HttpContext? context) =>
        context is not null &&
        HttpMethods.IsGet(context.Request.Method) &&
        context.Request.Path == "/" &&
        !context.Request.QueryString.HasValue &&
        context.Request.Cookies.Count == 0 &&
        context.User.Identity?.IsAuthenticated != true;

    public Task<HomeIndexViewModel> GetAsync(CancellationToken ct = default)
    {
        if (_ttl == TimeSpan.Zero || !CanCache(_httpContextAccessor.HttpContext))
            return _inner.GetAsync(ct);

        return _cache.GetOrCreateAsync(CacheKey, entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = _ttl;
            return _inner.GetAsync(ct);
        })!;
    }
}
