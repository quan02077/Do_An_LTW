using System.Threading.RateLimiting;

namespace DoAnLTW.Infrastructure;

/// <summary>Phân vùng rate limit cho tra cứu đơn: chỉ request CÓ tham số tra cứu mới bị tính lượt.</summary>
public static class OrderTrackingRateLimit
{
    public static bool IsLookup(HttpRequest request) =>
        HttpMethods.IsPost(request.Method)
        || HasValue(request.Query["maDon"])
        || HasValue(request.Query["sdt"]);

    /// <summary>Tham số có mặt (kể cả chỉ gồm khoảng trắng) là một lượt tra cứu; chỉ giá trị rỗng hẳn mới miễn.</summary>
    private static bool HasValue(Microsoft.Extensions.Primitives.StringValues v) => !string.IsNullOrEmpty(v.ToString());

    public static RateLimitPartition<string> Partition(HttpContext httpContext) =>
        IsLookup(httpContext.Request)
            ? RateLimitPartition.GetSlidingWindowLimiter(
                httpContext.Connection.RemoteIpAddress?.ToString() ?? "anonymous",
                _ => new SlidingWindowRateLimiterOptions
                {
                    PermitLimit = 10, Window = TimeSpan.FromMinutes(10), SegmentsPerWindow = 5, QueueLimit = 0
                })
            : RateLimitPartition.GetNoLimiter("order-tracking-empty");
}
