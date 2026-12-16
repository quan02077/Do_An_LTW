using System.ComponentModel.DataAnnotations;
using DoAnLTW.Models;

namespace DoAnLTW.Areas.Admin.ViewModels;

public sealed class ReceiptInput
{
    public const int MaxReceiptLines = 100;

    [Required(ErrorMessage = "Phiếu nhập không hợp lệ, vui lòng tải lại trang và thử lại.")]
    [StringLength(64, ErrorMessage = "Mã phiếu nhập không quá 64 ký tự.")]
    public string RequestKey { get; set; } = string.Empty;

    [StringLength(300, ErrorMessage = "Ghi chú không quá 300 ký tự.")]
    public string? Note { get; set; }

    [Required(ErrorMessage = "Chọn ít nhất một sản phẩm và số lượng từ 1 đến 100.000.")]
    [MinLength(1, ErrorMessage = "Chọn ít nhất một sản phẩm và số lượng từ 1 đến 100.000.")]
    [MaxLength(MaxReceiptLines, ErrorMessage = "Mỗi phiếu nhập tối đa 100 dòng sản phẩm.")]
    public List<ReceiptLineInput> Lines { get; set; } = [];
}

public sealed class ReceiptLineInput
{
    public int ProductId { get; set; }
    public int Quantity { get; set; }
}

internal static class InventoryReference
{
    public static string Format(LichSuTonKho row)
    {
        if (row.MaDH.HasValue) return $"DH{row.MaDH.Value:D2}";
        var reference = row.ThamChieu?.Trim();
        if (string.IsNullOrEmpty(reference)) return string.Empty;
        if (reference.StartsWith("Migration ", StringComparison.OrdinalIgnoreCase))
            return "Tồn đầu kỳ (khởi tạo sổ kho)";
        return reference.StartsWith("Phiếu ", StringComparison.OrdinalIgnoreCase)
            ? reference[6..]
            : reference;
    }
}
