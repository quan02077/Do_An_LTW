using DoAnLTW.Data;
using DoAnLTW.Models;
using DoAnLTW.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace DoAnLTW.Services;

public interface ICatalogService
{
    Task<CatalogIndexViewModel> GetCatalogAsync(
        string? category,
        string? brand,
        string? q,
        string? priceRange,
        string? sort,
        CancellationToken ct = default,
        int page = 1,
        string? occasion = null);

    Task<ProductDetailViewModel?> GetDetailAsync(int id, CancellationToken ct = default);
    Task<List<ProductCardItemViewModel>> GetCardsAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default);
    Task<List<ProductDetailViewModel>> GetCompareAsync(IReadOnlyList<int> ids, CancellationToken ct = default);
}

public interface IFlashSaleService
{
    Task<FlashSaleIndexViewModel> GetFlashSaleAsync(int? kmId, CancellationToken ct = default);
}

public class CatalogService(DbContext_TuiXach db, IProductPricingService pricingService, TimeProvider? timeProvider = null,
    IProductBadgeService? badgeService = null) : ICatalogService, IFlashSaleService
{
    private const int MaxFilterLength = 100;
    private static readonly string[] AllowedPriceRanges = ["under500k", "500k-1m", "1m-2m", "over2m", "under700k", "700k-1.2m", "over1.2m"];
    private static readonly string[] AllowedSorts = ["price-asc", "price-desc", "stock-desc"];

    private static string? CleanFilter(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var trimmed = value.Trim();
        return trimmed.Length > MaxFilterLength ? null : trimmed;
    }

    private DateTime VietnamNow => VietnamTime.GetNow(timeProvider);
    internal static string ResolveImageUrl(string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) return "/HinhAnh/tui1_1.png";
        if (path.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || path.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) return path;
        if (path.StartsWith("/")) return path;
        if (path.StartsWith("~")) return path[1..];
        return "/HinhAnh/" + path;
    }

    private DateTime UtcNow => (timeProvider ?? TimeProvider.System).GetUtcNow().UtcDateTime;
    private ProductCardItemViewModel BuildProductCard(TuiXach product, DateTime now, IReadOnlySet<int> bestSellers)
    {
        var price = pricingService.GetPrice(product, now);
        double phanTram = 0;
        if (price.DonGiaGoc > 0 && price.SoTienGiam > 0)
        {
            phanTram = (double)Math.Round((price.SoTienGiam / price.DonGiaGoc) * 100);
        }

        var mainImg = ResolveImageUrl(product.HinhAnhTuis
            .OrderByDescending(img => img.laAnhChinh)
            .ThenBy(img => img.thuTu)
            .FirstOrDefault()?.tenHinhAnh);

        return new ProductCardItemViewModel(
            product.maTui,
            product.tenTui,
            product.ThuongHieu?.tenThuongHieu ?? "",
            product.LoaiTui?.tenLoai ?? "",
            price.DonGiaGoc,
            price.DonGiaApDung,
            phanTram,
            mainImg,
            product.soLuong,
            product.badge,
            bestSellers.Contains(product.maTui),
            product.NgayTao >= UtcNow.AddDays(-14)
        );
    }

    // 1. Lay danh sach san pham & bo loc
    public async Task<CatalogIndexViewModel> GetCatalogAsync(
        string? category,
        string? brand,
        string? q,
        string? priceRange,
        string? sort,
        CancellationToken ct = default,
        int page = 1,
        string? occasion = null)
    {
        q = SearchText.Clean(q);   // từ khóa quá dài (vài nghìn ký tự) từng làm trang trả lỗi 500
        var now = VietnamNow;

        var brands = await db.ThuongHieus
            .AsNoTracking()
            .Select(b => b.tenThuongHieu)
            .Distinct()
            .ToListAsync(ct);

        var categories = await db.LoaiTuis
            .AsNoTracking()
            .Select(c => c.tenLoai)
            .Distinct()
            .ToListAsync(ct);
        var occasions = await db.DipTangs.AsNoTracking().OrderBy(x => x.Id).ToListAsync(ct);

        var cleanBrand = CleanFilter(brand);
        brand = cleanBrand is null || string.Equals(cleanBrand, "all", StringComparison.OrdinalIgnoreCase)
            ? null
            : brands.FirstOrDefault(b => string.Equals(b, cleanBrand, StringComparison.OrdinalIgnoreCase));

        var cleanCategory = CleanFilter(category);
        category = cleanCategory is null
            ? null
            : categories.FirstOrDefault(c => string.Equals(c, cleanCategory, StringComparison.OrdinalIgnoreCase));

        var cleanOccasion = CleanFilter(occasion);
        occasion = cleanOccasion is null
            ? null
            : occasions.FirstOrDefault(o => string.Equals(o.Slug, cleanOccasion, StringComparison.OrdinalIgnoreCase))?.Slug;

        var cleanPriceRange = CleanFilter(priceRange);
        priceRange = cleanPriceRange is null
            ? null
            : AllowedPriceRanges.FirstOrDefault(r => string.Equals(r, cleanPriceRange, StringComparison.Ordinal));

        var cleanSort = CleanFilter(sort);
        sort = cleanSort is null
            ? null
            : AllowedSorts.FirstOrDefault(s => string.Equals(s, cleanSort, StringComparison.Ordinal));

        var query = db.TuiXachs
            .AsNoTracking()
            .Include(t => t.ThuongHieu)
            .Include(t => t.LoaiTui)
            .Include(t => t.KhuyenMai)
            .Include(t => t.HinhAnhTuis)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(brand))
        {
            query = query.Where(t => t.ThuongHieu != null && t.ThuongHieu.tenThuongHieu == brand);
        }

        if (!string.IsNullOrWhiteSpace(category))
        {
            query = query.Where(t => t.LoaiTui != null && t.LoaiTui.tenLoai == category);
        }
        if (!string.IsNullOrWhiteSpace(occasion))
            query = query.Where(t => t.DipTangs.Any(d => d.Slug == occasion));

        // tim kiem
        if (!string.IsNullOrWhiteSpace(q))
        {
            var search = q.Trim().ToLower();
            query = query.Where(t => t.tenTui.ToLower().Contains(search) ||
                                    (t.ThuongHieu != null && t.ThuongHieu.tenThuongHieu.ToLower().Contains(search)));
        }

        // loc theo gia
        if (priceRange == "under500k")
        {
            query = query.Where(t => t.donGia < 500000);
        }
        else if (priceRange == "500k-1m")
        {
            query = query.Where(t => t.donGia >= 500000 && t.donGia < 1000000);
        }
        else if (priceRange == "1m-2m")
        {
            query = query.Where(t => t.donGia >= 1000000 && t.donGia <= 2000000);
        }
        else if (priceRange == "over2m")
        {
            query = query.Where(t => t.donGia > 2000000);
        }
        else if (priceRange == "under700k")
        {
            query = query.Where(t => t.donGia < 700000);
        }
        else if (priceRange == "700k-1.2m")
        {
            query = query.Where(t => t.donGia >= 700000 && t.donGia <= 1200000);
        }
        else if (priceRange == "over1.2m")
        {
            query = query.Where(t => t.donGia > 1200000);
        }

        // sap xep
        query = sort switch
        {
            "price-asc" => query.OrderBy(t => t.donGia).ThenBy(t => t.maTui),
            "price-desc" => query.OrderByDescending(t => t.donGia).ThenBy(t => t.maTui),
            "stock-desc" => query.OrderByDescending(t => t.soLuong).ThenBy(t => t.maTui),
            _ => query.OrderByDescending(t => t.maTui)
        };

        var total = await query.CountAsync(ct);
        var totalPages = Math.Max(1, (total + 11) / 12);
        page = Math.Clamp(page, 1, totalPages);
        var list = await query.Skip((page - 1) * 12).Take(12).ToListAsync(ct);

        var bestSellers = badgeService is null ? new HashSet<int>() : await badgeService.GetBestSellerIdsAsync(ct);
        var productCards = list.Select(productItem => BuildProductCard(productItem, now, bestSellers)).ToList();

        return new CatalogIndexViewModel
        {
            Products = productCards,
            TotalResults = total,
            Page = page,
            Brands = brands,
            Categories = categories,
            Occasions = occasions,
            SelectedOccasion = occasion,
            SelectedBrand = brand,
            SelectedCategory = category,
            SearchQuery = q,
            SelectedPriceRange = priceRange,
            SelectedSort = sort
        };
    }

    // 2. Lay chi tiet 1 san pham kem san pham lien quan
    public async Task<List<ProductCardItemViewModel>> GetCardsAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default)
    {
        var products = await db.TuiXachs.AsNoTracking().Include(x => x.ThuongHieu).Include(x => x.LoaiTui)
            .Include(x => x.KhuyenMai).Include(x => x.HinhAnhTuis)
            .Where(x => ids.Contains(x.maTui)).ToListAsync(ct);
        var bestSellers = badgeService is null ? new HashSet<int>() : await badgeService.GetBestSellerIdsAsync(ct);
        return ids.Select(id => products.FirstOrDefault(x => x.maTui == id))
            .Where(x => x is not null).Select(x => BuildProductCard(x!, VietnamNow, bestSellers)).ToList();
    }

    // 2. Lay chi tiet 1 san pham kem san pham lien quan
    public async Task<ProductDetailViewModel?> GetDetailAsync(int id, CancellationToken ct = default)
    {
        var now = VietnamNow;

        var product = await db.TuiXachs
            .AsNoTracking()
            .Include(t => t.ThuongHieu)
            .Include(t => t.LoaiTui)
            .Include(t => t.KhuyenMai)
            .Include(t => t.HinhAnhTuis)
            .Include(t => t.DipTangs)

            .FirstOrDefaultAsync(t => t.maTui == id, ct);

        if (product == null) return null;

        var price = pricingService.GetPrice(product, now);
        double phanTram = 0;
        if (price.DonGiaGoc > 0 && price.SoTienGiam > 0)
        {
            phanTram = (double)Math.Round((price.SoTienGiam / price.DonGiaGoc) * 100);
        }

        var images = product.HinhAnhTuis
            .OrderByDescending(img => img.laAnhChinh)
            .ThenBy(img => img.thuTu)
            .Select(img => ResolveImageUrl(img.tenHinhAnh))
            .ToList();

        if (images.Count == 0)
        {
            images.Add("/HinhAnh/tui1_1.png");
        }

        var occasionIds = product.DipTangs.Select(x => x.Id).ToArray();
        var relatedList = await db.TuiXachs
            .AsNoTracking()
            .Include(t => t.ThuongHieu)
            .Include(t => t.LoaiTui)
            .Include(t => t.KhuyenMai)
            .Include(t => t.HinhAnhTuis)
            .Where(t => t.maTui != product.maTui && (t.maLoai == product.maLoai || t.DipTangs.Any(d => occasionIds.Contains(d.Id))))
            // thứ tự xác định (cùng loại trước, rồi theo mã) để Take(4) không trả tập khác nhau giữa các lần tải trang
            .OrderBy(t => t.maLoai == product.maLoai ? 0 : 1).ThenBy(t => t.maTui)
            .Take(4)
            .ToListAsync(ct);

        var bestSellers = badgeService is null ? new HashSet<int>() : await badgeService.GetBestSellerIdsAsync(ct);
        var relatedCards = relatedList.Select(productItem => BuildProductCard(productItem, now, bestSellers)).ToList();

        return new ProductDetailViewModel
        {
            IsBestSeller = bestSellers.Contains(product.maTui),
            IsNew = product.NgayTao >= UtcNow.AddDays(-14),
            Product = product,
            DonGiaGoc = price.DonGiaGoc,
            DonGiaHienTai = price.DonGiaApDung,
            PhanTramGiam = phanTram,
            TenKhuyenMai = product.KhuyenMai?.tenKM,
            HinhAnhs = images,
            RelatedProducts = relatedCards
        };
    }

    // Trang so sanh: 1 truy van duy nhat (khong N+1), giu thu tu theo ids, ky tu ngoai le -> bo qua
    public async Task<List<ProductDetailViewModel>> GetCompareAsync(IReadOnlyList<int> ids, CancellationToken ct = default)
    {
        if (ids.Count == 0) return new();
        var now = VietnamNow;
        var rows = await db.TuiXachs.AsNoTracking()
            .Include(t => t.LoaiTui).Include(t => t.KhuyenMai).Include(t => t.HinhAnhTuis)
            .Where(t => ids.Contains(t.maTui))
            .ToListAsync(ct);
        var byId = rows.ToDictionary(t => t.maTui);
        var result = new List<ProductDetailViewModel>();
        foreach (var id in ids)
        {
            if (!byId.TryGetValue(id, out var product)) continue;
            var price = pricingService.GetPrice(product, now);
            var images = product.HinhAnhTuis.OrderByDescending(i => i.laAnhChinh).ThenBy(i => i.thuTu)
                .Select(i => ResolveImageUrl(i.tenHinhAnh)).ToList();
            if (images.Count == 0) images.Add(ResolveImageUrl(null));
            result.Add(new ProductDetailViewModel
            {
                Product = product,
                DonGiaGoc = price.DonGiaGoc,
                DonGiaHienTai = price.DonGiaApDung,
                PhanTramGiam = price.DonGiaGoc > 0 && price.SoTienGiam > 0 ? (double)Math.Round(price.SoTienGiam / price.DonGiaGoc * 100) : 0,
                TenKhuyenMai = product.KhuyenMai?.tenKM,
                HinhAnhs = images
            });
        }
        return result;
    }

    // 3. Lay danh sach flash sale
    public async Task<FlashSaleIndexViewModel> GetFlashSaleAsync(int? kmId, CancellationToken ct = default)
    {
        var now = VietnamNow;
        var today = now.Date;

        var campaigns = await db.KhuyenMais
            .AsNoTracking()
            .Where(k => k.trangThai && k.ngayKetThuc >= today)
            .OrderByDescending(k => k.phanTramGiam)
            .ToListAsync(ct);
        var activeIds = campaigns.Where(k => k.ngayBatDau.Date <= today).Select(k => k.maKM).ToArray();

        var query = db.TuiXachs
            .AsNoTracking()
            .Include(t => t.ThuongHieu)
            .Include(t => t.LoaiTui)
            .Include(t => t.KhuyenMai)
            .Include(t => t.HinhAnhTuis)
            .Where(t => t.soLuong > 0 && t.maKM.HasValue && activeIds.Contains(t.maKM.Value));

        if (kmId.HasValue && kmId.Value > 0)
        {
            query = query.Where(t => t.maKM == kmId.Value);
        }

        var products = await query.ToListAsync(ct);

        var bestSellers = badgeService is null ? new HashSet<int>() : await badgeService.GetBestSellerIdsAsync(ct);
        var productCards = products.Select(productItem => BuildProductCard(productItem, now, bestSellers)).ToList();

        return new FlashSaleIndexViewModel
        {
            Campaigns = campaigns,
            Products = productCards,
            SelectedKmId = kmId
        };
    }
}
