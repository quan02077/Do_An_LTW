using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using DoAnLTW.Constants;
using DoAnLTW.Data;
using DoAnLTW.Models;
using Microsoft.EntityFrameworkCore;

namespace DoAnLTW.Services;

public record ReviewSummary(double Average, int Count, int[] Distribution);
public record ReviewItem(int Id, int CustomerId, string Name, int Stars, string? Content, DateTime Created);
public record ReviewPage(IReadOnlyList<ReviewItem> Items, int Page, int TotalPages);

public interface IReviewService
{
    Task<ReviewSummary> GetSummaryAsync(int maTui, CancellationToken ct = default);
    Task<ReviewPage> GetPageAsync(int maTui, int page, int pageSize = 5, CancellationToken ct = default);
    Task<bool> CanReviewAsync(int maKH, int maTui, CancellationToken ct = default);
    Task<DanhGia?> GetOwnAsync(int maKH, int maTui, CancellationToken ct = default);
    Task<ServiceResult> UpsertAsync(int maKH, int maTui, int soSao, string? noiDung, CancellationToken ct = default);
    Task<ServiceResult> DeleteAsync(int maKH, int maDG, CancellationToken ct = default);
    Task<ServiceResult> DeleteByStaffAsync(int maDG, CancellationToken ct = default);
}

public class ReviewService(DbContext_TuiXach db) : IReviewService
{
    private static readonly ConcurrentDictionary<int, Queue<DateTime>> Edits = new();

    public async Task<ReviewSummary> GetSummaryAsync(int maTui, CancellationToken ct = default)
    {
        var stars = await db.DanhGias.AsNoTracking().Where(x => x.maTui == maTui).Select(x => x.soSao).ToListAsync(ct);
        return new(stars.Count == 0 ? 0 : stars.Average(), stars.Count, Enumerable.Range(1, 5).Select(n => stars.Count(s => s == n)).ToArray());
    }

    public async Task<ReviewPage> GetPageAsync(int maTui, int page, int pageSize = 5, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 20);
        var query = db.DanhGias.AsNoTracking().Where(x => x.maTui == maTui);
        var count = await query.CountAsync(ct);
        var rows = await query.Include(x => x.KhachHang).OrderByDescending(x => x.ngayTao).ThenByDescending(x => x.maDG)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return new(rows.Select(x => new ReviewItem(x.maDG, x.maKH, ShortName(x.KhachHang?.hoTen), x.soSao, x.noiDung, x.ngayTao)).ToList(), page, Math.Max(1, (count + pageSize - 1) / pageSize));
    }

    private static string ShortName(string? name)
    {
        var words = (name ?? "Khách hàng").Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return words.Length == 0 ? "Khách hàng" : string.Join(' ', words.SkipLast(1).Append(words[^1][..1] + "***"));
    }

    public Task<bool> CanReviewAsync(int maKH, int maTui, CancellationToken ct = default) =>
        db.ChiTietDonHangs.AnyAsync(x => x.maTui == maTui && x.DonHang != null && x.DonHang.maKH == maKH && x.DonHang.trangThai == OrderStatus.HoanTat, ct);

    public Task<DanhGia?> GetOwnAsync(int maKH, int maTui, CancellationToken ct = default) =>
        db.DanhGias.AsNoTracking().FirstOrDefaultAsync(x => x.maKH == maKH && x.maTui == maTui, ct);

    public async Task<ServiceResult> UpsertAsync(int maKH, int maTui, int soSao, string? noiDung, CancellationToken ct = default)
    {
        if (soSao is < 1 or > 5) return ServiceResult.Fail("Số sao phải từ 1 đến 5.");
        if (noiDung?.Length > 1000) return ServiceResult.Fail("Nhận xét tối đa 1000 ký tự.");
        if (!await CanReviewAsync(maKH, maTui, ct)) return ServiceResult.Fail("Chỉ khách đã mua sản phẩm trong đơn hoàn tất mới được đánh giá.");
        var edits = Edits.GetOrAdd(maKH, _ => new Queue<DateTime>());
        lock (edits)
        {
            while (edits.Count > 0 && edits.Peek() < DateTime.UtcNow.AddMinutes(-1)) edits.Dequeue();
            if (edits.Count >= 5) return ServiceResult.Fail("Bạn thao tác quá nhanh, vui lòng thử lại sau một phút.");
            edits.Enqueue(DateTime.UtcNow);
        }
        var clean = Regex.Replace(noiDung?.Trim() ?? "", "<[^>]*>", "").Trim();
        var review = await db.DanhGias.FirstOrDefaultAsync(x => x.maKH == maKH && x.maTui == maTui, ct);
        if (review == null) db.DanhGias.Add(new DanhGia { maKH = maKH, maTui = maTui, soSao = soSao, noiDung = clean, ngayTao = VietnamTime.Now });
        else { review.soSao = soSao; review.noiDung = clean; }
        await db.SaveChangesAsync(ct);
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> DeleteAsync(int maKH, int maDG, CancellationToken ct = default)
    {
        var review = await db.DanhGias.FirstOrDefaultAsync(x => x.maDG == maDG && x.maKH == maKH, ct);
        if (review == null) return ServiceResult.Fail("Không tìm thấy đánh giá của bạn.");
        db.DanhGias.Remove(review);
        await db.SaveChangesAsync(ct);
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> DeleteByStaffAsync(int maDG, CancellationToken ct = default)
    {
        var review = await db.DanhGias.FindAsync([maDG], ct);
        if (review == null) return ServiceResult.Fail("Không tìm thấy đánh giá.");
        db.DanhGias.Remove(review);
        await db.SaveChangesAsync(ct);
        return ServiceResult.Ok();
    }
}
