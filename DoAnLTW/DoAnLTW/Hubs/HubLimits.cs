using Microsoft.AspNetCore.SignalR;

namespace DoAnLTW.Hubs;

/// <summary>
/// giới hạn tường minh cho SignalR (WebSocket) để một kết nối không làm tràn bộ nhớ hay giữ kết nối chết.
/// Giá trị mặc định nằm ở đây; ghi đè qua IConfiguration mục "SignalR" (SignalR:MaximumReceiveMessageSize...).
/// </summary>
public static class HubLimits
{
    public const string SectionName = "SignalR";

    public const long DefaultMaxReceiveBytes = 8 * 1024;          // mặc định của ASP.NET là 32 KB
    public const int DefaultParallelInvocations = 1;
    public static readonly TimeSpan DefaultKeepAlive = TimeSpan.FromSeconds(15);
    public static readonly TimeSpan DefaultClientTimeout = TimeSpan.FromSeconds(30);
    public static readonly TimeSpan DefaultHandshakeTimeout = TimeSpan.FromSeconds(15);

    public static void Apply(HubOptions options, IConfiguration config, bool isDevelopment)
    {
        var s = config.GetSection(SectionName);
        options.MaximumReceiveMessageSize = s.GetValue("MaximumReceiveMessageSize", DefaultMaxReceiveBytes);
        options.MaximumParallelInvocationsPerClient = s.GetValue("MaximumParallelInvocationsPerClient", DefaultParallelInvocations);
        options.EnableDetailedErrors = isDevelopment;
        options.KeepAliveInterval = TimeSpan.FromSeconds(s.GetValue("KeepAliveSeconds", DefaultKeepAlive.TotalSeconds));
        options.ClientTimeoutInterval = TimeSpan.FromSeconds(s.GetValue("ClientTimeoutSeconds", DefaultClientTimeout.TotalSeconds));
        options.HandshakeTimeout = TimeSpan.FromSeconds(s.GetValue("HandshakeTimeoutSeconds", DefaultHandshakeTimeout.TotalSeconds));
    }
}
