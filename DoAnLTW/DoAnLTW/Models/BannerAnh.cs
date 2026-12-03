using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DoAnLTW.Models;

[Table("BannerAnhCache")]
public class BannerAnh
{
    [Key, StringLength(16)] public string Hash { get; set; } = string.Empty;
    [Required] public string TuKhoa { get; set; } = string.Empty;
    [Required, Column(TypeName = "varbinary(max)")] public byte[] DuLieu { get; set; } = [];
    [Required] public string CreditUrl { get; set; } = string.Empty;
    public DateTime CapNhatLuc { get; set; }
}
