using DoAnLTW.Constants;

namespace DoAnLTW.Services;

/// <summary>Quy tắc giữ hàng cho đơn chuyển khoản chưa thanh toán (cấu hình Orders:BankTransferHoldMinutes).</summary>
public static class PendingPayment
{
    public const string ConfigKey = "Orders:BankTransferHoldMinutes";
    public const int DefaultHoldMinutes = 30;
    public const int ConfirmationHoldHours = 24;

    /// <summary>Số phút giữ hàng; 0 = tắt tự hủy. Giá trị âm hoặc không đọc được thì dùng mặc định/0.</summary>
    public static int GetHoldMinutes(IConfiguration? configuration)
    {
        var raw = configuration?[ConfigKey];
        if (string.IsNullOrWhiteSpace(raw)) return DefaultHoldMinutes;
        if (!int.TryParse(raw, out var minutes)) return DefaultHoldMinutes;
        return Math.Clamp(minutes, 0, 24 * 60);
    }

    /// <summary>Hạn giữ hàng = ngày đặt + số phút giữ; null nếu đơn không thuộc diện giữ hàng có hạn.</summary>
    public static DateTime? HoldUntil(string phuongThuc, string trangThai, string trangThaiThanhToan, DateTime ngayDat, int holdMinutes) =>
        holdMinutes > 0 && phuongThuc == PaymentMethod.ChuyenKhoan && trangThai == OrderStatus.ChoDuyet &&
        trangThaiThanhToan == PaymentStatus.ChuaThanhToan
            ? ngayDat.AddMinutes(holdMinutes)
            : null;

    public static string Describe(int holdMinutes) =>
        holdMinutes > 0
            ? $"Với chuyển khoản, đơn được giữ hàng {holdMinutes} phút kể từ lúc đặt; quá hạn mà chưa báo chuyển khoản thì đơn tự hủy và hàng được trả lại kho."
            : "Đơn chuyển khoản hiện không tự hủy theo thời gian.";
}

/// <summary>Quét định kỳ các đơn chuyển khoản quá hạn thanh toán để hủy và hoàn kho.</summary>
public sealed class PendingPaymentExpiryService(
    IServiceScopeFactory scopes, TimeProvider timeProvider, IConfiguration configuration,
    ILogger<PendingPaymentExpiryService> logger) : BackgroundService
{
    public static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (PendingPayment.GetHoldMinutes(configuration) <= 0)
        {
            logger.LogInformation("Tự hủy đơn chuyển khoản quá hạn đang tắt ({Key}=0).", PendingPayment.ConfigKey);
            return;
        }

        using var timer = new PeriodicTimer(Interval, timeProvider);
        try
        {
            do
            {
                await SweepOnceAsync(stoppingToken);
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
    }

    /// <summary>Một vòng quét; mọi lỗi được ghi log để dịch vụ nền không làm sập host.</summary>
    public async Task<int> SweepOnceAsync(CancellationToken ct)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var orders = scope.ServiceProvider.GetRequiredService<IOrderService>();
            var count = await orders.ExpireUnpaidTransferOrdersAsync(VietnamTime.GetNow(timeProvider), ct);
            if (count > 0) logger.LogInformation("Đã tự hủy {Count} đơn chuyển khoản quá hạn thanh toán.", count);
            return count;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Lỗi khi quét đơn chuyển khoản quá hạn; sẽ thử lại ở vòng sau.");
            return 0;
        }
    }
}
