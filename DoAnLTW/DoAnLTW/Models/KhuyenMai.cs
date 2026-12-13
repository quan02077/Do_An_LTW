using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DoAnLTW.Models
{
    public class KhuyenMai
    {
        [Key]
        public int maKM { get; set; }

        [NotMapped]
        public string MaHienThi => $"KM{maKM:D2}";

        [Required]
        [StringLength(100)]
        public string tenKM { get; set; } = string.Empty;

        [Required]
        [Column(TypeName = "decimal(5,2)")]
        public decimal phanTramGiam { get; set; }

        [Required]
        public DateTime ngayBatDau { get; set; }

        [Required]
        public DateTime ngayKetThuc { get; set; }

        [Required]
        public bool trangThai { get; set; } = true;

        [StringLength(30)]
        public string? maGiamGia { get; set; }

        /// <summary>Số lần tối đa mỗi khách được dùng mã (mặc định 1).</summary>
        public int GioiHanMoiNguoi { get; set; } = 1;

        /// <summary>Tổng số lượt dùng mã tối đa của cả cửa hàng; null là không giới hạn.</summary>
        public int? TongLuotToiDa { get; set; }

        /// <summary>Giá trị đơn tối thiểu (tạm tính) để áp mã; null là không yêu cầu.</summary>
        [Column(TypeName = "decimal(15,2)")]
        public decimal? DonToiThieu { get; set; }

        public ICollection<TuiXach> TuiXachs { get; set; } = new List<TuiXach>();
    }
}

namespace DoAnLTW.Models
{
    /// <summary>Mỗi dòng là một lượt dùng mã khuyến mãi gắn với một đơn; xóa dòng khi đơn bị hủy để hoàn lượt.</summary>
    public class KhuyenMaiSuDung
    {
        [Key] public long Id { get; set; }
        public int MaKH { get; set; }
        public int MaKM { get; set; }
        [Required, StringLength(30)] public string MaGiamGia { get; set; } = string.Empty;
        public int MaDH { get; set; }
        public DateTime TaoLuc { get; set; } = DateTime.UtcNow;
    }
}
