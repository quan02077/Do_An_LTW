using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using DoAnLTW.Constants;

namespace DoAnLTW.Models
{
    public class DonHang
    {
        [Key]
        public int maDH { get; set; }

        [NotMapped]
        public string MaHienThi => $"DH{maDH:D2}";

        [Required]
        public int maKH { get; set; }
        public KhachHang? KhachHang { get; set; }

        [Required]
        public DateTime ngayDat { get; set; } = VietnamTime.Now;

        public DateTime? XacNhanThongTinLuc { get; set; }

        [Required]
        [Column(TypeName = "decimal(15,2)")]
        public decimal tongTien { get; set; }

        [StringLength(30)]
        public string? maGiamGia { get; set; }

        [Column(TypeName = "decimal(15,2)")]
        public decimal soTienGiamGia { get; set; }

        [Required]
        [StringLength(50)]
        public string trangThai { get; set; } = string.Empty;

        [Required]
        [StringLength(255)]
        public string diaChiNhan { get; set; } = string.Empty;

        // thông tin người nhận có thể khác chủ tài khoản (mua tặng, nhờ người nhận hộ)
        [Required]
        [StringLength(100)]
        public string tenNguoiNhan { get; set; } = string.Empty;

        [Required]
        [StringLength(15)]
        public string sdtNguoiNhan { get; set; } = string.Empty;

        // mã phương thức thanh toán: xem PaymentMethod trong Services/OrderService.cs
        [Required]
        [StringLength(20)]
        public string phuongThucThanhToan { get; set; } = string.Empty;

        [Required]
        [StringLength(20)]
        public string trangThaiThanhToan { get; set; } = PaymentStatus.ChuaThanhToan;

        public DateTime? ngayThanhToan { get; set; }

        [StringLength(500)]
        public string? ghiChu { get; set; }

        public bool laQuaTang { get; set; }

        public bool goiQua { get; set; }

        [Column(TypeName = "decimal(15,2)")]
        public decimal phiGoiQua { get; set; }

        public bool anGiaTrenPhieu { get; set; }

        [StringLength(200)]
        public string? loiNhanThiep { get; set; }

        public DateTime? ngayHenGiao { get; set; }

        [StringLength(20)]
        public string? khungGioGiao { get; set; }

        [Column(TypeName = "decimal(15,2)")]
        public decimal phiVanChuyen { get; set; }

        [StringLength(160)]
        public string? khuVucGiao { get; set; }

        [StringLength(60)]
        public string? thoiGianGiaoDuKien { get; set; }

        public bool canHoanTien { get; set; }

        public bool canXuLyThanhToan { get; set; }

        // khóa chống đặt trùng: sinh ở trang Checkout, cùng khóa chỉ tạo đúng một đơn (có chỉ số duy nhất lọc).
        public Guid? khoaDatHang { get; set; }

        public ICollection<ChiTietDonHang> ChiTietDonHangs { get; set; } = new List<ChiTietDonHang>();
        public ICollection<DonHangLichSu> LichSu { get; set; } = new List<DonHangLichSu>();
    }
}
