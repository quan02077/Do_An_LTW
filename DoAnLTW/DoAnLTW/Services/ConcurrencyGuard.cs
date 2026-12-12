using System.Data;
using DoAnLTW.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace DoAnLTW.Services;

/// <summary>
/// Hạ tầng xử lý đồng thời dùng chung cho các luồng ghi nhạy cảm (đặt/hủy đơn, hoàn kho, ...):
/// giao dịch Serializable có thử lại giới hạn khi bị chọn làm nạn nhân deadlock, và các khóa ứng dụng
/// theo từng khách/đơn/sản phẩm để các giao dịch cùng đối tượng xếp hàng thay vì tranh nhau chuyển khóa.
/// </summary>
internal static class ConcurrencyGuard
{
    public const int MaxAttempts = 3;

    // 1205 deadlock victim, 1222 lock timeout, 3960/3961 snapshot update conflict.
    private static readonly int[] TransientSqlErrors = [1205, 1222, 3960, 3961];

    // 2601 duplicate key (unique index), 2627 unique/primary key constraint.
    private static readonly int[] DuplicateKeySqlErrors = [2601, 2627];

    public static bool IsTransient(Exception? ex)
    {
        for (var e = ex; e is not null; e = e.InnerException)
        {
            if (e is DbUpdateConcurrencyException) return true;
            if (e is SqlException sql && sql.Errors.Cast<SqlError>().Any(x => TransientSqlErrors.Contains(x.Number)))
                return true;
        }
        return false;
    }

    /// <summary>true khi lỗi do vi phạm ràng buộc duy nhất / khóa chính (có người khác vừa tạo cùng bản ghi).</summary>
    public static bool IsDuplicateKey(Exception? ex)
    {
        for (var e = ex; e is not null; e = e.InnerException)
        {
            if (e is SqlException sql && sql.Errors.Cast<SqlError>().Any(x => DuplicateKeySqlErrors.Contains(x.Number)))
                return true;
        }
        return false;
    }

    /// <summary>true khi lỗi do vi phạm khóa ngoại (547): bản ghi cha vừa bị xóa hoặc bản ghi con vừa được thêm.</summary>
    public static bool IsForeignKeyViolation(Exception? ex)
    {
        for (var e = ex; e is not null; e = e.InnerException)
        {
            if (e is SqlException sql && sql.Errors.Cast<SqlError>().Any(x => x.Number == 547)) return true;
        }
        return false;
    }

