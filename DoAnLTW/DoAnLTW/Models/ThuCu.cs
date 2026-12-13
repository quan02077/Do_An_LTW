using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DoAnLTW.Models;

/// <summary>Bảng giá thu cũ do Admin cấu hình theo hạng túi và tình trạng (A tốt, B khá, C cũ).</summary>
public class BangGiaThuCu
{
    [Key] public int Id { get; set; }
    [Required, StringLength(30)] public string Hang { get; set; } = string.Empty;
    [Required, StringLength(1)] public string TinhTrang { get; set; } = "A";
    [Column(TypeName = "decimal(15,2)")] public decimal GiaThu { get; set; }
    public DateTime CapNhatLuc { get; set; } = DateTime.UtcNow;
}

public class YeuCauThuCu
{
    public const string TrangThaiMoi = "Mới";
    public const string TrangThaiDaDuyet = "Đã duyệt";
    public const string TrangThaiTuChoi = "Từ chối";
    public const string TrangThaiDaQuyDoi = "Đã quy đổi";
    public static readonly string[] Hangs = ["Phổ thông", "Trung cấp", "Cao cấp"];
    public static readonly string[] TinhTrangs = ["A", "B", "C"];
    public const string VoucherPrefix = "TC-";

    [Key] public int Id { get; set; }
    /// <summary>Mã tra cứu ngẫu nhiên khó đoán, chỉ chủ yêu cầu mới tra được.</summary>
    [Required, StringLength(16)] public string MaTra { get; set; } = string.Empty;
    public int MaKH { get; set; }
    public KhachHang KhachHang { get; set; } = null!;
    [Required, StringLength(80)] public string LoaiTui { get; set; } = string.Empty;
    [Required, StringLength(80)] public string ThuongHieu { get; set; } = string.Empty;
    [Required, StringLength(30)] public string Hang { get; set; } = string.Empty;
    [Required, StringLength(1)] public string TinhTrang { get; set; } = "A";
    [StringLength(1000)] public string? GhiChu { get; set; }
    [Column(TypeName = "decimal(15,2)")] public decimal GiaUocTinh { get; set; }
    [Column(TypeName = "decimal(15,2)")] public decimal? GiaChot { get; set; }
    [StringLength(1000)] public string? PhanHoi { get; set; }
    [Required, StringLength(30)] public string TrangThai { get; set; } = TrangThaiMoi;
    [StringLength(20)] public string? MaVoucher { get; set; }
    public DateTime? HanVoucher { get; set; }
    public int? MaDHSuDung { get; set; }
    public DateTime TaoLuc { get; set; } = DateTime.UtcNow;
    public DateTime CapNhatLuc { get; set; } = DateTime.UtcNow;
    public ICollection<AnhThuCu> Anh { get; set; } = new List<AnhThuCu>();
}

public class AnhThuCu
{
    [Key] public int Id { get; set; }
    public int YeuCauThuCuId { get; set; }
    public YeuCauThuCu YeuCauThuCu { get; set; } = null!;
    [Required, StringLength(80)] public string TenLuu { get; set; } = string.Empty;
    [Required, StringLength(20)] public string LoaiTep { get; set; } = string.Empty;
}
