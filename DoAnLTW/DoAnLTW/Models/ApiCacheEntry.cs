using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DoAnLTW.Models;

[Table("ApiCache")]
public class ApiCacheEntry
{
    public const int MaxKhoa = 300;
    public const int MaxNguon = 40;
    public const int MaxContentType = 100;

    [Key]
    public int Id { get; set; }

    [Required]
    [StringLength(MaxKhoa)]
    public string Khoa { get; set; } = string.Empty;

    [Required]
    [StringLength(MaxNguon)]
    public string Nguon { get; set; } = string.Empty;

    [Required]
    [StringLength(MaxContentType)]
    public string ContentType { get; set; } = "application/octet-stream";

    [Required]
    [Column(TypeName = "varbinary(max)")]
    public byte[] DuLieu { get; set; } = [];

    public DateTime TaoLuc { get; set; }

    public DateTime? HetHanLuc { get; set; }

    public DateTime LanTruyCapCuoi { get; set; }

    public int KichThuoc { get; set; }
}