    /// <summary>
    /// Chạy <paramref name="work"/> trong một giao dịch Serializable. Nếu giao dịch thua cuộc đua (deadlock, timeout,
    /// xung đột đồng thời) thì rollback hoàn toàn, xóa ChangeTracker rồi thử lại tối đa <see cref="MaxAttempts"/> lần.
    /// Thông báo/email KHÔNG được gửi bên trong <paramref name="work"/>: người gọi gửi sau khi hàm này trả về.
    /// </summary>
    public static async Task<T> RunSerializableAsync<T>(
        DbContext_TuiXach db, Func<Task<T>> work, string exhaustedMessage,
        Func<int, Task>? delay = null, CancellationToken ct = default)
    {
        delay ??= attempt => Task.Delay(Random.Shared.Next(20, 81), ct);
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
                var result = await work();
                await transaction.CommitAsync(ct);
                return result;
            }
            catch (Exception ex) when (IsTransient(ex) && !ct.IsCancellationRequested)
            {
                // giao dịch đã được dispose (rollback) khi rời khối using; bỏ thực thể đã đọc dở rồi thử lại.
                db.ChangeTracker.Clear();
                if (attempt >= MaxAttempts) throw new InvalidOperationException(exhaustedMessage, ex);
                await delay(attempt);
            }
        }
    }

    public static Task RunSerializableAsync(
        DbContext_TuiXach db, Func<Task> work, string exhaustedMessage,
        Func<int, Task>? delay = null, CancellationToken ct = default) =>
        RunSerializableAsync<bool>(db, async () => { await work(); return true; }, exhaustedMessage, delay, ct);

    // Khóa ứng dụng theo giao dịch: tự nhả khi commit/rollback. Chỉ có nghĩa trên SQL Server (provider
    // bộ nhớ dùng trong test đơn vị không có đồng thời thật nên bỏ qua).
    private static async Task AppLockAsync(DbContext_TuiXach db, string resource, CancellationToken ct)
    {
        if (!db.Database.IsSqlServer()) return;
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"EXEC sp_getapplock @Resource = {resource}, @LockMode = N'Exclusive', @LockOwner = N'Transaction', @LockTimeout = 15000",
            ct);
    }

    public static Task LockCustomerAsync(DbContext_TuiXach db, int maKh, CancellationToken ct) =>
        AppLockAsync(db, $"basau:customer:{maKh}", ct);

    public static Task LockAccountAsync(DbContext_TuiXach db, int maTk, CancellationToken ct) =>
        AppLockAsync(db, $"basau:account:{maTk}", ct);

    public static Task LockOrderAsync(DbContext_TuiXach db, int maDh, CancellationToken ct) =>
        AppLockAsync(db, $"basau:order:{maDh}", ct);

    /// <summary>
    /// Giữ khóa ghi các dòng sản phẩm trước khi đọc để kiểm tồn kho. Đọc-rồi-ghi trong Serializable khiến hai giao dịch
    /// cùng giữ khóa đọc rồi cùng xin nâng lên khóa ghi (deadlock); lấy khóa ghi ngay từ đầu, theo thứ tự mã tăng dần,
    /// khiến chúng xếp hàng tuần tự.
    /// </summary>
    public static async Task LockProductsAsync(DbContext_TuiXach db, IEnumerable<int> maTuis, CancellationToken ct)
    {
        if (!db.Database.IsSqlServer()) return;
        var ids = maTuis.Distinct().OrderBy(x => x).ToList();
        if (ids.Count == 0) return;
        await db.TuiXachs.Where(x => ids.Contains(x.maTui))
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.soLuong, x => x.soLuong), ct);
    }
}

internal static class ConcurrencyMessages
{
    public const string CheckoutBusy =
        "Có nhiều khách đang đặt cùng sản phẩm nên đơn của bạn chưa được tạo. Giỏ hàng vẫn được giữ nguyên, vui lòng kiểm tra lại giỏ hàng rồi bấm đặt hàng lần nữa.";

    public const string OrderBusy =
        "Đơn hàng vừa được cập nhật bởi người khác. Vui lòng tải lại trang để xem trạng thái mới nhất.";
}

internal static class OrderMessages
{
    /// <summary>Dòng ghi chú hệ thống thêm vào đơn chuyển khoản bị tự hủy do quá hạn thanh toán.</summary>
    public const string AutoCancelNote = "Tự hủy do quá hạn thanh toán chuyển khoản";

    public const string ExpiredTransferConfirm =
        "Đơn đã quá hạn giữ hàng và đã được hủy. Nếu bạn đã chuyển tiền, hãy liên hệ shop để được hỗ trợ.";
}

/// <summary>Hoàn kho cho các dòng đơn bị hủy: khóa ghi sản phẩm trước (theo thứ tự mã) rồi cộng lại.</summary>
internal static class StockRestorer
{
    public static async Task RestoreAsync(DbContext_TuiXach db, IEnumerable<Models.ChiTietDonHang> details, CancellationToken ct)
    {
        var lines = details.ToList();
        await ConcurrencyGuard.LockProductsAsync(db, lines.Select(x => x.maTui), ct);
        var ids = lines.Select(x => x.maTui).Distinct().ToList();
        var products = await db.TuiXachs.Where(x => ids.Contains(x.maTui)).ToDictionaryAsync(x => x.maTui, ct);
        foreach (var line in lines)
        {
            if (products.TryGetValue(line.maTui, out var product)) product.soLuong += line.soLuong;
        }
    }
}

/// <summary>Giá/ưu đãi đã đổi so với lúc khách mở trang thanh toán: khách phải xác nhận lại số mới.</summary>
public sealed class PriceChangedException(string message) : InvalidOperationException(message);
