﻿using Microsoft.EntityFrameworkCore;
using DoAnLTW.Models;
using DoAnLTW.Constants;
using DoAnLTW.Services;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace DoAnLTW.Data
{
    public class DbContext_TuiXach : DbContext
    {
        private readonly IHttpContextAccessor? _httpContextAccessor;

        public DbContext_TuiXach(DbContextOptions<DbContext_TuiXach> options, IHttpContextAccessor? httpContextAccessor = null) : base(options)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            AddStockLedgerEntries();
            return base.SaveChangesAsync(cancellationToken);
        }

        public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
        {
            AddStockLedgerEntries();
            return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }

        public override int SaveChanges()
        {
            AddStockLedgerEntries();
            return base.SaveChanges();
        }

        public override int SaveChanges(bool acceptAllChangesOnSuccess)
        {
            AddStockLedgerEntries();
            return base.SaveChanges(acceptAllChangesOnSuccess);
        }

        private void AddStockLedgerEntries()
        {
            ChangeTracker.DetectChanges();
            var actor = _httpContextAccessor?.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);
            var actorId = int.TryParse(actor, out var parsed) ? parsed : (int?)null;
            var orders = ChangeTracker.Entries<DonHang>().Where(x => x.State is EntityState.Added or EntityState.Modified).ToList();
            foreach (var entry in ChangeTracker.Entries<TuiXach>().Where(x => x.State is EntityState.Added or EntityState.Modified).ToList())
            {
                var original = entry.State == EntityState.Added ? 0 : entry.OriginalValues.GetValue<int>(nameof(TuiXach.soLuong));
                var current = entry.Entity.soLuong;
                if (current == original) continue;
                if (ChangeTracker.Entries<LichSuTonKho>().Any(x => x.State == EntityState.Added &&
                    ReferenceEquals(x.Entity.TuiXach, entry.Entity) && x.Entity.TonSau == current)) continue;
                var order = orders.Select(x => x.Entity).FirstOrDefault(x => x.ChiTietDonHangs.Any(d => d.maTui == entry.Entity.maTui));
                var receipt = ChangeTracker.Entries<PhieuNhapKho>().Where(x => x.State == EntityState.Added)
                    .Select(x => x.Entity).FirstOrDefault(x => x.DongPhieu.Any(d => d.MaTui == entry.Entity.maTui || ReferenceEquals(d.TuiXach, entry.Entity)));
                var kind = entry.State == EntityState.Added ? "Nhập"
                    : receipt is not null ? "Nhập" : order is not null ? (current < original ? "Bán" : "Hủy hoàn") : "Điều chỉnh";
                LichSuTonKhos.Add(new LichSuTonKho
                {
                    TuiXach = entry.Entity, DonHang = order, Loai = kind,
                    SoLuongThayDoi = current - original, TonSau = current,
                    ThamChieu = receipt is not null ? "Phiếu " + receipt.MaYeuCau : order is not null ? "Đơn hàng" : null,
                    NguoiThucHienId = actorId
                });
            }
        }

        public DbSet<TaiKhoan> TaiKhoans { get; set; }
        public DbSet<KhachHang> KhachHangs { get; set; }
        public DbSet<ThuongHieu> ThuongHieus { get; set; }
        public DbSet<LoaiTui> LoaiTuis { get; set; }
        public DbSet<KhuyenMai> KhuyenMais { get; set; }
        public DbSet<TuiXach> TuiXachs { get; set; }
        public DbSet<DipTang> DipTangs { get; set; }
        public DbSet<ThongSoTui> ThongSoTuis { get; set; }
        public DbSet<YeuCauThietKe> YeuCauThietKes { get; set; }
        public DbSet<LichSuTonKho> LichSuTonKhos { get; set; }
        public DbSet<PhieuNhapKho> PhieuNhapKhos { get; set; }
        public DbSet<SerialTui> SerialTuis { get; set; }
        public DbSet<MaXacMinhEmail> MaXacMinhEmails { get; set; }
        public DbSet<NhatKyEmail> NhatKyEmails { get; set; }
        public DbSet<GoiTraGop> GoiTraGops { get; set; }
        public DbSet<DonHangLichSu> DonHangLichSus { get; set; }
        public DbSet<DiaChiGiaoHang> DiaChiGiaoHangs { get; set; }
        public DbSet<KhuyenMaiSuDung> KhuyenMaiSuDungs { get; set; }
        public DbSet<BangGiaThuCu> BangGiaThuCus { get; set; }
        public DbSet<YeuCauThuCu> YeuCauThuCus { get; set; }
        public DbSet<AnhThuCu> AnhThuCus { get; set; }
        public DbSet<DongPhieuNhapKho> DongPhieuNhapKhos { get; set; }
        public DbSet<AnhThamKhaoThietKe> AnhThamKhaoThietKes { get; set; }
        public DbSet<HinhAnhTui> HinhAnhTuis { get; set; }
        public DbSet<GioHang> GioHangs { get; set; }
        public DbSet<ChiTietGioHang> ChiTietGioHangs { get; set; }
        public DbSet<DonHang> DonHangs { get; set; }
        public DbSet<ChiTietDonHang> ChiTietDonHangs { get; set; }
        public DbSet<CuocTroChuyen> CuocTroChuyens { get; set; }
        public DbSet<TinNhan> TinNhans { get; set; }
        public DbSet<NgayLe> NgayLes { get; set; }
        public DbSet<BannerAnh> BannerAnhCaches { get; set; }
        public DbSet<ApiCacheEntry> ApiCaches { get; set; }
        public DbSet<PasswordResetToken> PasswordResetTokens { get; set; }
        public DbSet<DanhGia> DanhGias { get; set; }
        public DbSet<YeuThich> YeuThichs { get; set; }
        public DbSet<CauHinhCuaHang> CauHinhCuaHangs { get; set; }
        public DbSet<NhatKyCauHinh> NhatKyCauHinhs { get; set; }
        public DbSet<PhiVanChuyenKhuVuc> PhiVanChuyenKhuVucs { get; set; }
        public DbSet<GiaoDichNganHang> GiaoDichNganHangs { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.Entity<DipTang>().HasIndex(x => x.Slug).IsUnique();
            modelBuilder.Entity<LichSuTonKho>().HasIndex(x => new { x.MaTui, x.TaoLuc });
            modelBuilder.Entity<LichSuTonKho>().HasOne(x => x.TuiXach).WithMany().HasForeignKey(x => x.MaTui).OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<LichSuTonKho>().HasOne(x => x.DonHang).WithMany().HasForeignKey(x => x.MaDH).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<LichSuTonKho>().HasOne(x => x.NguoiThucHien).WithMany().HasForeignKey(x => x.NguoiThucHienId).OnDelete(DeleteBehavior.SetNull);
            modelBuilder.Entity<PhieuNhapKho>().HasIndex(x => x.MaYeuCau).IsUnique();
            modelBuilder.Entity<BangGiaThuCu>().HasIndex(x => new { x.Hang, x.TinhTrang }).IsUnique();
            modelBuilder.Entity<YeuCauThuCu>().HasIndex(x => x.MaTra).IsUnique();
            modelBuilder.Entity<YeuCauThuCu>().HasIndex(x => x.MaVoucher).IsUnique().HasFilter("[MaVoucher] IS NOT NULL");
            modelBuilder.Entity<YeuCauThuCu>().HasIndex(x => new { x.MaKH, x.TaoLuc });
            modelBuilder.Entity<YeuCauThuCu>().HasOne(x => x.KhachHang).WithMany().HasForeignKey(x => x.MaKH).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<AnhThuCu>().HasOne(x => x.YeuCauThuCu).WithMany(x => x.Anh).HasForeignKey(x => x.YeuCauThuCuId).OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<KhuyenMaiSuDung>().HasIndex(x => new { x.MaKH, x.MaGiamGia, x.MaDH }).IsUnique();
            modelBuilder.Entity<KhuyenMaiSuDung>().HasIndex(x => x.MaKM);
            modelBuilder.Entity<KhuyenMaiSuDung>().HasOne<DonHang>().WithMany().HasForeignKey(x => x.MaDH).OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<KhuyenMaiSuDung>().HasOne<KhuyenMai>().WithMany().HasForeignKey(x => x.MaKM).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<KhuyenMaiSuDung>().HasOne<KhachHang>().WithMany().HasForeignKey(x => x.MaKH).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<DiaChiGiaoHang>().HasIndex(x => x.MaKH).IsUnique().HasFilter("[MacDinh] = 1").HasDatabaseName("UX_DiaChiGiaoHang_MacDinh");
            modelBuilder.Entity<DiaChiGiaoHang>().HasOne<KhachHang>().WithMany().HasForeignKey(x => x.MaKH).OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<DonHangLichSu>().HasIndex(x => new { x.MaDH, x.TaoLuc });
            modelBuilder.Entity<DonHangLichSu>().HasOne<DonHang>().WithMany(x => x.LichSu).HasForeignKey(x => x.MaDH).OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<GoiTraGop>().HasIndex(x => x.SoThang).IsUnique();
            modelBuilder.Entity<MaXacMinhEmail>().HasIndex(x => x.MaTK).IsUnique();
            modelBuilder.Entity<MaXacMinhEmail>().HasOne<TaiKhoan>().WithMany().HasForeignKey(x => x.MaTK).OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<NhatKyEmail>().HasIndex(x => x.Luc);
            modelBuilder.Entity<SerialTui>().HasIndex(x => x.MaSerial).IsUnique();
            modelBuilder.Entity<SerialTui>().HasIndex(x => new { x.MaDH, x.MaTui, x.ThuTu }).IsUnique();
            modelBuilder.Entity<SerialTui>().HasOne(x => x.DonHang).WithMany().HasForeignKey(x => x.MaDH).OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<SerialTui>().HasOne(x => x.TuiXach).WithMany().HasForeignKey(x => x.MaTui).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<PhieuNhapKho>().HasOne(x => x.NguoiThucHien).WithMany().HasForeignKey(x => x.NguoiThucHienId).OnDelete(DeleteBehavior.SetNull);
            modelBuilder.Entity<DongPhieuNhapKho>().HasIndex(x => new { x.PhieuNhapKhoId, x.MaTui }).IsUnique();
            modelBuilder.Entity<DongPhieuNhapKho>().HasOne(x => x.PhieuNhapKho).WithMany(x => x.DongPhieu).HasForeignKey(x => x.PhieuNhapKhoId).OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<DongPhieuNhapKho>().HasOne(x => x.TuiXach).WithMany().HasForeignKey(x => x.MaTui).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<YeuCauThietKe>().HasIndex(x => new { x.MaKH, x.TaoLuc });
            modelBuilder.Entity<YeuCauThietKe>().HasOne(x => x.KhachHang).WithMany().HasForeignKey(x => x.MaKH).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<AnhThamKhaoThietKe>().HasOne(x => x.YeuCauThietKe).WithMany(x => x.AnhThamKhao)
                .HasForeignKey(x => x.YeuCauThietKeId).OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<YeuCauThietKe>().ToTable(t => t.HasCheckConstraint("CK_YeuCauThietKe_NganSach", "[NganSach] > 0"));
            modelBuilder.Entity<ThongSoTui>().HasOne(x => x.TuiXach).WithOne(x => x.ThongSo)
                .HasForeignKey<ThongSoTui>(x => x.MaTui).OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<ThongSoTui>().ToTable(t =>
            {
                t.HasCheckConstraint("CK_ThongSoTui_Rong", "[RongCm] IS NULL OR [RongCm] > 0");
                t.HasCheckConstraint("CK_ThongSoTui_Cao", "[CaoCm] IS NULL OR [CaoCm] > 0");
                t.HasCheckConstraint("CK_ThongSoTui_Sau", "[SauCm] IS NULL OR [SauCm] > 0");
                t.HasCheckConstraint("CK_ThongSoTui_TrongLuong", "[TrongLuongGram] IS NULL OR [TrongLuongGram] > 0");
            });
            modelBuilder.Entity<TuiXach>().HasMany(x => x.DipTangs).WithMany(x => x.TuiXachs)
                .UsingEntity<Dictionary<string, object>>("TuiXachDipTang", r => r.HasOne<DipTang>().WithMany().HasForeignKey("DipTangId").OnDelete(DeleteBehavior.Cascade),
                    l => l.HasOne<TuiXach>().WithMany().HasForeignKey("MaTui").OnDelete(DeleteBehavior.Cascade));

            modelBuilder.Entity<DanhGia>().HasIndex(x => new { x.maKH, x.maTui }).IsUnique();
            modelBuilder.Entity<DanhGia>().HasIndex(x => x.maTui);
            modelBuilder.Entity<DanhGia>().ToTable(t => t.HasCheckConstraint("CK_DanhGia_soSao", "[soSao] BETWEEN 1 AND 5"));
            modelBuilder.Entity<DanhGia>().HasOne(x => x.KhachHang).WithMany().HasForeignKey(x => x.maKH).OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<DanhGia>().HasOne(x => x.TuiXach).WithMany().HasForeignKey(x => x.maTui).OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<YeuThich>().HasKey(x => new { x.maKH, x.maTui });
            modelBuilder.Entity<YeuThich>().HasOne(x => x.KhachHang).WithMany().HasForeignKey(x => x.maKH).OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<YeuThich>().HasOne(x => x.TuiXach).WithMany().HasForeignKey(x => x.maTui).OnDelete(DeleteBehavior.Cascade);

            ConfigureCheckConstraints(modelBuilder);
            modelBuilder.Entity<DonHang>()
                .Property(d => d.trangThaiThanhToan)
                .HasDefaultValue(PaymentStatus.ChuaThanhToan);
            modelBuilder.Entity<BannerAnh>().HasIndex(x => x.Khoa).IsUnique().HasFilter("[Khoa] IS NOT NULL");

            modelBuilder.Entity<DonHang>()
                .HasIndex(d => new { d.maKH, d.maGiamGia, d.ngayDat });
            modelBuilder.Entity<KhuyenMai>()
                .HasIndex(k => k.maGiamGia).IsUnique().HasFilter("[maGiamGia] IS NOT NULL");

            // lưới an toàn cuối cho các luồng "kiểm tra rồi thêm": hai request song song không thể tạo trùng.
            modelBuilder.Entity<TaiKhoan>().HasIndex(x => x.tenDangNhap).IsUnique();
            modelBuilder.Entity<TaiKhoan>().Property(x => x.PhienQuyen).HasDefaultValue(1);
            modelBuilder.Entity<KhachHang>().HasIndex(x => x.email).IsUnique().HasFilter("[email] IS NOT NULL");
            modelBuilder.Entity<LoaiTui>().HasIndex(x => x.tenLoai).IsUnique();
            modelBuilder.Entity<ThuongHieu>().HasIndex(x => x.tenThuongHieu).IsUnique();
            modelBuilder.Entity<DonHang>().HasIndex(x => x.khoaDatHang).IsUnique().HasFilter("[khoaDatHang] IS NOT NULL");

            // lưới an toàn cuối: xóa loại/thương hiệu/sản phẩm đua với thao tác thêm KHÔNG được tự xóa dây chuyền sản phẩm
            // mới hoặc dòng chi tiết đơn hàng (chứng từ bán hàng); CSDL từ chối bằng khóa ngoại thay vì mất dữ liệu.
            modelBuilder.Entity<TuiXach>().HasOne(x => x.LoaiTui).WithMany(x => x.TuiXachs).HasForeignKey(x => x.maLoai).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<TuiXach>().HasOne(x => x.ThuongHieu).WithMany(x => x.TuiXachs).HasForeignKey(x => x.maThuongHieu).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<ChiTietDonHang>().HasOne(x => x.TuiXach).WithMany(x => x.ChiTietDonHangs).HasForeignKey(x => x.maTui).OnDelete(DeleteBehavior.Restrict);

            // tài khoản - khách hàng: 1-1
            modelBuilder.Entity<KhachHang>()
                .HasOne(kh => kh.TaiKhoan)
                .WithOne(tk => tk.KhachHang)
                .HasForeignKey<KhachHang>(kh => kh.maTK);

            // khách hàng - giỏ hàng: 1-1
            modelBuilder.Entity<GioHang>()
                .HasOne(gh => gh.KhachHang)
                .WithOne(kh => kh.GioHang)
                .HasForeignKey<GioHang>(gh => gh.maKH);

            // giỏ hàng - chi tiết giỏ hàng: 1-n (composite key)
            modelBuilder.Entity<ChiTietGioHang>()
                .HasKey(ct => new { ct.maGioHang, ct.maTui });

            modelBuilder.Entity<ChiTietGioHang>()
                .HasOne(ct => ct.GioHang)
                .WithMany(gh => gh.ChiTietGioHangs)
                .HasForeignKey(ct => ct.maGioHang);

            modelBuilder.Entity<ChiTietGioHang>()
                .HasOne(ct => ct.TuiXach)
                .WithMany(tx => tx.ChiTietGioHangs)
                .HasForeignKey(ct => ct.maTui);

            // túi xách - hình ảnh: 1-n
            modelBuilder.Entity<HinhAnhTui>()
                .HasOne(ha => ha.TuiXach)
                .WithMany(tx => tx.HinhAnhTuis)
                .HasForeignKey(ha => ha.maTui);

            // khách hàng - đơn hàng: 1-n
            modelBuilder.Entity<DonHang>()
                .HasOne(dh => dh.KhachHang)
                .WithMany(kh => kh.DonHangs)
                .HasForeignKey(dh => dh.maKH);

            // đơn hàng - chi tiết đơn hàng: 1-n (khóa chính kết hợp)
            modelBuilder.Entity<ChiTietDonHang>()
                .HasKey(ct => new { ct.maDH, ct.maTui });

            modelBuilder.Entity<ChiTietDonHang>()
                .HasOne(ct => ct.DonHang)
                .WithMany(dh => dh.ChiTietDonHangs)
                .HasForeignKey(ct => ct.maDH);

            modelBuilder.Entity<ChiTietDonHang>()
                .HasOne(ct => ct.TuiXach)
                .WithMany(tx => tx.ChiTietDonHangs)
                .HasForeignKey(ct => ct.maTui);

            // thương hiệu - túi xách: 1-n
            modelBuilder.Entity<TuiXach>()
                .HasOne(tx => tx.ThuongHieu)
                .WithMany(th => th.TuiXachs)
                .HasForeignKey(tx => tx.maThuongHieu);

            // loại túi - túi xách: 1-n
            modelBuilder.Entity<TuiXach>()
                .HasOne(tx => tx.LoaiTui)
                .WithMany(lt => lt.TuiXachs)
                .HasForeignKey(tx => tx.maLoai);

            // khuyến mãi - túi xách: 1-n
            modelBuilder.Entity<TuiXach>()
                .HasOne(tx => tx.KhuyenMai)
                .WithMany(km => km.TuiXachs)
                .HasForeignKey(tx => tx.maKM)
                .IsRequired(false);

            // khách hàng - cuộc trò chuyện với nhân viên: 1-1 (mỗi khách đúng một cuộc)
            modelBuilder.Entity<CuocTroChuyen>()
                .HasOne(c => c.KhachHang)
                .WithOne()
                .HasForeignKey<CuocTroChuyen>(c => c.maKH);

            // cuộc trò chuyện - tin nhắn: 1-n; tra cứu theo cuộc trò chuyện và thời gian
            modelBuilder.Entity<TinNhan>()
                .HasOne(t => t.CuocTroChuyen)
                .WithMany(c => c.TinNhans)
                .HasForeignKey(t => t.maCTC);

            modelBuilder.Entity<TinNhan>()
                .HasIndex(t => new { t.maCTC, t.guiLuc });

            // nhân viên đã trả lời: giữ liên kết tới tài khoản, không cho xóa tài khoản làm mất lịch sử
            modelBuilder.Entity<TinNhan>()
                .HasOne<TaiKhoan>()
                .WithMany()
                .HasForeignKey(t => t.maTKNhanVien)
                .OnDelete(DeleteBehavior.Restrict);

            // bảng cache ngày lễ riêng (không gộp vào KhuyenMai): duy nhất theo (Ngay, Ten) và tra cứu nhanh theo năm
            modelBuilder.Entity<NgayLe>()
                .ToTable("NgayLeCache");
            modelBuilder.Entity<NgayLe>()
                .HasIndex(n => new { n.Ngay, n.Ten })
                .IsUnique();
            modelBuilder.Entity<NgayLe>()
                .HasIndex(n => n.Nam);

            modelBuilder.Entity<ApiCacheEntry>()
                .ToTable("ApiCache");
            modelBuilder.Entity<ApiCacheEntry>()
                .HasIndex(a => a.Khoa)
                .IsUnique();
            modelBuilder.Entity<ApiCacheEntry>()
                .HasIndex(a => new { a.Nguon, a.HetHanLuc });
            modelBuilder.Entity<ApiCacheEntry>()
                .HasIndex(a => new { a.Nguon, a.LanTruyCapCuoi });

            modelBuilder.Entity<PasswordResetToken>()
                .ToTable("PasswordResetTokens");
            modelBuilder.Entity<PasswordResetToken>()
                .HasIndex(t => t.TokenHash)
                .IsUnique();
            modelBuilder.Entity<PasswordResetToken>()
                .HasIndex(t => t.HetHan);
            modelBuilder.Entity<PasswordResetToken>()
                .HasIndex(t => t.maTK);
            modelBuilder.Entity<PasswordResetToken>()
                .HasOne(t => t.TaiKhoan)
                .WithMany()
                .HasForeignKey(t => t.maTK)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<CauHinhCuaHang>()
                .ToTable("CauHinhCuaHang", t =>
                    t.HasCheckConstraint("CK_CauHinhCuaHang_KieuDuLieu", "[KieuDuLieu] IN (N'string', N'decimal', N'int', N'bool')"));
            modelBuilder.Entity<CauHinhCuaHang>()
                .HasOne(x => x.NguoiCapNhat)
                .WithMany()
                .HasForeignKey(x => x.CapNhatBoi)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<NhatKyCauHinh>()
                .ToTable("NhatKyCauHinh");
            modelBuilder.Entity<NhatKyCauHinh>()
                .HasIndex(x => new { x.Khoa, x.SuaLuc });
            modelBuilder.Entity<NhatKyCauHinh>()
                .HasIndex(x => x.SuaLuc);
            modelBuilder.Entity<NhatKyCauHinh>()
                .HasOne(x => x.NguoiSua)
                .WithMany()
                .HasForeignKey(x => x.NguoiSuaId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<PhiVanChuyenKhuVuc>()
                .ToTable("PhiVanChuyenKhuVuc", t =>
                {
                    t.HasCheckConstraint("CK_PhiVanChuyenKhuVuc_PhiShip", "[PhiShip] >= 0");
                    t.HasCheckConstraint("CK_PhiVanChuyenKhuVuc_NguongMienPhi", "[NguongMienPhi] IS NULL OR [NguongMienPhi] >= 0");
                });
            modelBuilder.Entity<PhiVanChuyenKhuVuc>()
                .HasIndex(x => x.MaKhuVuc)
                .IsUnique();
            modelBuilder.Entity<PhiVanChuyenKhuVuc>()
                .HasIndex(x => new { x.TinhThanh, x.QuanHuyen });

            modelBuilder.Entity<GiaoDichNganHang>()
                .ToTable("GiaoDichNganHang", t =>
                {
                    t.HasCheckConstraint("CK_GiaoDichNganHang_SoTien", "[SoTien] > 0");
                    t.HasCheckConstraint("CK_GiaoDichNganHang_TrangThaiXuLy",
                        $"[TrangThaiXuLy] IN (N'{BankTransactionStatus.DaKhop}', N'{BankTransactionStatus.CanHoanTien}', N'{BankTransactionStatus.CanXuLyTay}', N'{BankTransactionStatus.KhongKhopDon}')");
                });
            modelBuilder.Entity<GiaoDichNganHang>()
                .HasIndex(x => x.MaGiaoDich)
                .IsUnique();
            modelBuilder.Entity<GiaoDichNganHang>()
                .HasIndex(x => new { x.TrangThaiXuLy, x.DaXuLyThuCong });
            modelBuilder.Entity<GiaoDichNganHang>()
                .HasOne(x => x.DonHang)
                .WithMany()
                .HasForeignKey(x => x.MaDH)
                .OnDelete(DeleteBehavior.SetNull);
        }

        // ràng buộc CHECK ở tầng CSDL: lớp bảo vệ cuối cùng, kể cả khi code C# có lỗi
        // hoặc dữ liệu được sửa trực tiếp bằng SQL.
        private static void ConfigureCheckConstraints(ModelBuilder modelBuilder)
        {
            // tiền tố N'...' bắt buộc để SQL Server so sánh chuỗi Unicode (có dấu tiếng Việt).
            var trangThaiHopLe = string.Join(", ", new[]
            {
                OrderStatus.ChoDuyet, OrderStatus.DangGiao, OrderStatus.HoanTat, OrderStatus.DaHuy
            }.Select(s => $"N'{s}'"));

            modelBuilder.Entity<TuiXach>().ToTable(t =>
            {
                t.HasCheckConstraint("CK_TuiXach_soLuong", "[soLuong] >= 0");
                t.HasCheckConstraint("CK_TuiXach_donGia", "[donGia] >= 0");
            });

            modelBuilder.Entity<ChiTietGioHang>().ToTable(t =>
                t.HasCheckConstraint("CK_ChiTietGioHang_soLuong", "[soLuong] > 0"));

            modelBuilder.Entity<DonHang>().ToTable(t =>
            {
                t.HasCheckConstraint("CK_DonHang_tongTien", "[tongTien] >= 0");
                t.HasCheckConstraint("CK_DonHang_phiGoiQua", "[phiGoiQua] >= 0");
                t.HasCheckConstraint("CK_DonHang_phiVanChuyen", "[phiVanChuyen] >= 0");
                t.HasCheckConstraint("CK_DonHang_khungGioGiao",
                    $"[khungGioGiao] IS NULL OR [khungGioGiao] IN (N'{DeliverySchedule.Morning}', N'{DeliverySchedule.Afternoon}', N'{DeliverySchedule.Evening}')");
                t.HasCheckConstraint("CK_DonHang_trangThai", $"[trangThai] IN ({trangThaiHopLe})");
                t.HasCheckConstraint("CK_DonHang_phuongThucThanhToan",
                    $"[phuongThucThanhToan] IN (N'{PaymentMethod.COD}', N'{PaymentMethod.ChuyenKhoan}')");
                t.HasCheckConstraint("CK_DonHang_trangThaiThanhToan",
                    $"[trangThaiThanhToan] IN (N'{PaymentStatus.ChuaThanhToan}', N'{PaymentStatus.ChoXacNhan}', N'{PaymentStatus.DaThanhToan}')");
            });

            // tin nhắn không được rỗng (chỉ khoảng trắng) ở tầng CSDL
            modelBuilder.Entity<TinNhan>().ToTable(t =>
                t.HasCheckConstraint("CK_TinNhan_noiDung", "LEN(LTRIM(RTRIM([noiDung]))) > 0"));

            modelBuilder.Entity<ChiTietDonHang>().ToTable(t =>
            {
                t.HasCheckConstraint("CK_ChiTietDonHang_soLuong", "[soLuong] > 0");
                t.HasCheckConstraint("CK_ChiTietDonHang_donGia", "[donGia] >= 0");
                t.HasCheckConstraint("CK_ChiTietDonHang_thanhTien", "[thanhTien] >= 0");
            });
        }
    }
}
