using System.Net;
using Microsoft.AspNetCore.HttpOverrides;

namespace DoAnLTW.Infrastructure;

/// <summary>
/// Cấu hình X-Forwarded-For/Proto khi chạy sau reverse proxy. Mặc định TẮT: header từ client bị bỏ qua,
/// rate limit theo IP dùng địa chỉ kết nối thật. Chỉ tin header từ các IP trong <c>ForwardedHeaders:KnownProxies</c>.
/// </summary>
public static class ForwardedHeadersSetup
{
    public const string SectionName = "ForwardedHeaders";

    /// <summary>Trả về null khi tính năng tắt hoặc bật nhưng không có proxy hợp lệ nào (không tin header bừa).</summary>
    public static ForwardedHeadersOptions? Build(IConfiguration configuration, ILogger? logger = null)
    {
        var section = configuration.GetSection(SectionName);
        if (!section.GetValue("Enabled", false)) return null;

        var raw = section.GetSection("KnownProxies").Get<string[]>() ?? [];
        var proxies = new List<IPAddress>();
        foreach (var entry in raw)
        {
            if (IPAddress.TryParse(entry?.Trim(), out var ip)) proxies.Add(ip);
            else logger?.LogWarning("ForwardedHeaders:KnownProxies chứa giá trị không phải IP hợp lệ: '{Value}' (bị bỏ qua).", entry);
        }
        if (proxies.Count == 0)
        {
            logger?.LogWarning("ForwardedHeaders:Enabled=true nhưng ForwardedHeaders:KnownProxies rỗng hoặc không có IP hợp lệ: " +
                "X-Forwarded-* sẽ bị BỎ QUA. Cần cấu hình KnownProxies là IP của reverse proxy.");
            return null;
        }

        var options = new ForwardedHeadersOptions
        {
            // Chỉ tin X-Forwarded-Proto khi cấu hình TrustProto=true (mặc định false).
            ForwardedHeaders = section.GetValue("TrustProto", false)
                ? ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
                : ForwardedHeaders.XForwardedFor,
            ForwardLimit = 1
        };
        // Mặc định ASP.NET tin loopback; xóa để chỉ tin đúng danh sách cấu hình.
        options.KnownProxies.Clear();
        options.KnownNetworks.Clear();
        foreach (var ip in proxies) options.KnownProxies.Add(ip);
        return options;
    }
}
