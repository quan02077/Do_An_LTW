using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DoAnLTW.Models
{
    public class TaiKhoan
    {
        [Key]
        public int maTK { get; set; }

        [NotMapped]
        public string MaHienThi => $"TK{maTK:D2}";

        [Required]
        [StringLength(50)]
        public string tenDangNhap { get; set; } = string.Empty;

        [Required]
        [StringLength(255)]
        public string matKhau { get; set; } = string.Empty;

        [Required]
        [StringLength(20)]
        public string vaiTro { get; set; } = Roles.Customer;

        public const string PermissionVersionClaim = "phien_quyen";

        public int PhienQuyen { get; set; } = 1;

        /// <summary>Email đã xác minh bằng OTP. Mặc định true để tài khoản cũ và luồng tắt xác minh không bị ảnh hưởng.</summary>
        public bool EmailDaXacMinh { get; set; } = true;

        public KhachHang? KhachHang { get; set; }
    }
}
