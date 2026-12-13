using DoAnLTW.Data;
using DoAnLTW.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace DoAnLTW.Services;

public interface IHomeRender
{
    Task<HomeIndexViewModel> GetAsync(CancellationToken ct = default);
}

public class HomeRender : IHomeRender
{
    private readonly DbContext_TuiXach _db;
    private readonly IProductPricingService _pricingService;
    private readonly TimeProvider _timeProvider;

    public HomeRender(
        DbContext_TuiXach db,
        IProductPricingService pricingService,
        TimeProvider? timeProvider = null)
    {
        _db = db;
        _pricingService = pricingService;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public async Task<HomeIndexViewModel> GetAsync(CancellationToken ct = default)
    {
        var now = _timeProvider.GetUtcNow().ToOffset(TimeSpan.FromHours(7)).DateTime; // giờ Việt Nam, khớp giá ở Flash Sale

        var products = await _db.TuiXachs
            .AsNoTracking()
            .Include(t => t.ThuongHieu)
            .Include(t => t.LoaiTui)
            .Include(t => t.KhuyenMai)
            .Include(t => t.HinhAnhTuis)
            .OrderByDescending(t => t.maTui)
            // uu tien san pham moi them
            .Take(8)
            .ToListAsync(ct);

        var productCards = products.Select(t =>
        {
            var priceInfo = _pricingService.GetPrice(t, now);
            var mainImg = t.HinhAnhTuis
                .OrderByDescending(img => img.laAnhChinh)
                .ThenBy(img => img.thuTu)
                .FirstOrDefault()?.tenHinhAnh;

            double phanTramGiam = 0;
            if (priceInfo.DonGiaGoc > 0 && priceInfo.SoTienGiam > 0)
            {
                phanTramGiam = (double)Math.Round((priceInfo.SoTienGiam / priceInfo.DonGiaGoc) * 100, 0);
            }

            string? computedBadge = null;
            if (t.KhuyenMai != null)
            {
                if (phanTramGiam > 0)
                {
                    computedBadge = $"-{(int)phanTramGiam}%";
                }
                else
                {
                    computedBadge = "Sale";
                }
            }
            else
            {
                if (t.soLuong >= 12)
                {
                    computedBadge = "Best Seller";
                }
                else
                {
                    computedBadge = "New Arrival";
                }
            }

            return new ProductCardItemViewModel(
                MaTui: t.maTui,
                TenTui: t.tenTui,
                TenThuongHieu: t.ThuongHieu?.tenThuongHieu ?? "Basau",
                TenLoai: t.LoaiTui?.tenLoai ?? "Túi xách",
                DonGiaGoc: priceInfo.DonGiaGoc,
                DonGiaHienTai: priceInfo.DonGiaApDung,
                PhanTramGiam: phanTramGiam,
                HinhAnh: mainImg,
                SoLuongTonKho: t.soLuong,
                Badge: !string.IsNullOrEmpty(t.badge) ? t.badge : computedBadge
            );
        }).ToList();

        // chỉ đếm số sản phẩm theo thương hiệu trong CSDL, không nạp toàn bộ sản phẩm lên bộ nhớ chỉ để đếm.
        var brandsFromDb = await _db.ThuongHieus
            .AsNoTracking()
            .Select(th => new { th.maThuongHieu, th.tenThuongHieu, SoSanPham = th.TuiXachs.Count() })
            .ToListAsync(ct);

        var brands = brandsFromDb.Select(th => new BrandItemViewModel(
            th.maThuongHieu,
            th.tenThuongHieu,
            th.SoSanPham,
            GetBrandSlogan(th.tenThuongHieu),
            GetBrandLogo(th.tenThuongHieu)
        )).ToList();

        return new HomeIndexViewModel
        {
            HotProducts = productCards,
            Occasions = await _db.DipTangs.AsNoTracking().OrderBy(x => x.Id).ToListAsync(ct),
            Brands = brands
        };
    }

    private static string GetBrandSlogan(string brandName) =>
        brandName.Trim().ToLowerInvariant() switch
        {
            "charles & keith" => "Quốc tế thanh lịch",
            "natoli" => "Balo công nghệ",
            "pedro" => "Hiện đại & Tinh xảo",
            "elly" => "Quý phái & Cổ điển",
            "jamlos" => "Canvas tối giản",
            _ => "Chính hãng cao cấp"
        };

    private static string? GetBrandLogo(string brandName) =>
        brandName.Trim().ToLowerInvariant() switch
        {
            "charles & keith" => "/HinhAnh/C&K_brand.png",
            "c&k" => "/HinhAnh/C&K_brand.png",
            "natoli" => "/HinhAnh/Natoli_brand.png",
            "pedro" => "/HinhAnh/Pedro_brand.png",
            "elly" => "/HinhAnh/Elly_brand.png",
            "jamlos" => "/HinhAnh/Jamlos_brand.png",
            _ => null
        };
}
