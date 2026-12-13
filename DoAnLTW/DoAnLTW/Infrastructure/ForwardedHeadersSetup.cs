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
    public static ForwardedHeadersOptions? Build(IConfiguration configuration)
    {
        var section = configuration.GetSection(SectionName);
        if (!section.GetValue("Enabled", false)) return null;

        var proxies = (section.GetSection("KnownProxies").Get<string[]>() ?? [])
            .Select(p => IPAddress.TryParse(p?.Trim(), out var ip) ? ip : null)
            .Where(ip => ip is not null)
            .Cast<IPAddress>()
            .ToList();
        if (proxies.Count == 0) return null;

        var options = new ForwardedHeadersOptions
        {
            ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto,
            ForwardLimit = 1
        };
        // Mặc định ASP.NET tin loopback; xóa để chỉ tin đúng danh sách cấu hình.
        options.KnownProxies.Clear();
        options.KnownNetworks.Clear();
        foreach (var ip in proxies) options.KnownProxies.Add(ip);
        return options;
    }
}
