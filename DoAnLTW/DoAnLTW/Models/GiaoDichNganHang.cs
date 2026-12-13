using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DoAnLTW.Models;

public static class BankTransactionStatus
{
    public const string DaKhop = "DaKhop";
    public const string CanHoanTien = "CanHoanTien";
    public const string CanXuLyTay = "CanXuLyTay";
    public const string KhongKhopDon = "KhongKhopDon";

    public static string GetLabel(string status) => status switch
    {
        DaKhop => "Đã khớp & xác nhận",
        CanHoanTien => "Cần hoàn tiền",
        CanXuLyTay => "Cần xử lý tay",
        KhongKhopDon => "Không khớp đơn",
        _ => status
    };
}

public class GiaoDichNganHang
{
    [Key]
    public int Id { get; set; }

    [Required]
    [StringLength(100)]
    public string MaGiaoDich { get; set; } = string.Empty;

    public int? MaDH { get; set; }
    public DonHang? DonHang { get; set; }

    [Column(TypeName = "decimal(15,2)")]
    public decimal SoTien { get; set; }

    [Required]
    [StringLength(300)]
    public string NoiDung { get; set; } = string.Empty;

    [Required]
    [StringLength(30)]
    public string TrangThaiXuLy { get; set; } = BankTransactionStatus.KhongKhopDon;

    [StringLength(300)]
    public string? GhiChuXuLy { get; set; }

    public DateTime ThoiGianGiaoDich { get; set; } = VietnamTime.Now;

    public DateTime NhanLuc { get; set; } = VietnamTime.Now;

    public bool DaXuLyThuCong { get; set; }
}
