using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DoAnLTW.Models
{
    /// <summary>Bản ghi cache ngày lễ Việt Nam lưu riêng trong CSDL, tách biệt với bảng KhuyenMai.</summary>
    [Table("NgayLeCache")]
    public class NgayLe
    {
        public const int MaxTen = 200;
        public const int MaxNguonDuLieu = 50;

        [Key]
        public int Id { get; set; }

        [Column(TypeName = "date")]
        public DateOnly Ngay { get; set; }

        [Required]
        [StringLength(MaxTen)]
        public string Ten { get; set; } = string.Empty;

        public int Nam { get; set; }

        [Required]
        [StringLength(MaxNguonDuLieu)]
        public string NguonDuLieu { get; set; } = string.Empty;

        public DateTime CapNhatLuc { get; set; }
    }
}
