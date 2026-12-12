using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DoAnLTW.Models;

[Table("PasswordResetTokens")]
public class PasswordResetToken
{
    public const int HashLength = 64;

    [Key]
    public int Id { get; set; }

    [Required]
    [StringLength(HashLength)]
    public string TokenHash { get; set; } = string.Empty;

    public int maTK { get; set; }

    public TaiKhoan? TaiKhoan { get; set; }

    public DateTime TaoLuc { get; set; }

    public DateTime HetHan { get; set; }

    public DateTime? UsedAt { get; set; }
}
