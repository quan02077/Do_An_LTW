using DoAnLTW.Data;
using DoAnLTW.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace DoAnLTW.Services;

public sealed class BagFinderInput
{
    public string? Occasion { get; set; }
    /// <summary>under500k | 500k-1m | 1m-2m | over2m | any</summary>
    public string? Budget { get; set; }
    /// <summary>cong-so | nang-dong | thanh-lich | da-tiec</summary>
    public string? Style { get; set; }
    /// <summary>dien-thoai | hang-ngay | laptop13 | laptop15</summary>
    public string? Carry { get; set; }
}

public sealed record BagMatch(int MaTui, string Ten, string Loai, decimal Gia, string Anh, int Diem, IReadOnlyList<string> LyDo);
public sealed record SearchSuggestion(int Id, string Name, string Category, decimal Price, string Image, string Url);

public interface IBagFinderService
{
    Task<IReadOnlyList<BagMatch>> FindAsync(BagFinderInput input, CancellationToken ct = default);
    Task<IReadOnlyList<SearchSuggestion>> SuggestAsync(string? query, CancellationToken ct = default);
    Task<List<DipTang>> GetOccasionsAsync(CancellationToken ct = default);
}

/// <summary>Gợi ý tìm kiếm và chấm điểm túi hợp bạn bằng quy tắc xác định (không dùng LLM), kèm lý do từng điểm cộng.</summary>
public sealed class BagFinderService(DbContext_TuiXach db, IMemoryCache cache) : IBagFinderService
{
    public Task<List<DipTang>> GetOccasionsAsync(CancellationToken ct = default) =>
        db.DipTangs.AsNoTracking().OrderBy(x => x.Ten).ToListAsync(ct);

    public const int MinQueryLength = 2;
    public const int MaxSuggestions = 8;

    private static readonly Dictionary<string, string[]> StyleCategories = new()
    {
        ["cong-so"] = ["Túi tote", "Túi đeo vai", "Balo"],
        ["nang-dong"] = ["Balo", "Túi đeo chéo"],
        ["thanh-lich"] = ["Túi đeo vai", "Túi tote", "Túi đeo chéo"],
        ["da-tiec"] = ["Clutch", "Túi dự tiệc"]
    };

    public static (decimal Min, decimal Max)? BudgetRange(string? budget) => budget switch
    {
        "under500k" => (0m, 499_999m),
        "500k-1m" => (500_000m, 1_000_000m),
        "1m-2m" => (1_000_001m, 2_000_000m),
        "over2m" => (2_000_001m, decimal.MaxValue),
        _ => null
    };

    public async Task<IReadOnlyList<SearchSuggestion>> SuggestAsync(string? query, CancellationToken ct = default)
    {
        var q = SearchText.Clean(query);
        if (q is null || q.Length < MinQueryLength) return [];
        var key = "search:suggest:" + q.ToLowerInvariant();
        if (cache.TryGetValue(key, out IReadOnlyList<SearchSuggestion>? cached) && cached is not null) return cached;
        var rows = await db.TuiXachs.AsNoTracking()
            .Where(x => x.tenTui.Contains(q) || x.ThuongHieu.tenThuongHieu.Contains(q) || x.LoaiTui.tenLoai.Contains(q))
            .OrderBy(x => x.tenTui).Take(MaxSuggestions)
            .Select(x => new { x.maTui, x.tenTui, Loai = x.LoaiTui.tenLoai, x.donGia,
                Anh = x.HinhAnhTuis.OrderBy(h => h.thuTu).Select(h => h.tenHinhAnh).FirstOrDefault() })
            .ToListAsync(ct);
        IReadOnlyList<SearchSuggestion> result = rows.Select(x => new SearchSuggestion(x.maTui, x.tenTui, x.Loai, x.donGia,
            CatalogService.ResolveImageUrl(x.Anh), $"/Catalog/Detail/{x.maTui}")).ToList();
        cache.Set(key, result, TimeSpan.FromSeconds(30));
        return result;
    }

    public async Task<IReadOnlyList<BagMatch>> FindAsync(BagFinderInput input, CancellationToken ct = default)
    {
        var products = await db.TuiXachs.AsNoTracking().Where(x => x.soLuong > 0)
            .Select(x => new { x.maTui, x.tenTui, Loai = x.LoaiTui.tenLoai, x.donGia,
                Dips = x.DipTangs.Select(d => d.Slug).ToList(), x.RongCm, x.CaoCm,
                Anh = x.HinhAnhTuis.OrderBy(h => h.thuTu).Select(h => h.tenHinhAnh).FirstOrDefault() })
            .ToListAsync(ct);
        var range = BudgetRange(input.Budget);
        StyleCategories.TryGetValue(input.Style ?? "", out var styleCats);
        var matches = new List<BagMatch>();
        foreach (var p in products)
        {
            var score = 0; var reasons = new List<string>();
            if (!string.IsNullOrEmpty(input.Occasion) && p.Dips.Contains(input.Occasion)) { score += 30; reasons.Add("Phù hợp dịp bạn chọn"); }
            if (range is { } r)
            {
                if (p.donGia >= r.Min && p.donGia <= r.Max) { score += 30; reasons.Add("Nằm trong ngân sách"); }
                else if (p.donGia > r.Max && r.Max != decimal.MaxValue && p.donGia <= r.Max * 1.2m) { score += 10; reasons.Add("Vượt ngân sách không quá 20%"); }
                else score -= 30;
            }
            if (styleCats is not null && styleCats.Contains(p.Loai)) { score += 25; reasons.Add($"Kiểu {p.Loai.ToLowerInvariant()} hợp phong cách"); }
            switch (input.Carry)
            {
                case "laptop13" or "laptop15":
                    var (needW, needH) = input.Carry == "laptop13" ? (32m, 24m) : (36m, 28m);
                    if (p.RongCm is { } w && p.CaoCm is { } h)
                    {
                        if (w >= needW && h >= needH) { score += 15; reasons.Add($"Kích thước {w:0.#}×{h:0.#} cm đủ đựng laptop"); }
                        else { score -= 20; reasons.Add("Kích thước có thể không đủ đựng laptop"); }
                    }
                    else reasons.Add("Chưa có thông số kích thước để kiểm tra laptop");
                    break;
                case "hang-ngay":
                    if (p.RongCm is >= 28) { score += 10; reasons.Add("Đủ rộng cho đồ dùng hằng ngày"); }
                    break;
                case "dien-thoai":
                    if (p.RongCm is { } sw && sw <= 28) { score += 10; reasons.Add("Nhỏ gọn cho điện thoại và ví"); }
                    break;
            }
            if (score > 0) matches.Add(new BagMatch(p.maTui, p.tenTui, p.Loai, p.donGia, CatalogService.ResolveImageUrl(p.Anh), score, reasons));
        }
        return matches.OrderByDescending(x => x.Diem).ThenBy(x => x.Gia).ThenBy(x => x.MaTui).Take(6).ToList();
    }
}
