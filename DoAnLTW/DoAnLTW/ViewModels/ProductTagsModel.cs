namespace DoAnLTW.ViewModels;

/// <summary>Dữ liệu để vẽ các nhãn trên thẻ sản phẩm (giảm giá, bán chạy, hàng mới, hết hàng, sắp hết).</summary>
/// <param name="PhanTramGiam">phần trăm giảm đang áp dụng (0 = không giảm)</param>
/// <param name="SoLuongTonKho">tồn kho hiện tại</param>
/// <param name="Badge">nhãn do admin đặt (Sale, Best Seller, New Arrival, Hot...)</param>
/// <param name="ShowStock">true = hiện nhãn "Hết hàng"/"Sắp hết" theo tồn kho (trang chủ); trang danh mục đã có dòng "Còn N" nên để false</param>
public record ProductTagsModel(double PhanTramGiam, int SoLuongTonKho, string? Badge = null, bool ShowStock = false,
    bool IsBestSeller = false, bool IsNew = false);
