using System.ComponentModel.DataAnnotations;

namespace DoAnLTW.Models;

/// <summary>Mã OTP xác minh email: chỉ lưu bản băm (HMAC-SHA256 + muối riêng), mỗi tài khoản đúng một mã hiệu lực.</summary>
public class MaXacMinhEmail
{
    [Key] public int Id { get; set; }
    public int MaTK { get; set; }
    [Required, StringLength(64)] public string MaBam { get; set; } = string.Empty;
    [Required, StringLength(32)] public string Muoi { get; set; } = string.Empty;
    public DateTime HetHan { get; set; }
    public int SoLanThu { get; set; }
    public bool DaDung { get; set; }
    public DateTime GuiLuc { get; set; }
}

/// <summary>Nhật ký email hệ thống: chỉ loại, trạng thái, địa chỉ đã che và thời điểm. KHÔNG lưu nội dung thư hay mã.</summary>
public class NhatKyEmail
{
    [Key] public long Id { get; set; }
    [Required, StringLength(30)] public string Loai { get; set; } = string.Empty;
    [Required, StringLength(30)] public string TrangThai { get; set; } = string.Empty;
    [StringLength(120)] public string? NguoiNhan { get; set; }
    public DateTime Luc { get; set; } = DateTime.UtcNow;
}
