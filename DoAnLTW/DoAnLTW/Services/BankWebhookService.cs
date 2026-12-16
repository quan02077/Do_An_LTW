using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using DoAnLTW.Constants;
using DoAnLTW.Data;
using DoAnLTW.Models;
using Microsoft.EntityFrameworkCore;

namespace DoAnLTW.Services;

public sealed record BankWebhookPayload(
    string TransactionId,
    decimal Amount,
    string Description,
    DateTimeOffset? OccurredAt = null);

public sealed record BankWebhookProcessResult(
    int StatusCode,
    string Outcome,
    string Message,
    int? MatchedOrderId = null);

public interface IBankWebhookService
{
    Task<BankWebhookProcessResult> ProcessSignedAsync(string rawBody, string? timestampHeader, string? signatureHeader, CancellationToken ct = default);
    Task<BankWebhookProcessResult> ProcessPayloadAsync(BankWebhookPayload payload, CancellationToken ct = default);
    Task<IReadOnlyList<GiaoDichNganHang>> GetRecentTransactionsAsync(string? statusFilter = null, int take = 100, CancellationToken ct = default);
    Task<bool> MarkResolvedAsync(int transactionId, CancellationToken ct = default);
}

public class BankWebhookService(
    DbContext_TuiXach db,
    INotificationService notificationService,
    IConfiguration configuration,
    ILogger<BankWebhookService> logger,
    TimeProvider? timeProvider = null) : IBankWebhookService
{
    public const int MaxClockSkewSeconds = 300;
    public const string SecretConfigKey = "Payments:WebhookSecret";
    // cột SoTien là decimal(15,2) kèm CHECK > 0: số tiền ngoài khoảng này từng làm webhook đã ký hợp lệ trả 500 khi lưu.
    public const decimal MinAmount = 0.01m;
    public const decimal MaxAmount = 1_000_000_000_000m;

    private static readonly Regex OrderCodeRegex = new(@"\bBASAU\s*DH0*([0-9]{1,9})\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public static string ComputeSignature(string secret, long timestampUnixSeconds, string rawBody)
    {
        var signingInput = $"{timestampUnixSeconds}.{rawBody}";
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(signingInput));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    public static bool VerifySignature(string secret, long timestampUnixSeconds, string rawBody, string? providedSignature)
    {
        if (string.IsNullOrWhiteSpace(secret) || string.IsNullOrWhiteSpace(providedSignature))
            return false;

        var expected = ComputeSignature(secret, timestampUnixSeconds, rawBody);
        var actual = providedSignature.Trim().ToLowerInvariant();
        if (expected.Length != actual.Length) return false;

        return CryptographicOperations.FixedTimeEquals(
            Encoding.ASCII.GetBytes(expected),
            Encoding.ASCII.GetBytes(actual));
    }

    public static int? ExtractOrderId(string? description)
    {
        if (string.IsNullOrWhiteSpace(description)) return null;
        var match = OrderCodeRegex.Match(description);
        if (!match.Success) return null;
        return int.TryParse(match.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var id) && id > 0
            ? id
            : null;
    }

    public async Task<BankWebhookProcessResult> ProcessSignedAsync(string rawBody, string? timestampHeader, string? signatureHeader, CancellationToken ct = default)
    {
        var secret = configuration[SecretConfigKey]?.Trim();
        if (string.IsNullOrWhiteSpace(secret))
            return new BankWebhookProcessResult(StatusCodes.Status503ServiceUnavailable, "unconfigured", "Webhook thanh toán chưa được cấu hình khóa bí mật.");

        if (string.IsNullOrWhiteSpace(timestampHeader) ||
            !long.TryParse(timestampHeader.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var ts))
        {
            return new BankWebhookProcessResult(StatusCodes.Status401Unauthorized, "invalid_timestamp", "Thiếu hoặc sai định dạng X-Webhook-Timestamp.");
        }

        var nowUtc = (timeProvider ?? TimeProvider.System).GetUtcNow();
        var skew = Math.Abs(nowUtc.ToUnixTimeSeconds() - ts);
        if (skew > MaxClockSkewSeconds)
        {
            return new BankWebhookProcessResult(StatusCodes.Status401Unauthorized, "replay_rejected", "Timestamp webhook đã quá hạn (±5 phút).");
        }

        if (!VerifySignature(secret, ts, rawBody ?? string.Empty, signatureHeader))
        {
            return new BankWebhookProcessResult(StatusCodes.Status401Unauthorized, "invalid_signature", "Chữ ký HMAC-SHA256 không hợp lệ.");
        }

        BankWebhookPayload? payload;
        try
        {
            payload = JsonSerializer.Deserialize<BankWebhookPayload>(rawBody ?? string.Empty, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });
        }
        catch (JsonException)
        {
            return new BankWebhookProcessResult(StatusCodes.Status400BadRequest, "invalid_json", "Nội dung JSON webhook không hợp lệ.");
        }

        if (payload is null || string.IsNullOrWhiteSpace(payload.TransactionId) || payload.Amount < MinAmount || payload.Amount > MaxAmount || decimal.Round(payload.Amount, 2) != payload.Amount || string.IsNullOrWhiteSpace(payload.Description))
        {
            return new BankWebhookProcessResult(StatusCodes.Status400BadRequest, "invalid_payload", "Thiếu mã giao dịch, số tiền hợp lệ hoặc nội dung chuyển khoản.");
        }

        return await ProcessPayloadAsync(payload, ct);
    }

    public async Task<BankWebhookProcessResult> ProcessPayloadAsync(BankWebhookPayload payload, CancellationToken ct = default)
    {
        if (payload is null || string.IsNullOrWhiteSpace(payload.TransactionId) || string.IsNullOrWhiteSpace(payload.Description))
            return new BankWebhookProcessResult(StatusCodes.Status400BadRequest, "invalid_payload", "Thiếu mã giao dịch hoặc nội dung chuyển khoản.");

        var txId = payload.TransactionId.Trim();
        var description = payload.Description.Trim();
        if (txId.Length > 100 || description.Length > 300)
            return new BankWebhookProcessResult(StatusCodes.Status400BadRequest, "invalid_payload", "Mã giao dịch tối đa 100 ký tự và nội dung chuyển khoản tối đa 300 ký tự.");

        if (payload.Amount < MinAmount || payload.Amount > MaxAmount || decimal.Round(payload.Amount, 2) != payload.Amount)
            return new BankWebhookProcessResult(StatusCodes.Status400BadRequest, "invalid_payload", "Số tiền giao dịch không hợp lệ.");

        var amount = payload.Amount;
        var nowVn = VietnamTime.GetNow(timeProvider);
        DateTime txTime;
        if (payload.OccurredAt.HasValue)
        {
            var occurredUtcYear = payload.OccurredAt.Value.UtcDateTime.Year;
            if (occurredUtcYear is < 1999 or > 2101)
                return new BankWebhookProcessResult(StatusCodes.Status400BadRequest, "invalid_payload", "Thời gian giao dịch không hợp lệ.");
            txTime = payload.OccurredAt.Value.ToOffset(TimeSpan.FromHours(7)).DateTime;
            if (txTime.Year is < 2000 or > 2100)
                return new BankWebhookProcessResult(StatusCodes.Status400BadRequest, "invalid_payload", "Thời gian giao dịch phải nằm trong khoảng năm 2000 đến 2100.");
        }
        else
        {
            txTime = nowVn;
        }

        var matchedOrderId = ExtractOrderId(description);

        (BankWebhookProcessResult Result, OrderNotification? Notification) outcome;
        try
        {
            outcome = await ConcurrencyGuard.RunSerializableAsync(db, async () =>
            {
                await ConcurrencyGuard.AppLockAsync(db, $"basau:bank-tx:{txId}", ct);
                if (matchedOrderId.HasValue)
                    await ConcurrencyGuard.LockOrderAsync(db, matchedOrderId.Value, ct);

                var existingTx = await db.GiaoDichNganHangs.AsNoTracking()
                    .SingleOrDefaultAsync(x => x.MaGiaoDich == txId, ct);
                if (existingTx is not null)
                {
                    return (new BankWebhookProcessResult(StatusCodes.Status200OK, "duplicate",
                        $"Giao dịch {txId} đã được xử lý trước đó.", existingTx.MaDH), (OrderNotification?)null);
                }

                var tx = new GiaoDichNganHang
                {
                    MaGiaoDich = txId,
                    MaDH = matchedOrderId,
                    SoTien = amount,
                    NoiDung = description,
                    ThoiGianGiaoDich = txTime,
                    NhanLuc = nowVn
                };

                OrderNotification? notify = null;
                BankWebhookProcessResult res;

                if (!matchedOrderId.HasValue)
                {
                    tx.TrangThaiXuLy = BankTransactionStatus.KhongKhopDon;
                    tx.GhiChuXuLy = "Không tìm thấy mã đơn theo mẫu BASAU DHxx trong nội dung chuyển khoản.";
                    res = new BankWebhookProcessResult(StatusCodes.Status200OK, "unmatched", tx.GhiChuXuLy);
                }
                else
                {
                    var order = await db.DonHangs.SingleOrDefaultAsync(d => d.maDH == matchedOrderId.Value, ct);
                    if (order is null)
                    {
                        tx.MaDH = null;
                        tx.TrangThaiXuLy = BankTransactionStatus.KhongKhopDon;
                        tx.GhiChuXuLy = $"Đơn hàng DH{matchedOrderId.Value:D2} không tồn tại.";
                        res = new BankWebhookProcessResult(StatusCodes.Status200OK, "unmatched", tx.GhiChuXuLy);
                    }
                    else if (order.trangThai == OrderStatus.DaHuy)
                    {
                        order.canHoanTien = true;
                        tx.TrangThaiXuLy = BankTransactionStatus.CanHoanTien;
                        tx.GhiChuXuLy = $"Đơn {order.MaHienThi} đã hủy/hết hạn nhưng nhận {amount:N0}đ. Cần hoàn tiền cho khách.";
                        OrderTimeline.Add(db, order.maDH, OrderTimelineEvent.CanHoanTien, tx.GhiChuXuLy);
                        res = new BankWebhookProcessResult(StatusCodes.Status200OK, "refund_required", tx.GhiChuXuLy, order.maDH);
                    }
                    else if (order.trangThaiThanhToan == PaymentStatus.DaThanhToan)
                    {
                        order.canHoanTien = true;
                        tx.TrangThaiXuLy = BankTransactionStatus.CanHoanTien;
                        tx.GhiChuXuLy = $"Đơn {order.MaHienThi} đã thanh toán trước đó nhưng nhận thêm giao dịch {amount:N0}đ. Cần hoàn tiền.";
                        OrderTimeline.Add(db, order.maDH, OrderTimelineEvent.CanHoanTien, tx.GhiChuXuLy);
                        res = new BankWebhookProcessResult(StatusCodes.Status200OK, "refund_required", tx.GhiChuXuLy, order.maDH);
                    }
                    else if (order.phuongThucThanhToan != PaymentMethod.ChuyenKhoan)
                    {
                        order.canXuLyThanhToan = true;
                        tx.TrangThaiXuLy = BankTransactionStatus.CanXuLyTay;
                        tx.GhiChuXuLy = $"Đơn {order.MaHienThi} chọn COD nhưng nhận chuyển khoản {amount:N0}đ. Cần xử lý tay.";
                        res = new BankWebhookProcessResult(StatusCodes.Status200OK, "manual_review", tx.GhiChuXuLy, order.maDH);
                    }
                    else if (amount != order.tongTien)
                    {
                        order.canXuLyThanhToan = true;
                        tx.TrangThaiXuLy = BankTransactionStatus.CanXuLyTay;
                        tx.GhiChuXuLy = $"Số tiền không khớp cho {order.MaHienThi}: nhận {amount:N0}đ, cần {order.tongTien:N0}đ. Cần xử lý tay.";
                        res = new BankWebhookProcessResult(StatusCodes.Status200OK, "manual_review", tx.GhiChuXuLy, order.maDH);
                    }
                    else if (order.trangThai != OrderStatus.ChoDuyet)
                    {
                        order.canXuLyThanhToan = true;
                        tx.TrangThaiXuLy = BankTransactionStatus.CanXuLyTay;
                        tx.GhiChuXuLy = $"Đơn {order.MaHienThi} đang ở trạng thái '{order.trangThai}'. Cần xử lý tay.";
                        res = new BankWebhookProcessResult(StatusCodes.Status200OK, "manual_review", tx.GhiChuXuLy, order.maDH);
                    }
                    else
                    {
                        var claimed = await ClaimOrderPaidAsync(order, nowVn, ct);
                        if (!claimed)
                        {
                            order.canHoanTien = true;
                            tx.TrangThaiXuLy = BankTransactionStatus.CanHoanTien;
                            tx.GhiChuXuLy = $"Đơn {order.MaHienThi} vừa thay đổi trạng thái trong lúc đối soát. Cần kiểm tra hoàn tiền.";
                            OrderTimeline.Add(db, order.maDH, OrderTimelineEvent.CanHoanTien, tx.GhiChuXuLy);
                            res = new BankWebhookProcessResult(StatusCodes.Status200OK, "refund_required", tx.GhiChuXuLy, order.maDH);
                        }
                        else
                        {
                            tx.TrangThaiXuLy = BankTransactionStatus.DaKhop;
                            tx.GhiChuXuLy = $"Tự động xác nhận thanh toán cho {order.MaHienThi}.";
                            OrderTimeline.Add(db, order.maDH, OrderTimelineEvent.DaThanhToan, "Hệ thống tự xác nhận qua webhook ngân hàng.");
                            res = new BankWebhookProcessResult(StatusCodes.Status200OK, "matched", tx.GhiChuXuLy, order.maDH);
                            notify = new OrderNotification(order.maDH, order.MaHienThi, order.maKH, order.tenNguoiNhan, order.tongTien, order.ngayDat, order.trangThai);
                        }
                    }
                }

                db.GiaoDichNganHangs.Add(tx);
                try
                {
                    await db.SaveChangesAsync(ct);
                }
                catch (DbUpdateException ex) when (ConcurrencyGuard.IsDuplicateKey(ex))
                {
                    db.ChangeTracker.Clear();
                    return (new BankWebhookProcessResult(StatusCodes.Status200OK, "duplicate",
                        $"Giao dịch {txId} đã được ghi nhận đồng thời.", matchedOrderId), (OrderNotification?)null);
                }

                return (res, notify);
            }, "Hệ thống đối soát đang bận, vui lòng thử lại.", ct: ct);
        }
        catch (InvalidOperationException ex)
        {
            logger.LogWarning(ex, "Webhook giao dịch {TxId} gặp xung đột đồng thời.", txId);
            return new BankWebhookProcessResult(StatusCodes.Status409Conflict, "conflict", ex.Message, matchedOrderId);
        }

        if (outcome.Notification is not null)
        {
            await notificationService.NotifyOrderStatusChangedAsync(outcome.Notification, ct);
        }

        return outcome.Result;
    }

    private async Task<bool> ClaimOrderPaidAsync(DonHang order, DateTime nowVn, CancellationToken ct)
    {
        if (db.Database.IsSqlServer())
        {
            var rows = await db.Database.ExecuteSqlInterpolatedAsync($@"
                UPDATE DonHangs
                SET trangThaiThanhToan = {PaymentStatus.DaThanhToan}, ngayThanhToan = {nowVn}
                WHERE maDH = {order.maDH}
                  AND trangThai = {OrderStatus.ChoDuyet}
                  AND trangThaiThanhToan IN ({PaymentStatus.ChuaThanhToan}, {PaymentStatus.ChoXacNhan})", ct);
            if (rows == 1)
            {
                db.Entry(order).State = EntityState.Detached;
                return true;
            }
            return false;
        }

        if (order.trangThai != OrderStatus.ChoDuyet ||
            (order.trangThaiThanhToan != PaymentStatus.ChuaThanhToan && order.trangThaiThanhToan != PaymentStatus.ChoXacNhan))
            return false;

        order.trangThaiThanhToan = PaymentStatus.DaThanhToan;
        order.ngayThanhToan = nowVn;
        return true;
    }

    public async Task<IReadOnlyList<GiaoDichNganHang>> GetRecentTransactionsAsync(string? statusFilter = null, int take = 100, CancellationToken ct = default)
    {
        var query = db.GiaoDichNganHangs.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(statusFilter) && statusFilter != "all")
            query = query.Where(x => x.TrangThaiXuLy == statusFilter);

        return await query
            .OrderByDescending(x => x.NhanLuc)
            .ThenByDescending(x => x.Id)
            .Take(Math.Clamp(take, 1, 200))
            .ToListAsync(ct);
    }

    public async Task<bool> MarkResolvedAsync(int transactionId, CancellationToken ct = default)
    {
        return await ConcurrencyGuard.RunSerializableAsync(db, async () =>
        {
            var tx = await db.GiaoDichNganHangs.SingleOrDefaultAsync(x => x.Id == transactionId, ct);
            if (tx is null) return false;
            tx.DaXuLyThuCong = true;
            if (tx.MaDH.HasValue)
            {
                await ConcurrencyGuard.LockOrderAsync(db, tx.MaDH.Value, ct);
                var order = await db.DonHangs.SingleOrDefaultAsync(d => d.maDH == tx.MaDH.Value, ct);
                if (order is not null)
                {
                    var unresolved = await db.GiaoDichNganHangs.AnyAsync(x => x.MaDH == tx.MaDH && x.Id != tx.Id
                        && x.TrangThaiXuLy == tx.TrangThaiXuLy && !x.DaXuLyThuCong, ct);
                    if (tx.TrangThaiXuLy == BankTransactionStatus.CanHoanTien && !unresolved) order.canHoanTien = false;
                    if (tx.TrangThaiXuLy == BankTransactionStatus.CanXuLyTay && !unresolved) order.canXuLyThanhToan = false;
                }
            }
            await db.SaveChangesAsync(ct);
            return true;
        }, "Giao dịch đang được cập nhật bởi người khác.", ct: ct);
    }
}
