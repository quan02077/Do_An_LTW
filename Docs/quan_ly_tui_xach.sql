/* =====================================================================
   quan_ly_tui_xach.sql  -  SCHEMA ĐẦY ĐỦ theo model hiện tại (EF Core 8)
   ---------------------------------------------------------------------
   Nguồn sự thật: DoAnLTW/DoAnLTW/Models + DbContext_TuiXach + Migrations
   (đối chiếu bằng `dotnet ef dbcontext script` và `dotnet ef database update`).
   Chi tiết từng migration: xem Docs/SQL_CHANGELOG.md.

   CÁCH DÙNG
   - Chạy bằng SSMS/Azure Data Studio, hoặc: sqlcmd -S <server> -d <db> -E -f 65001 -i quan_ly_tui_xach.sql
     (-f 65001 để đọc đúng tiếng Việt UTF-8).
   - Tạo CSDL trống rồi chạy script này trong đúng CSDL đó, ví dụ:
         CREATE DATABASE QL_TuiXach;   -- tên khớp ConnectionStrings:DefaultConnection
         GO
         USE QL_TuiXach;
         GO
     (script KHÔNG tự CREATE DATABASE/USE để tránh chạy nhầm CSDL).
   - Script tự ghi bảng __EFMigrationsHistory, nên sau đó `dotnet ef database update`
     sẽ không tạo lại bảng. Nếu CSDL ĐÃ có sẵn dữ liệu thì KHÔNG chạy lại script này:
     chỉ chạy `dotnet ef database update` (xem SQL_CHANGELOG.md).
   - Mật khẩu mẫu: script chỉ nạp giá trị giữ chỗ; app sẽ băm mật khẩu khi khởi động
     (DbInitializer.HashLegacyPasswordsAsync). Tài khoản mẫu nên được đặt lại mật khẩu
     (hoặc để trống bảng và để app tự seed khi CSDL chưa có túi xách).

   QUY ƯỚC ĐÁNH DẤU (tìm nhanh bằng Ctrl+F "[MỚI]" hoặc "[ĐỔI]")
     -- [MỚI][PR #N | commit xxxxxxx / TênMigration: tính năng]  : bảng/cột/index/check MỚI so với bản cũ
     -- [ĐỔI] ...                                                 : đổi tên/đổi kiểu/đổi ràng buộc so với bản cũ
     Migration cũ (trước khi nhóm đánh số PR) ghi theo commit thay vì PR.

   =====================================================================
   THAY ĐỔI SO VỚI BẢN CŨ (11 bảng chữ thường: taikhoan ... chitietdonhang)
   =====================================================================
   0) ĐỔI CHUNG (mọi bảng cũ): tên bảng/cột đổi từ chữ thường sang EF
      (taikhoan -> TaiKhoans, maTK, tenDangNhap ...); VARCHAR -> nvarchar;
      DATE/DATETIME -> datetime2; bỏ DEFAULT GETDATE()/1/0 ở cột cũ; CHECK/UNIQUE
      cũ được đặt lại tên (CK_TuiXach_donGia ...) hoặc thành unique index (IX_...).
      Bỏ CK_taikhoan_vaitro, CK_khuyenmai_phantram, CK_khuyenmai_ngay,
      CK_hinhanhtui_thutu, UQ_hinhanhtui_thutu (model không còn các ràng buộc này).

   1) BẢNG MỚI (30) và migration tạo ra:
      ApiCache ............ AddApiCache (PR #71)
      BangGiaThuCus ....... AddTradeInRequests (PR #75)
      BannerAnhCache ...... AddBannerAnhCache (+ ExtendBannerAnhCache)
      CauHinhCuaHang ...... AddStoreSettings (PR #74)
      NhatKyCauHinh ....... AddStoreSettings (PR #74)
      CuocTroChuyens ...... ThemTroChuyenNhanVien
      TinNhans ............ ThemTroChuyenNhanVien
      DanhGias ............ AddReviewsAndWishlist (PR #68)
      YeuThichs ........... AddReviewsAndWishlist (PR #68)
      DiaChiGiaoHangs ..... AddAddressBook (PR #75)
      DipTangs ............ AddGiftOccasions (PR #74)
      TuiXachDipTang ...... AddGiftOccasions (PR #74)
      DonHangLichSus ...... AddOrderTimeline (PR #75)
      GiaoDichNganHang .... AddBankWebhookTransactions (PR #74)
      GoiTraGops .......... AddInstallmentPlans (PR #75)
      KhuyenMaiSuDungs .... AddPromotionUsageLimits (PR #75)
      LichSuTonKhos ....... AddStockLedgerAndReceipts (PR #74)
      PhieuNhapKhos ....... AddStockLedgerAndReceipts (PR #74)
      DongPhieuNhapKhos ... AddStockLedgerAndReceipts (PR #74)
      MaXacMinhEmails ..... AddEmailVerification (PR #75)
      NhatKyEmails ........ AddEmailVerification (PR #75)
      NgayLeCache ......... AddNgayLeCache
      PasswordResetTokens . AddPasswordResetTokens (PR #72)
      PhiVanChuyenKhuVuc .. AddRegionalShippingFees (PR #74)
      SerialTuis .......... AddBagWarrantySerials (PR #75)
      ThongSoTuis ......... AddProductSpecifications (PR #74)
      YeuCauThietKes ...... AddCustomDesignRequests (PR #74)
      AnhThamKhaoThietKes . AddCustomDesignRequests (PR #74)
      YeuCauThuCus ........ AddTradeInRequests (PR #75)
      AnhThuCus ........... AddTradeInRequests (PR #75)

   2) CỘT MỚI THÊM VÀO BẢNG CŨ (theo bảng):
      TaiKhoans : PhienQuyen (AddAccountPhienQuyen, PR #72); EmailDaXacMinh (AddEmailVerification, PR #75)
      KhachHangs: isVip (AddIsVip); ngaySinh (AddBirthdayDiscount)
      KhuyenMais: maGiamGia (AddBirthdayDiscount); GioiHanMoiNguoi, TongLuotToiDa, DonToiThieu (AddPromotionUsageLimits, PR #75)
      TuiXachs  : NgayTao (AddComputedProductBadges, PR #74); RowVersion [rowversion] (AddRaceSafetyConstraints, PR #71)
      DonHangs  : tenNguoiNhan, sdtNguoiNhan, phuongThucThanhToan, ghiChu (AddCheckoutOptionsToDonHang)
                  maGiamGia, soTienGiamGia (AddBirthdayDiscount)
                  trangThaiThanhToan, ngayThanhToan (AddOrderPaymentStatus)
                  laQuaTang, goiQua, phiGoiQua, anGiaTrenPhieu, loiNhanThiep, ngayHenGiao, khungGioGiao (AddGiftAndScheduledDelivery, PR #74)
                  phiVanChuyen, khuVucGiao, thoiGianGiaoDuKien (AddRegionalShippingFees, PR #74)
                  canHoanTien, canXuLyThanhToan (AddBankWebhookTransactions, PR #74)
                  khoaDatHang [uniqueidentifier] (AddRaceSafetyConstraints, PR #71)
      (BannerAnhCache - bảng mới - có thêm cột ContentType, Khoa, NguonAnh ở ExtendBannerAnhCache)
      Các bảng còn lại (ThuongHieus, LoaiTuis, HinhAnhTuis, GioHangs, ChiTietGioHangs, ChiTietDonHangs): không thêm cột.

   3) INDEX / UNIQUE MỚI TRÊN BẢNG CŨ:
      IX_KhachHangs_email (UNIQUE lọc) ........ AddRaceSafetyConstraints
      IX_DonHangs_khoaDatHang (UNIQUE lọc) .... AddRaceSafetyConstraints
      IX_TaiKhoans_tenDangNhap / IX_ThuongHieus_tenThuongHieu / IX_LoaiTuis_tenLoai (unique index, thay UNIQUE cũ) .. AddRaceSafetyConstraints
      IX_DonHangs_maKH_maGiamGia_ngayDat, IX_KhuyenMais_maGiamGia (UNIQUE lọc) .. AddBirthdayDiscount
      IX_* khóa ngoại tự động (TuiXachs, ChiTietDonHangs, ChiTietGioHangs, HinhAnhTuis) .. InitialCreate
      CHECK mới trên DonHangs: trangThai, phuongThucThanhToan, trangThaiThanhToan, khungGioGiao, phiGoiQua, phiVanChuyen
      Index/unique của các bảng mới được đánh dấu cạnh từng index ở PHẦN 2.

   4) ROWVERSION (kiểm soát đồng thời lạc quan): TuiXachs.RowVersion (AddRaceSafetyConstraints, PR #71).

   5) DỮ LIỆU: migration SplitBackOfficeRoles đổi vaiTro "Người bán" -> "Quản trị viên" (admin)
      / "Nhân viên bán hàng". Script này đã dùng giá trị mới.
   ===================================================================== */

SET QUOTED_IDENTIFIER ON;  -- bắt buộc cho filtered index (sqlcmd mặc định OFF)
GO
SET ANSI_NULLS ON;
GO

-- =====================================================================
-- PHẦN 1: BẢNG (thứ tự đã sắp để FK tạo được)
-- =====================================================================

-- [MỚI][PR #71 / AddApiCache: cache API ngoài] bảng mới `ApiCache`
CREATE TABLE [ApiCache] (
    [Id] int NOT NULL IDENTITY,
    [Khoa] nvarchar(300) NOT NULL,
    [Nguon] nvarchar(40) NOT NULL,
    [ContentType] nvarchar(100) NOT NULL,
    [DuLieu] varbinary(max) NOT NULL,
    [TaoLuc] datetime2 NOT NULL,
    [HetHanLuc] datetime2 NULL,
    [LanTruyCapCuoi] datetime2 NOT NULL,
    [KichThuoc] int NOT NULL,
    CONSTRAINT [PK_ApiCache] PRIMARY KEY ([Id])
);
GO

-- [MỚI][PR #75 / AddTradeInRequests: thu cũ đổi mới] bảng mới `BangGiaThuCus`
CREATE TABLE [BangGiaThuCus] (
    [Id] int NOT NULL IDENTITY,
    [Hang] nvarchar(30) NOT NULL,
    [TinhTrang] nvarchar(1) NOT NULL,
    [GiaThu] decimal(15,2) NOT NULL,
    [CapNhatLuc] datetime2 NOT NULL,
    CONSTRAINT [PK_BangGiaThuCus] PRIMARY KEY ([Id])
);
GO

-- [MỚI][commit 1baa293 / AddBannerAnhCache: cache ảnh banner] bảng mới `BannerAnhCache`
CREATE TABLE [BannerAnhCache] (
    [Hash] nvarchar(16) NOT NULL,
    [TuKhoa] nvarchar(max) NOT NULL,
    [DuLieu] varbinary(max) NOT NULL,
    [CreditUrl] nvarchar(max) NOT NULL,
    [CapNhatLuc] datetime2 NOT NULL,
    -- [MỚI][commit 732829c / ExtendBannerAnhCache: mở rộng cache ảnh banner] (thêm sau khi bảng đã tạo)
    [Khoa] nvarchar(80) NULL,
    -- [MỚI][commit 732829c / ExtendBannerAnhCache: mở rộng cache ảnh banner] (thêm sau khi bảng đã tạo)
    [NguonAnh] nvarchar(20) NOT NULL DEFAULT (N'pixabay'),
    -- [MỚI][commit 732829c / ExtendBannerAnhCache: mở rộng cache ảnh banner] (thêm sau khi bảng đã tạo)
    [ContentType] nvarchar(50) NOT NULL DEFAULT (N'image/jpeg'),
    CONSTRAINT [PK_BannerAnhCache] PRIMARY KEY ([Hash])
);
GO

-- [MỚI][PR #74 / AddGiftOccasions: dịp tặng quà] bảng mới `DipTangs`
CREATE TABLE [DipTangs] (
    [Id] int NOT NULL IDENTITY,
    [Ten] nvarchar(80) NOT NULL,
    [Slug] nvarchar(80) NOT NULL,
    CONSTRAINT [PK_DipTangs] PRIMARY KEY ([Id])
);
GO

-- [MỚI][PR #75 / AddInstallmentPlans: trả góp] bảng mới `GoiTraGops`
CREATE TABLE [GoiTraGops] (
    [Id] int NOT NULL IDENTITY,
    [SoThang] int NOT NULL,
    [LaiSuatNamPhanTram] decimal(5,2) NOT NULL,
    [PhiPhanTram] decimal(5,2) NOT NULL,
    [KichHoat] bit NOT NULL,
    [CapNhatLuc] datetime2 NOT NULL,
    CONSTRAINT [PK_GoiTraGops] PRIMARY KEY ([Id])
);
GO

-- [ĐỔI] bảng cũ `khuyenmai` -> `KhuyenMais` (tên bảng PascalCase, tên cột camelCase do EF sinh)
CREATE TABLE [KhuyenMais] (
    [maKM] int NOT NULL IDENTITY,
    [tenKM] nvarchar(100) NOT NULL,
    -- [ĐỔI] bỏ CK_khuyenmai_phantram (giữ kiểu decimal(5,2); app tự validate 0-100)
    [phanTramGiam] decimal(5,2) NOT NULL,
    -- [ĐỔI] DATE -> datetime2; bỏ CK_khuyenmai_ngay
    [ngayBatDau] datetime2 NOT NULL,
    -- [ĐỔI] DATE -> datetime2
    [ngayKetThuc] datetime2 NOT NULL,
    -- [ĐỔI] bỏ DEFAULT 1 (app luôn gán giá trị)
    [trangThai] bit NOT NULL,
    -- [MỚI][commit c63fee9 / AddBirthdayDiscount: mã giảm giá & sinh nhật]
    [maGiamGia] nvarchar(30) NULL,
    -- [MỚI][PR #75 / AddPromotionUsageLimits: giới hạn lượt dùng mã giảm giá]
    [GioiHanMoiNguoi] int NOT NULL DEFAULT (0),
    -- [MỚI][PR #75 / AddPromotionUsageLimits: giới hạn lượt dùng mã giảm giá]
    [TongLuotToiDa] int NULL,
    -- [MỚI][PR #75 / AddPromotionUsageLimits: giới hạn lượt dùng mã giảm giá]
    [DonToiThieu] decimal(15,2) NULL,
    CONSTRAINT [PK_KhuyenMais] PRIMARY KEY ([maKM])
);
GO

-- [ĐỔI] bảng cũ `loaitui` -> `LoaiTuis` (tên bảng PascalCase, tên cột camelCase do EF sinh)
CREATE TABLE [LoaiTuis] (
    [maLoai] int NOT NULL IDENTITY,
    [tenLoai] nvarchar(100) NOT NULL,
    CONSTRAINT [PK_LoaiTuis] PRIMARY KEY ([maLoai])
);
GO

-- [MỚI][commit 39b05ba / AddNgayLeCache: cache ngày lễ] bảng mới `NgayLeCache`
CREATE TABLE [NgayLeCache] (
    [Id] int NOT NULL IDENTITY,
    [Ngay] date NOT NULL,
    [Ten] nvarchar(200) NOT NULL,
    [Nam] int NOT NULL,
    [NguonDuLieu] nvarchar(50) NOT NULL,
    [CapNhatLuc] datetime2 NOT NULL,
    CONSTRAINT [PK_NgayLeCache] PRIMARY KEY ([Id])
);
GO

-- [MỚI][PR #75 / AddEmailVerification: xác minh email OTP] bảng mới `NhatKyEmails`
CREATE TABLE [NhatKyEmails] (
    [Id] bigint NOT NULL IDENTITY,
    [Loai] nvarchar(30) NOT NULL,
    [TrangThai] nvarchar(30) NOT NULL,
    [NguoiNhan] nvarchar(120) NULL,
    [Luc] datetime2 NOT NULL,
    CONSTRAINT [PK_NhatKyEmails] PRIMARY KEY ([Id])
);
GO

-- [MỚI][PR #74 / AddRegionalShippingFees: phí ship theo khu vực] bảng mới `PhiVanChuyenKhuVuc`
CREATE TABLE [PhiVanChuyenKhuVuc] (
    [Id] int NOT NULL IDENTITY,
    [MaKhuVuc] nvarchar(40) NOT NULL,
    [TenKhuVuc] nvarchar(120) NOT NULL,
    [TinhThanh] nvarchar(100) NOT NULL,
    [QuanHuyen] nvarchar(100) NULL,
    [PhiShip] decimal(15,2) NOT NULL,
    [NguongMienPhi] decimal(15,2) NULL,
    [ThoiGianGiaoDuKien] nvarchar(60) NOT NULL,
    [HoatDong] bit NOT NULL,
    [ThuTu] int NOT NULL,
    CONSTRAINT [PK_PhiVanChuyenKhuVuc] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_PhiVanChuyenKhuVuc_NguongMienPhi] CHECK ([NguongMienPhi] IS NULL OR [NguongMienPhi] >= 0),
    CONSTRAINT [CK_PhiVanChuyenKhuVuc_PhiShip] CHECK ([PhiShip] >= 0)
);
GO

-- [ĐỔI] bảng cũ `taikhoan` -> `TaiKhoans` (tên bảng PascalCase, tên cột camelCase do EF sinh)
CREATE TABLE [TaiKhoans] (
    [maTK] int NOT NULL IDENTITY,
    -- [ĐỔI] VARCHAR(50) -> nvarchar(50); cột cũ tendangnhap
    [tenDangNhap] nvarchar(50) NOT NULL,
    -- [ĐỔI] VARCHAR(255) -> nvarchar(255); nay lưu HASH (PasswordService), không còn plaintext
    [matKhau] nvarchar(255) NOT NULL,
    -- [ĐỔI] bỏ CHECK cũ; giá trị mới: Quản trị viên / Nhân viên bán hàng / Khách hàng (SplitBackOfficeRoles, "Người bán" cũ đã được chuyển)
    [vaiTro] nvarchar(20) NOT NULL,
    -- [MỚI][PR #72 / AddAccountPhienQuyen: phiên quyền tài khoản]
    [PhienQuyen] int NOT NULL DEFAULT 1,
    -- [MỚI][PR #75 / AddEmailVerification: xác minh email OTP]
    [EmailDaXacMinh] bit NOT NULL DEFAULT (CONVERT([bit],(1))),
    CONSTRAINT [PK_TaiKhoans] PRIMARY KEY ([maTK])
);
GO

-- [ĐỔI] bảng cũ `thuonghieu` -> `ThuongHieus` (tên bảng PascalCase, tên cột camelCase do EF sinh)
CREATE TABLE [ThuongHieus] (
    [maThuongHieu] int NOT NULL IDENTITY,
    [tenThuongHieu] nvarchar(100) NOT NULL,
    CONSTRAINT [PK_ThuongHieus] PRIMARY KEY ([maThuongHieu])
);
GO

-- [MỚI][PR #74 / AddStoreSettings: cấu hình cửa hàng] bảng mới `CauHinhCuaHang`
CREATE TABLE [CauHinhCuaHang] (
    [Khoa] nvarchar(64) NOT NULL,
    [GiaTri] nvarchar(500) NOT NULL,
    [KieuDuLieu] nvarchar(20) NOT NULL,
    [MoTa] nvarchar(200) NULL,
    [CapNhatLuc] datetime2 NOT NULL,
    [CapNhatBoi] int NULL,
    CONSTRAINT [PK_CauHinhCuaHang] PRIMARY KEY ([Khoa]),
    CONSTRAINT [CK_CauHinhCuaHang_KieuDuLieu] CHECK ([KieuDuLieu] IN (N'string', N'decimal', N'int', N'bool')),
    CONSTRAINT [FK_CauHinhCuaHang_TaiKhoans_CapNhatBoi] FOREIGN KEY ([CapNhatBoi]) REFERENCES [TaiKhoans] ([maTK]) ON DELETE SET NULL
);
GO

-- [ĐỔI] bảng cũ `khachhang` -> `KhachHangs` (tên bảng PascalCase, tên cột camelCase do EF sinh)
CREATE TABLE [KhachHangs] (
    [maKH] int NOT NULL IDENTITY,
    [maTK] int NOT NULL,
    [hoTen] nvarchar(100) NOT NULL,
    -- [ĐỔI] VARCHAR(100) -> nvarchar(100); nay UNIQUE (IX_KhachHangs_email)
    [email] nvarchar(100) NULL,
    -- [ĐỔI] VARCHAR(15) -> nvarchar(15)
    [sdt] nvarchar(15) NULL,
    [diaChi] nvarchar(255) NULL,
    -- [MỚI][commit 9e97082 / AddIsVip: khách VIP]
    [isVip] bit NOT NULL DEFAULT (CONVERT([bit],(0))),
    -- [MỚI][commit c63fee9 / AddBirthdayDiscount: mã giảm giá & sinh nhật]
    [ngaySinh] date NULL,
    CONSTRAINT [PK_KhachHangs] PRIMARY KEY ([maKH]),
    CONSTRAINT [FK_KhachHangs_TaiKhoans_maTK] FOREIGN KEY ([maTK]) REFERENCES [TaiKhoans] ([maTK]) ON DELETE CASCADE
);
GO

-- [MỚI][PR #75 / AddEmailVerification: xác minh email OTP] bảng mới `MaXacMinhEmails`
CREATE TABLE [MaXacMinhEmails] (
    [Id] int NOT NULL IDENTITY,
    [MaTK] int NOT NULL,
    [MaBam] nvarchar(64) NOT NULL,
    [Muoi] nvarchar(32) NOT NULL,
    [HetHan] datetime2 NOT NULL,
    [SoLanThu] int NOT NULL,
    [DaDung] bit NOT NULL,
    [GuiLuc] datetime2 NOT NULL,
    CONSTRAINT [PK_MaXacMinhEmails] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_MaXacMinhEmails_TaiKhoans_MaTK] FOREIGN KEY ([MaTK]) REFERENCES [TaiKhoans] ([maTK]) ON DELETE CASCADE
);
GO

-- [MỚI][PR #74 / AddStoreSettings: cấu hình cửa hàng] bảng mới `NhatKyCauHinh`
CREATE TABLE [NhatKyCauHinh] (
    [Id] int NOT NULL IDENTITY,
    [Khoa] nvarchar(64) NOT NULL,
    [GiaTriCu] nvarchar(500) NULL,
    [GiaTriMoi] nvarchar(500) NULL,
    [NguoiSuaId] int NULL,
    [NguoiSuaTen] nvarchar(100) NOT NULL,
    [SuaLuc] datetime2 NOT NULL,
    CONSTRAINT [PK_NhatKyCauHinh] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_NhatKyCauHinh_TaiKhoans_NguoiSuaId] FOREIGN KEY ([NguoiSuaId]) REFERENCES [TaiKhoans] ([maTK]) ON DELETE SET NULL
);
GO

-- [MỚI][PR #72 / AddPasswordResetTokens: token đặt lại mật khẩu] bảng mới `PasswordResetTokens`
CREATE TABLE [PasswordResetTokens] (
    [Id] int NOT NULL IDENTITY,
    [TokenHash] nvarchar(64) NOT NULL,
    [maTK] int NOT NULL,
    [TaoLuc] datetime2 NOT NULL,
    [HetHan] datetime2 NOT NULL,
    [UsedAt] datetime2 NULL,
    CONSTRAINT [PK_PasswordResetTokens] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_PasswordResetTokens_TaiKhoans_maTK] FOREIGN KEY ([maTK]) REFERENCES [TaiKhoans] ([maTK]) ON DELETE CASCADE
);
GO

-- [MỚI][PR #74 / AddStockLedgerAndReceipts: sổ kho & phiếu nhập] bảng mới `PhieuNhapKhos`
CREATE TABLE [PhieuNhapKhos] (
    [Id] bigint NOT NULL IDENTITY,
    [MaYeuCau] nvarchar(64) NOT NULL,
    [GhiChu] nvarchar(300) NULL,
    [TaoLuc] datetime2 NOT NULL,
    [NguoiThucHienId] int NULL,
    CONSTRAINT [PK_PhieuNhapKhos] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_PhieuNhapKhos_TaiKhoans_NguoiThucHienId] FOREIGN KEY ([NguoiThucHienId]) REFERENCES [TaiKhoans] ([maTK]) ON DELETE SET NULL
);
GO

-- [ĐỔI] bảng cũ `tuixach` -> `TuiXachs` (tên bảng PascalCase, tên cột camelCase do EF sinh)
CREATE TABLE [TuiXachs] (
    [maTui] int NOT NULL IDENTITY,
    [tenTui] nvarchar(150) NOT NULL,
    [maThuongHieu] int NOT NULL,
    [maLoai] int NOT NULL,
    [donGia] decimal(15,2) NOT NULL,
    [soLuong] int NOT NULL,
    [moTa] nvarchar(max) NULL,
    -- [MỚI][PR #74 / AddComputedProductBadges: badge sản phẩm tính tự động]
    [NgayTao] datetime2 NOT NULL DEFAULT ('0001-01-01T00:00:00.0000000'),
    -- [MỚI][PR #71 / AddRaceSafetyConstraints: chống đua dữ liệu (RowVersion, khóa đặt hàng, unique)]
    [RowVersion] rowversion NULL,
    [badge] nvarchar(50) NULL,
    [maKM] int NULL,
    CONSTRAINT [PK_TuiXachs] PRIMARY KEY ([maTui]),
    -- [ĐỔI][commit ff59e09 / AddCartOrderCheckConstraints: CHECK giỏ hàng/đơn hàng/tồn kho] (tên cũ CK_tuixach_dongia)
    CONSTRAINT [CK_TuiXach_donGia] CHECK ([donGia] >= 0),
    -- [ĐỔI][commit ff59e09 / AddCartOrderCheckConstraints: CHECK giỏ hàng/đơn hàng/tồn kho] (tên cũ CK_tuixach_soluong)
    CONSTRAINT [CK_TuiXach_soLuong] CHECK ([soLuong] >= 0),
    CONSTRAINT [FK_TuiXachs_KhuyenMais_maKM] FOREIGN KEY ([maKM]) REFERENCES [KhuyenMais] ([maKM]),
    CONSTRAINT [FK_TuiXachs_LoaiTuis_maLoai] FOREIGN KEY ([maLoai]) REFERENCES [LoaiTuis] ([maLoai]) ON DELETE NO ACTION,
    CONSTRAINT [FK_TuiXachs_ThuongHieus_maThuongHieu] FOREIGN KEY ([maThuongHieu]) REFERENCES [ThuongHieus] ([maThuongHieu]) ON DELETE NO ACTION
);
GO

-- [MỚI][commit 11576b1 / ThemTroChuyenNhanVien: chat khách hàng - nhân viên] bảng mới `CuocTroChuyens`
CREATE TABLE [CuocTroChuyens] (
    [maCTC] int NOT NULL IDENTITY,
    [maKH] int NOT NULL,
    [capNhatLuc] datetime2 NOT NULL,
    CONSTRAINT [PK_CuocTroChuyens] PRIMARY KEY ([maCTC]),
    CONSTRAINT [FK_CuocTroChuyens_KhachHangs_maKH] FOREIGN KEY ([maKH]) REFERENCES [KhachHangs] ([maKH]) ON DELETE CASCADE
);
GO

-- [MỚI][PR #75 / AddAddressBook: sổ địa chỉ] bảng mới `DiaChiGiaoHangs`
CREATE TABLE [DiaChiGiaoHangs] (
    [Id] int NOT NULL IDENTITY,
    [MaKH] int NOT NULL,
    [Nhan] nvarchar(20) NOT NULL,
    [TenNguoiNhan] nvarchar(100) NOT NULL,
    [Sdt] nvarchar(15) NOT NULL,
    [DiaChi] nvarchar(255) NOT NULL,
    [TinhThanh] nvarchar(100) NULL,
    [MacDinh] bit NOT NULL,
    [TaoLuc] datetime2 NOT NULL,
    CONSTRAINT [PK_DiaChiGiaoHangs] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_DiaChiGiaoHangs_KhachHangs_MaKH] FOREIGN KEY ([MaKH]) REFERENCES [KhachHangs] ([maKH]) ON DELETE CASCADE
);
GO

-- [ĐỔI] bảng cũ `donhang` -> `DonHangs` (tên bảng PascalCase, tên cột camelCase do EF sinh)
CREATE TABLE [DonHangs] (
    [maDH] int NOT NULL IDENTITY,
    [maKH] int NOT NULL,
    -- [ĐỔI] DATETIME DEFAULT GETDATE() -> datetime2, không default (app gán)
    [ngayDat] datetime2 NOT NULL,
    [tongTien] decimal(15,2) NOT NULL,
    -- [MỚI][commit c63fee9 / AddBirthdayDiscount: mã giảm giá & sinh nhật]
    [maGiamGia] nvarchar(30) NULL,
    -- [MỚI][commit c63fee9 / AddBirthdayDiscount: mã giảm giá & sinh nhật]
    [soTienGiamGia] decimal(15,2) NOT NULL DEFAULT (0.0),
    -- [ĐỔI] CHECK mới: Chờ duyệt / Đang giao / Hoàn tất / Đã hủy (CK_DonHang_trangThai)
    [trangThai] nvarchar(50) NOT NULL,
    [diaChiNhan] nvarchar(255) NOT NULL,
    -- [MỚI][commit e24b500 / AddCheckoutOptionsToDonHang: tùy chọn khi đặt hàng]
    [tenNguoiNhan] nvarchar(100) NOT NULL DEFAULT (N''),
    -- [MỚI][commit e24b500 / AddCheckoutOptionsToDonHang: tùy chọn khi đặt hàng]
    [sdtNguoiNhan] nvarchar(15) NOT NULL DEFAULT (N''),
    -- [MỚI][commit e24b500 / AddCheckoutOptionsToDonHang: tùy chọn khi đặt hàng]
    [phuongThucThanhToan] nvarchar(20) NOT NULL DEFAULT (N''),
    -- [MỚI][commit 5f2bb36 / AddOrderPaymentStatus: trạng thái thanh toán VietQR]
    [trangThaiThanhToan] nvarchar(20) NOT NULL DEFAULT N'ChuaThanhToan',
    -- [MỚI][commit 5f2bb36 / AddOrderPaymentStatus: trạng thái thanh toán VietQR]
    [ngayThanhToan] datetime2 NULL,
    -- [MỚI][commit e24b500 / AddCheckoutOptionsToDonHang: tùy chọn khi đặt hàng]
    [ghiChu] nvarchar(500) NULL,
    -- [MỚI][PR #74 / AddGiftAndScheduledDelivery: quà tặng & hẹn giờ giao]
    [laQuaTang] bit NOT NULL DEFAULT (CONVERT([bit],(0))),
    -- [MỚI][PR #74 / AddGiftAndScheduledDelivery: quà tặng & hẹn giờ giao]
    [goiQua] bit NOT NULL DEFAULT (CONVERT([bit],(0))),
    -- [MỚI][PR #74 / AddGiftAndScheduledDelivery: quà tặng & hẹn giờ giao]
    [phiGoiQua] decimal(15,2) NOT NULL DEFAULT (0.0),
    -- [MỚI][PR #74 / AddGiftAndScheduledDelivery: quà tặng & hẹn giờ giao]
    [anGiaTrenPhieu] bit NOT NULL DEFAULT (CONVERT([bit],(0))),
    -- [MỚI][PR #74 / AddGiftAndScheduledDelivery: quà tặng & hẹn giờ giao]
    [loiNhanThiep] nvarchar(200) NULL,
    -- [MỚI][PR #74 / AddGiftAndScheduledDelivery: quà tặng & hẹn giờ giao]
    [ngayHenGiao] datetime2 NULL,
    -- [MỚI][PR #74 / AddGiftAndScheduledDelivery: quà tặng & hẹn giờ giao]
    [khungGioGiao] nvarchar(20) NULL,
    -- [MỚI][PR #74 / AddRegionalShippingFees: phí ship theo khu vực]
    [phiVanChuyen] decimal(15,2) NOT NULL DEFAULT (0.0),
    -- [MỚI][PR #74 / AddRegionalShippingFees: phí ship theo khu vực]
    [khuVucGiao] nvarchar(160) NULL,
    -- [MỚI][PR #74 / AddRegionalShippingFees: phí ship theo khu vực]
    [thoiGianGiaoDuKien] nvarchar(60) NULL,
    -- [MỚI][PR #74 / AddBankWebhookTransactions: webhook giao dịch ngân hàng]
    [canHoanTien] bit NOT NULL DEFAULT (CONVERT([bit],(0))),
    -- [MỚI][PR #74 / AddBankWebhookTransactions: webhook giao dịch ngân hàng]
    [canXuLyThanhToan] bit NOT NULL DEFAULT (CONVERT([bit],(0))),
    -- [MỚI][PR #71 / AddRaceSafetyConstraints: chống đua dữ liệu (RowVersion, khóa đặt hàng, unique)]
    [khoaDatHang] uniqueidentifier NULL,
    CONSTRAINT [PK_DonHangs] PRIMARY KEY ([maDH]),
    -- [MỚI][PR #74 / AddGiftAndScheduledDelivery: quà tặng & hẹn giờ giao]
    CONSTRAINT [CK_DonHang_khungGioGiao] CHECK ([khungGioGiao] IS NULL OR [khungGioGiao] IN (N'08-12', N'13-17', N'18-21')),
    -- [MỚI][PR #74 / AddGiftAndScheduledDelivery: quà tặng & hẹn giờ giao]
    CONSTRAINT [CK_DonHang_phiGoiQua] CHECK ([phiGoiQua] >= 0),
    -- [MỚI][PR #74 / AddRegionalShippingFees: phí ship theo khu vực]
    CONSTRAINT [CK_DonHang_phiVanChuyen] CHECK ([phiVanChuyen] >= 0),
    -- [MỚI][commit e24b500 / AddCheckoutOptionsToDonHang: tùy chọn khi đặt hàng]
    CONSTRAINT [CK_DonHang_phuongThucThanhToan] CHECK ([phuongThucThanhToan] IN (N'COD', N'ChuyenKhoan')),
    -- [ĐỔI][commit ff59e09 / AddCartOrderCheckConstraints: CHECK giỏ hàng/đơn hàng/tồn kho] (tên cũ CK_donhang_tongtien)
    CONSTRAINT [CK_DonHang_tongTien] CHECK ([tongTien] >= 0),
    -- [MỚI][commit ff59e09 / AddCartOrderCheckConstraints: CHECK giỏ hàng/đơn hàng/tồn kho]
    CONSTRAINT [CK_DonHang_trangThai] CHECK ([trangThai] IN (N'Chờ duyệt', N'Đang giao', N'Hoàn tất', N'Đã hủy')),
    -- [MỚI][commit 5f2bb36 / AddOrderPaymentStatus: trạng thái thanh toán VietQR]
    CONSTRAINT [CK_DonHang_trangThaiThanhToan] CHECK ([trangThaiThanhToan] IN (N'ChuaThanhToan', N'ChoXacNhan', N'DaThanhToan')),
    CONSTRAINT [FK_DonHangs_KhachHangs_maKH] FOREIGN KEY ([maKH]) REFERENCES [KhachHangs] ([maKH]) ON DELETE CASCADE
);
GO

-- [ĐỔI] bảng cũ `giohang` -> `GioHangs` (tên bảng PascalCase, tên cột camelCase do EF sinh)
CREATE TABLE [GioHangs] (
    [maGioHang] int NOT NULL IDENTITY,
    [maKH] int NOT NULL,
    -- [ĐỔI] DATETIME DEFAULT GETDATE() -> datetime2, không default (app gán)
    [ngayTao] datetime2 NOT NULL,
    CONSTRAINT [PK_GioHangs] PRIMARY KEY ([maGioHang]),
    CONSTRAINT [FK_GioHangs_KhachHangs_maKH] FOREIGN KEY ([maKH]) REFERENCES [KhachHangs] ([maKH]) ON DELETE CASCADE
);
GO

-- [MỚI][PR #74 / AddCustomDesignRequests: yêu cầu thiết kế riêng] bảng mới `YeuCauThietKes`
CREATE TABLE [YeuCauThietKes] (
    [Id] int NOT NULL IDENTITY,
    [MaKH] int NOT NULL,
    [LoaiTui] nvarchar(80) NOT NULL,
    [MauSac] nvarchar(80) NOT NULL,
    [ChatLieu] nvarchar(100) NOT NULL,
    [NganSach] decimal(15,2) NOT NULL,
    [GhiChu] nvarchar(1000) NULL,
    [TrangThai] nvarchar(30) NOT NULL,
    [GiaBao] decimal(15,2) NULL,
    [PhanHoi] nvarchar(1000) NULL,
    [TaoLuc] datetime2 NOT NULL,
    [CapNhatLuc] datetime2 NOT NULL,
    CONSTRAINT [PK_YeuCauThietKes] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_YeuCauThietKe_NganSach] CHECK ([NganSach] > 0),
    CONSTRAINT [FK_YeuCauThietKes_KhachHangs_MaKH] FOREIGN KEY ([MaKH]) REFERENCES [KhachHangs] ([maKH]) ON DELETE NO ACTION
);
GO

-- [MỚI][PR #75 / AddTradeInRequests: thu cũ đổi mới] bảng mới `YeuCauThuCus`
CREATE TABLE [YeuCauThuCus] (
    [Id] int NOT NULL IDENTITY,
    [MaTra] nvarchar(16) NOT NULL,
    [MaKH] int NOT NULL,
    [LoaiTui] nvarchar(80) NOT NULL,
    [ThuongHieu] nvarchar(80) NOT NULL,
    [Hang] nvarchar(30) NOT NULL,
    [TinhTrang] nvarchar(1) NOT NULL,
    [GhiChu] nvarchar(1000) NULL,
    [GiaUocTinh] decimal(15,2) NOT NULL,
    [GiaChot] decimal(15,2) NULL,
    [PhanHoi] nvarchar(1000) NULL,
    [TrangThai] nvarchar(30) NOT NULL,
    [MaVoucher] nvarchar(20) NULL,
    [HanVoucher] datetime2 NULL,
    [MaDHSuDung] int NULL,
    [TaoLuc] datetime2 NOT NULL,
    [CapNhatLuc] datetime2 NOT NULL,
    CONSTRAINT [PK_YeuCauThuCus] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_YeuCauThuCus_KhachHangs_MaKH] FOREIGN KEY ([MaKH]) REFERENCES [KhachHangs] ([maKH]) ON DELETE NO ACTION
);
GO

-- [MỚI][PR #68 / AddReviewsAndWishlist: đánh giá & yêu thích] bảng mới `DanhGias`
CREATE TABLE [DanhGias] (
    [maDG] int NOT NULL IDENTITY,
    [maTui] int NOT NULL,
    [maKH] int NOT NULL,
    [soSao] int NOT NULL,
    [noiDung] nvarchar(1000) NULL,
    [ngayTao] datetime2 NOT NULL,
    CONSTRAINT [PK_DanhGias] PRIMARY KEY ([maDG]),
    CONSTRAINT [CK_DanhGia_soSao] CHECK ([soSao] BETWEEN 1 AND 5),
    CONSTRAINT [FK_DanhGias_KhachHangs_maKH] FOREIGN KEY ([maKH]) REFERENCES [KhachHangs] ([maKH]) ON DELETE CASCADE,
    CONSTRAINT [FK_DanhGias_TuiXachs_maTui] FOREIGN KEY ([maTui]) REFERENCES [TuiXachs] ([maTui]) ON DELETE CASCADE
);
GO

-- [MỚI][PR #74 / AddStockLedgerAndReceipts: sổ kho & phiếu nhập] bảng mới `DongPhieuNhapKhos`
CREATE TABLE [DongPhieuNhapKhos] (
    [Id] bigint NOT NULL IDENTITY,
    [PhieuNhapKhoId] bigint NOT NULL,
    [MaTui] int NOT NULL,
    [SoLuong] int NOT NULL,
    CONSTRAINT [PK_DongPhieuNhapKhos] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_DongPhieuNhapKhos_PhieuNhapKhos_PhieuNhapKhoId] FOREIGN KEY ([PhieuNhapKhoId]) REFERENCES [PhieuNhapKhos] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_DongPhieuNhapKhos_TuiXachs_MaTui] FOREIGN KEY ([MaTui]) REFERENCES [TuiXachs] ([maTui]) ON DELETE NO ACTION
);
GO

-- [ĐỔI] bảng cũ `hinhanhtui` -> `HinhAnhTuis` (tên bảng PascalCase, tên cột camelCase do EF sinh)
CREATE TABLE [HinhAnhTuis] (
    [maHinhAnh] int NOT NULL IDENTITY,
    [maTui] int NOT NULL,
    -- [ĐỔI] VARCHAR(255) -> nvarchar(255); bỏ CK/UQ thutu cũ
    [tenHinhAnh] nvarchar(255) NOT NULL,
    [laAnhChinh] bit NOT NULL,
    [thuTu] int NOT NULL,
    CONSTRAINT [PK_HinhAnhTuis] PRIMARY KEY ([maHinhAnh]),
    CONSTRAINT [FK_HinhAnhTuis_TuiXachs_maTui] FOREIGN KEY ([maTui]) REFERENCES [TuiXachs] ([maTui]) ON DELETE CASCADE
);
GO

-- [MỚI][PR #74 / AddProductSpecifications: thông số túi] bảng mới `ThongSoTuis`
CREATE TABLE [ThongSoTuis] (
    [MaTui] int NOT NULL,
    [ChatLieu] nvarchar(100) NULL,
    [MauSac] nvarchar(80) NULL,
    [RongCm] decimal(8,1) NULL,
    [CaoCm] decimal(8,1) NULL,
    [SauCm] decimal(8,1) NULL,
    [TrongLuongGram] int NULL,
    CONSTRAINT [PK_ThongSoTuis] PRIMARY KEY ([MaTui]),
    CONSTRAINT [CK_ThongSoTui_Cao] CHECK ([CaoCm] IS NULL OR [CaoCm] > 0),
    CONSTRAINT [CK_ThongSoTui_Rong] CHECK ([RongCm] IS NULL OR [RongCm] > 0),
    CONSTRAINT [CK_ThongSoTui_Sau] CHECK ([SauCm] IS NULL OR [SauCm] > 0),
    CONSTRAINT [CK_ThongSoTui_TrongLuong] CHECK ([TrongLuongGram] IS NULL OR [TrongLuongGram] > 0),
    CONSTRAINT [FK_ThongSoTuis_TuiXachs_MaTui] FOREIGN KEY ([MaTui]) REFERENCES [TuiXachs] ([maTui]) ON DELETE CASCADE
);
GO

-- [MỚI][PR #74 / AddGiftOccasions: dịp tặng quà] bảng mới `TuiXachDipTang`
CREATE TABLE [TuiXachDipTang] (
    [DipTangId] int NOT NULL,
    [MaTui] int NOT NULL,
    CONSTRAINT [PK_TuiXachDipTang] PRIMARY KEY ([DipTangId], [MaTui]),
    CONSTRAINT [FK_TuiXachDipTang_DipTangs_DipTangId] FOREIGN KEY ([DipTangId]) REFERENCES [DipTangs] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_TuiXachDipTang_TuiXachs_MaTui] FOREIGN KEY ([MaTui]) REFERENCES [TuiXachs] ([maTui]) ON DELETE CASCADE
);
GO

-- [MỚI][PR #68 / AddReviewsAndWishlist: đánh giá & yêu thích] bảng mới `YeuThichs`
CREATE TABLE [YeuThichs] (
    [maKH] int NOT NULL,
    [maTui] int NOT NULL,
    [ngayThem] datetime2 NOT NULL,
    CONSTRAINT [PK_YeuThichs] PRIMARY KEY ([maKH], [maTui]),
    CONSTRAINT [FK_YeuThichs_KhachHangs_maKH] FOREIGN KEY ([maKH]) REFERENCES [KhachHangs] ([maKH]) ON DELETE CASCADE,
    CONSTRAINT [FK_YeuThichs_TuiXachs_maTui] FOREIGN KEY ([maTui]) REFERENCES [TuiXachs] ([maTui]) ON DELETE CASCADE
);
GO

-- [MỚI][commit 11576b1 / ThemTroChuyenNhanVien: chat khách hàng - nhân viên] bảng mới `TinNhans`
CREATE TABLE [TinNhans] (
    [maTN] bigint NOT NULL IDENTITY,
    [maCTC] int NOT NULL,
    [tuKhach] bit NOT NULL,
    [maTKNhanVien] int NULL,
    [noiDung] nvarchar(1000) NOT NULL,
    [guiLuc] datetime2 NOT NULL,
    [daDoc] bit NOT NULL,
    CONSTRAINT [PK_TinNhans] PRIMARY KEY ([maTN]),
    CONSTRAINT [CK_TinNhan_noiDung] CHECK (LEN(LTRIM(RTRIM([noiDung]))) > 0),
    CONSTRAINT [FK_TinNhans_CuocTroChuyens_maCTC] FOREIGN KEY ([maCTC]) REFERENCES [CuocTroChuyens] ([maCTC]) ON DELETE CASCADE,
    CONSTRAINT [FK_TinNhans_TaiKhoans_maTKNhanVien] FOREIGN KEY ([maTKNhanVien]) REFERENCES [TaiKhoans] ([maTK]) ON DELETE NO ACTION
);
GO

-- [ĐỔI] bảng cũ `chitietdonhang` -> `ChiTietDonHangs` (tên bảng PascalCase, tên cột camelCase do EF sinh)
CREATE TABLE [ChiTietDonHangs] (
    [maDH] int NOT NULL,
    [maTui] int NOT NULL,
    [soLuong] int NOT NULL,
    [donGia] decimal(15,2) NOT NULL,
    [thanhTien] decimal(15,2) NOT NULL,
    CONSTRAINT [PK_ChiTietDonHangs] PRIMARY KEY ([maDH], [maTui]),
    -- [ĐỔI][commit ff59e09 / AddCartOrderCheckConstraints: CHECK giỏ hàng/đơn hàng/tồn kho] (tên cũ CK_chitietdonhang_dongia)
    CONSTRAINT [CK_ChiTietDonHang_donGia] CHECK ([donGia] >= 0),
    -- [ĐỔI][commit ff59e09 / AddCartOrderCheckConstraints: CHECK giỏ hàng/đơn hàng/tồn kho] (tên cũ CK_chitietdonhang_soluong)
    CONSTRAINT [CK_ChiTietDonHang_soLuong] CHECK ([soLuong] > 0),
    -- [ĐỔI][commit ff59e09 / AddCartOrderCheckConstraints: CHECK giỏ hàng/đơn hàng/tồn kho] (tên cũ CK_chitietdonhang_thanhtien)
    CONSTRAINT [CK_ChiTietDonHang_thanhTien] CHECK ([thanhTien] >= 0),
    CONSTRAINT [FK_ChiTietDonHangs_DonHangs_maDH] FOREIGN KEY ([maDH]) REFERENCES [DonHangs] ([maDH]) ON DELETE CASCADE,
    CONSTRAINT [FK_ChiTietDonHangs_TuiXachs_maTui] FOREIGN KEY ([maTui]) REFERENCES [TuiXachs] ([maTui]) ON DELETE NO ACTION
);
GO

-- [MỚI][PR #75 / AddOrderTimeline: timeline đơn hàng] bảng mới `DonHangLichSus`
CREATE TABLE [DonHangLichSus] (
    [Id] bigint NOT NULL IDENTITY,
    [MaDH] int NOT NULL,
    [Loai] nvarchar(40) NOT NULL,
    [GhiChu] nvarchar(300) NULL,
    [NguoiThucHienId] int NULL,
    [NguonThucHien] nvarchar(30) NOT NULL,
    [TaoLuc] datetime2 NOT NULL,
    CONSTRAINT [PK_DonHangLichSus] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_DonHangLichSus_DonHangs_MaDH] FOREIGN KEY ([MaDH]) REFERENCES [DonHangs] ([maDH]) ON DELETE CASCADE
);
GO

-- [MỚI][PR #74 / AddBankWebhookTransactions: webhook giao dịch ngân hàng] bảng mới `GiaoDichNganHang`
CREATE TABLE [GiaoDichNganHang] (
    [Id] int NOT NULL IDENTITY,
    [MaGiaoDich] nvarchar(100) NOT NULL,
    [MaDH] int NULL,
    [SoTien] decimal(15,2) NOT NULL,
    [NoiDung] nvarchar(300) NOT NULL,
    [TrangThaiXuLy] nvarchar(30) NOT NULL,
    [GhiChuXuLy] nvarchar(300) NULL,
    [ThoiGianGiaoDich] datetime2 NOT NULL,
    [NhanLuc] datetime2 NOT NULL,
    [DaXuLyThuCong] bit NOT NULL,
    CONSTRAINT [PK_GiaoDichNganHang] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_GiaoDichNganHang_SoTien] CHECK ([SoTien] > 0),
    CONSTRAINT [CK_GiaoDichNganHang_TrangThaiXuLy] CHECK ([TrangThaiXuLy] IN (N'DaKhop', N'CanHoanTien', N'CanXuLyTay', N'KhongKhopDon')),
    CONSTRAINT [FK_GiaoDichNganHang_DonHangs_MaDH] FOREIGN KEY ([MaDH]) REFERENCES [DonHangs] ([maDH]) ON DELETE SET NULL
);
GO

-- [MỚI][PR #75 / AddPromotionUsageLimits: giới hạn lượt dùng mã giảm giá] bảng mới `KhuyenMaiSuDungs`
CREATE TABLE [KhuyenMaiSuDungs] (
    [Id] bigint NOT NULL IDENTITY,
    [MaKH] int NOT NULL,
    [MaKM] int NOT NULL,
    [MaGiamGia] nvarchar(30) NOT NULL,
    [MaDH] int NOT NULL,
    [TaoLuc] datetime2 NOT NULL,
    CONSTRAINT [PK_KhuyenMaiSuDungs] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_KhuyenMaiSuDungs_DonHangs_MaDH] FOREIGN KEY ([MaDH]) REFERENCES [DonHangs] ([maDH]) ON DELETE CASCADE,
    CONSTRAINT [FK_KhuyenMaiSuDungs_KhachHangs_MaKH] FOREIGN KEY ([MaKH]) REFERENCES [KhachHangs] ([maKH]) ON DELETE NO ACTION,
    CONSTRAINT [FK_KhuyenMaiSuDungs_KhuyenMais_MaKM] FOREIGN KEY ([MaKM]) REFERENCES [KhuyenMais] ([maKM]) ON DELETE NO ACTION
);
GO

-- [MỚI][PR #74 / AddStockLedgerAndReceipts: sổ kho & phiếu nhập] bảng mới `LichSuTonKhos`
CREATE TABLE [LichSuTonKhos] (
    [Id] bigint NOT NULL IDENTITY,
    [MaTui] int NOT NULL,
    [Loai] nvarchar(30) NOT NULL,
    [SoLuongThayDoi] int NOT NULL,
    [TonSau] int NOT NULL,
    [MaDH] int NULL,
    [ThamChieu] nvarchar(80) NULL,
    [NguoiThucHienId] int NULL,
    [TaoLuc] datetime2 NOT NULL,
    CONSTRAINT [PK_LichSuTonKhos] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_LichSuTonKhos_DonHangs_MaDH] FOREIGN KEY ([MaDH]) REFERENCES [DonHangs] ([maDH]) ON DELETE NO ACTION,
    CONSTRAINT [FK_LichSuTonKhos_TaiKhoans_NguoiThucHienId] FOREIGN KEY ([NguoiThucHienId]) REFERENCES [TaiKhoans] ([maTK]) ON DELETE SET NULL,
    CONSTRAINT [FK_LichSuTonKhos_TuiXachs_MaTui] FOREIGN KEY ([MaTui]) REFERENCES [TuiXachs] ([maTui]) ON DELETE CASCADE
);
GO

-- [MỚI][PR #75 / AddBagWarrantySerials: serial bảo hành] bảng mới `SerialTuis`
CREATE TABLE [SerialTuis] (
    [Id] bigint NOT NULL IDENTITY,
    [MaSerial] nvarchar(32) NOT NULL,
    [MaTui] int NOT NULL,
    [MaDH] int NOT NULL,
    [ThuTu] int NOT NULL,
    [NgayBan] datetime2 NOT NULL,
    [HanBaoHanh] datetime2 NOT NULL,
    CONSTRAINT [PK_SerialTuis] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_SerialTuis_DonHangs_MaDH] FOREIGN KEY ([MaDH]) REFERENCES [DonHangs] ([maDH]) ON DELETE CASCADE,
    CONSTRAINT [FK_SerialTuis_TuiXachs_MaTui] FOREIGN KEY ([MaTui]) REFERENCES [TuiXachs] ([maTui]) ON DELETE NO ACTION
);
GO

-- [ĐỔI] bảng cũ `chitietgiohang` -> `ChiTietGioHangs` (tên bảng PascalCase, tên cột camelCase do EF sinh)
CREATE TABLE [ChiTietGioHangs] (
    [maGioHang] int NOT NULL,
    [maTui] int NOT NULL,
    [soLuong] int NOT NULL,
    CONSTRAINT [PK_ChiTietGioHangs] PRIMARY KEY ([maGioHang], [maTui]),
    -- [ĐỔI][commit ff59e09 / AddCartOrderCheckConstraints: CHECK giỏ hàng/đơn hàng/tồn kho] (tên cũ CK_chitietgiohang_soluong)
    CONSTRAINT [CK_ChiTietGioHang_soLuong] CHECK ([soLuong] > 0),
    CONSTRAINT [FK_ChiTietGioHangs_GioHangs_maGioHang] FOREIGN KEY ([maGioHang]) REFERENCES [GioHangs] ([maGioHang]) ON DELETE CASCADE,
    CONSTRAINT [FK_ChiTietGioHangs_TuiXachs_maTui] FOREIGN KEY ([maTui]) REFERENCES [TuiXachs] ([maTui]) ON DELETE CASCADE
);
GO

-- [MỚI][PR #74 / AddCustomDesignRequests: yêu cầu thiết kế riêng] bảng mới `AnhThamKhaoThietKes`
CREATE TABLE [AnhThamKhaoThietKes] (
    [Id] int NOT NULL IDENTITY,
    [YeuCauThietKeId] int NOT NULL,
    [TenLuu] nvarchar(80) NOT NULL,
    [LoaiTep] nvarchar(20) NOT NULL,
    CONSTRAINT [PK_AnhThamKhaoThietKes] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AnhThamKhaoThietKes_YeuCauThietKes_YeuCauThietKeId] FOREIGN KEY ([YeuCauThietKeId]) REFERENCES [YeuCauThietKes] ([Id]) ON DELETE CASCADE
);
GO

-- [MỚI][PR #75 / AddTradeInRequests: thu cũ đổi mới] bảng mới `AnhThuCus`
CREATE TABLE [AnhThuCus] (
    [Id] int NOT NULL IDENTITY,
    [YeuCauThuCuId] int NOT NULL,
    [TenLuu] nvarchar(80) NOT NULL,
    [LoaiTep] nvarchar(20) NOT NULL,
    CONSTRAINT [PK_AnhThuCus] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AnhThuCus_YeuCauThuCus_YeuCauThuCuId] FOREIGN KEY ([YeuCauThuCuId]) REFERENCES [YeuCauThuCus] ([Id]) ON DELETE CASCADE
);
GO

-- =====================================================================
-- PHẦN 2: INDEX
-- =====================================================================

-- [MỚI][PR #74 / AddCustomDesignRequests: yêu cầu thiết kế riêng] (index)
CREATE INDEX [IX_AnhThamKhaoThietKes_YeuCauThietKeId] ON [AnhThamKhaoThietKes] ([YeuCauThietKeId]);
GO

-- [MỚI][PR #75 / AddTradeInRequests: thu cũ đổi mới] (index)
CREATE INDEX [IX_AnhThuCus_YeuCauThuCuId] ON [AnhThuCus] ([YeuCauThuCuId]);
GO

-- [MỚI][PR #71 / AddApiCache: cache API ngoài] (index)
CREATE UNIQUE INDEX [IX_ApiCache_Khoa] ON [ApiCache] ([Khoa]);
GO

-- [MỚI][PR #71 / AddApiCache: cache API ngoài] (index)
CREATE INDEX [IX_ApiCache_Nguon_HetHanLuc] ON [ApiCache] ([Nguon], [HetHanLuc]);
GO

-- [MỚI][PR #71 / AddApiCache: cache API ngoài] (index)
CREATE INDEX [IX_ApiCache_Nguon_LanTruyCapCuoi] ON [ApiCache] ([Nguon], [LanTruyCapCuoi]);
GO

-- [MỚI][PR #75 / AddTradeInRequests: thu cũ đổi mới] (index)
CREATE UNIQUE INDEX [IX_BangGiaThuCus_Hang_TinhTrang] ON [BangGiaThuCus] ([Hang], [TinhTrang]);
GO

-- [MỚI][commit 732829c / ExtendBannerAnhCache: mở rộng cache ảnh banner]
CREATE UNIQUE INDEX [IX_BannerAnhCache_Khoa] ON [BannerAnhCache] ([Khoa]) WHERE [Khoa] IS NOT NULL;
GO

-- [MỚI][PR #74 / AddStoreSettings: cấu hình cửa hàng] (index)
CREATE INDEX [IX_CauHinhCuaHang_CapNhatBoi] ON [CauHinhCuaHang] ([CapNhatBoi]);
GO

-- [MỚI][commit 87561db / InitialCreate: schema EF ban đầu] (index FK do EF tạo)
CREATE INDEX [IX_ChiTietDonHangs_maTui] ON [ChiTietDonHangs] ([maTui]);
GO

-- [MỚI][commit 87561db / InitialCreate: schema EF ban đầu] (index FK do EF tạo)
CREATE INDEX [IX_ChiTietGioHangs_maTui] ON [ChiTietGioHangs] ([maTui]);
GO

-- [MỚI][commit 11576b1 / ThemTroChuyenNhanVien: chat khách hàng - nhân viên] (index)
CREATE UNIQUE INDEX [IX_CuocTroChuyens_maKH] ON [CuocTroChuyens] ([maKH]);
GO

-- [MỚI][PR #68 / AddReviewsAndWishlist: đánh giá & yêu thích] (index)
CREATE UNIQUE INDEX [IX_DanhGias_maKH_maTui] ON [DanhGias] ([maKH], [maTui]);
GO

-- [MỚI][PR #68 / AddReviewsAndWishlist: đánh giá & yêu thích] (index)
CREATE INDEX [IX_DanhGias_maTui] ON [DanhGias] ([maTui]);
GO

-- [MỚI][PR #75 / AddAddressBook: sổ địa chỉ] (index)
CREATE UNIQUE INDEX [UX_DiaChiGiaoHang_MacDinh] ON [DiaChiGiaoHangs] ([MaKH]) WHERE [MacDinh] = 1;
GO

-- [MỚI][PR #74 / AddGiftOccasions: dịp tặng quà] (index)
CREATE UNIQUE INDEX [IX_DipTangs_Slug] ON [DipTangs] ([Slug]);
GO

-- [MỚI][PR #74 / AddStockLedgerAndReceipts: sổ kho & phiếu nhập] (index)
CREATE INDEX [IX_DongPhieuNhapKhos_MaTui] ON [DongPhieuNhapKhos] ([MaTui]);
GO

-- [MỚI][PR #74 / AddStockLedgerAndReceipts: sổ kho & phiếu nhập] (index)
CREATE UNIQUE INDEX [IX_DongPhieuNhapKhos_PhieuNhapKhoId_MaTui] ON [DongPhieuNhapKhos] ([PhieuNhapKhoId], [MaTui]);
GO

-- [MỚI][PR #75 / AddOrderTimeline: timeline đơn hàng] (index)
CREATE INDEX [IX_DonHangLichSus_MaDH_TaoLuc] ON [DonHangLichSus] ([MaDH], [TaoLuc]);
GO

-- [MỚI][PR #71 / AddRaceSafetyConstraints: chống đua dữ liệu (RowVersion, khóa đặt hàng, unique)] (chống đặt hàng trùng (idempotency))
CREATE UNIQUE INDEX [IX_DonHangs_khoaDatHang] ON [DonHangs] ([khoaDatHang]) WHERE [khoaDatHang] IS NOT NULL;
GO

-- [MỚI][commit c63fee9 / AddBirthdayDiscount: mã giảm giá & sinh nhật]
CREATE INDEX [IX_DonHangs_maKH_maGiamGia_ngayDat] ON [DonHangs] ([maKH], [maGiamGia], [ngayDat]);
GO

-- [MỚI][PR #74 / AddBankWebhookTransactions: webhook giao dịch ngân hàng] (index)
CREATE INDEX [IX_GiaoDichNganHang_MaDH] ON [GiaoDichNganHang] ([MaDH]);
GO

-- [MỚI][PR #74 / AddBankWebhookTransactions: webhook giao dịch ngân hàng] (index)
CREATE UNIQUE INDEX [IX_GiaoDichNganHang_MaGiaoDich] ON [GiaoDichNganHang] ([MaGiaoDich]);
GO

-- [MỚI][PR #74 / AddBankWebhookTransactions: webhook giao dịch ngân hàng] (index)
CREATE INDEX [IX_GiaoDichNganHang_TrangThaiXuLy_DaXuLyThuCong] ON [GiaoDichNganHang] ([TrangThaiXuLy], [DaXuLyThuCong]);
GO

-- [ĐỔI][commit 87561db / InitialCreate: schema EF ban đầu] (thay UNIQUE(makh) cũ)
CREATE UNIQUE INDEX [IX_GioHangs_maKH] ON [GioHangs] ([maKH]);
GO

-- [MỚI][PR #75 / AddInstallmentPlans: trả góp] (index)
CREATE UNIQUE INDEX [IX_GoiTraGops_SoThang] ON [GoiTraGops] ([SoThang]);
GO

-- [MỚI][commit 87561db / InitialCreate: schema EF ban đầu] (index FK do EF tạo)
CREATE INDEX [IX_HinhAnhTuis_maTui] ON [HinhAnhTuis] ([maTui]);
GO

-- [MỚI][PR #71 / AddRaceSafetyConstraints: chống đua dữ liệu (RowVersion, khóa đặt hàng, unique)] (UNIQUE lọc email NOT NULL)
CREATE UNIQUE INDEX [IX_KhachHangs_email] ON [KhachHangs] ([email]) WHERE [email] IS NOT NULL;
GO

-- [ĐỔI][commit 87561db / InitialCreate: schema EF ban đầu] (thay UNIQUE(matk) cũ)
CREATE UNIQUE INDEX [IX_KhachHangs_maTK] ON [KhachHangs] ([maTK]);
GO

-- [MỚI][commit c63fee9 / AddBirthdayDiscount: mã giảm giá & sinh nhật] (UNIQUE mã giảm giá)
CREATE UNIQUE INDEX [IX_KhuyenMais_maGiamGia] ON [KhuyenMais] ([maGiamGia]) WHERE [maGiamGia] IS NOT NULL;
GO

-- [MỚI][PR #75 / AddPromotionUsageLimits: giới hạn lượt dùng mã giảm giá] (index)
CREATE INDEX [IX_KhuyenMaiSuDungs_MaDH] ON [KhuyenMaiSuDungs] ([MaDH]);
GO

-- [MỚI][PR #75 / AddPromotionUsageLimits: giới hạn lượt dùng mã giảm giá] (index)
CREATE UNIQUE INDEX [IX_KhuyenMaiSuDungs_MaKH_MaGiamGia_MaDH] ON [KhuyenMaiSuDungs] ([MaKH], [MaGiamGia], [MaDH]);
GO

-- [MỚI][PR #75 / AddPromotionUsageLimits: giới hạn lượt dùng mã giảm giá] (index)
CREATE INDEX [IX_KhuyenMaiSuDungs_MaKM] ON [KhuyenMaiSuDungs] ([MaKM]);
GO

-- [MỚI][PR #74 / AddStockLedgerAndReceipts: sổ kho & phiếu nhập] (index)
CREATE INDEX [IX_LichSuTonKhos_MaDH] ON [LichSuTonKhos] ([MaDH]);
GO

-- [MỚI][PR #74 / AddStockLedgerAndReceipts: sổ kho & phiếu nhập] (index)
CREATE INDEX [IX_LichSuTonKhos_MaTui_TaoLuc] ON [LichSuTonKhos] ([MaTui], [TaoLuc]);
GO

-- [MỚI][PR #74 / AddStockLedgerAndReceipts: sổ kho & phiếu nhập] (index)
CREATE INDEX [IX_LichSuTonKhos_NguoiThucHienId] ON [LichSuTonKhos] ([NguoiThucHienId]);
GO

-- [ĐỔI][PR #71 / AddRaceSafetyConstraints: chống đua dữ liệu (RowVersion, khóa đặt hàng, unique)] (thay UNIQUE cũ)
CREATE UNIQUE INDEX [IX_LoaiTuis_tenLoai] ON [LoaiTuis] ([tenLoai]);
GO

-- [MỚI][PR #75 / AddEmailVerification: xác minh email OTP] (index)
CREATE UNIQUE INDEX [IX_MaXacMinhEmails_MaTK] ON [MaXacMinhEmails] ([MaTK]);
GO

-- [MỚI][commit 39b05ba / AddNgayLeCache: cache ngày lễ] (index)
CREATE INDEX [IX_NgayLeCache_Nam] ON [NgayLeCache] ([Nam]);
GO

-- [MỚI][commit 39b05ba / AddNgayLeCache: cache ngày lễ] (index)
CREATE UNIQUE INDEX [IX_NgayLeCache_Ngay_Ten] ON [NgayLeCache] ([Ngay], [Ten]);
GO

-- [MỚI][PR #74 / AddStoreSettings: cấu hình cửa hàng] (index)
CREATE INDEX [IX_NhatKyCauHinh_Khoa_SuaLuc] ON [NhatKyCauHinh] ([Khoa], [SuaLuc]);
GO

-- [MỚI][PR #74 / AddStoreSettings: cấu hình cửa hàng] (index)
CREATE INDEX [IX_NhatKyCauHinh_NguoiSuaId] ON [NhatKyCauHinh] ([NguoiSuaId]);
GO

-- [MỚI][PR #74 / AddStoreSettings: cấu hình cửa hàng] (index)
CREATE INDEX [IX_NhatKyCauHinh_SuaLuc] ON [NhatKyCauHinh] ([SuaLuc]);
GO

-- [MỚI][PR #75 / AddEmailVerification: xác minh email OTP] (index)
CREATE INDEX [IX_NhatKyEmails_Luc] ON [NhatKyEmails] ([Luc]);
GO

-- [MỚI][PR #72 / AddPasswordResetTokens: token đặt lại mật khẩu] (index)
CREATE INDEX [IX_PasswordResetTokens_HetHan] ON [PasswordResetTokens] ([HetHan]);
GO

-- [MỚI][PR #72 / AddPasswordResetTokens: token đặt lại mật khẩu] (index)
CREATE INDEX [IX_PasswordResetTokens_maTK] ON [PasswordResetTokens] ([maTK]);
GO

-- [MỚI][PR #72 / AddPasswordResetTokens: token đặt lại mật khẩu] (index)
CREATE UNIQUE INDEX [IX_PasswordResetTokens_TokenHash] ON [PasswordResetTokens] ([TokenHash]);
GO

-- [MỚI][PR #74 / AddStockLedgerAndReceipts: sổ kho & phiếu nhập] (index)
CREATE UNIQUE INDEX [IX_PhieuNhapKhos_MaYeuCau] ON [PhieuNhapKhos] ([MaYeuCau]);
GO

-- [MỚI][PR #74 / AddStockLedgerAndReceipts: sổ kho & phiếu nhập] (index)
CREATE INDEX [IX_PhieuNhapKhos_NguoiThucHienId] ON [PhieuNhapKhos] ([NguoiThucHienId]);
GO

-- [MỚI][PR #74 / AddRegionalShippingFees: phí ship theo khu vực] (index)
CREATE UNIQUE INDEX [IX_PhiVanChuyenKhuVuc_MaKhuVuc] ON [PhiVanChuyenKhuVuc] ([MaKhuVuc]);
GO

-- [MỚI][PR #74 / AddRegionalShippingFees: phí ship theo khu vực] (index)
CREATE INDEX [IX_PhiVanChuyenKhuVuc_TinhThanh_QuanHuyen] ON [PhiVanChuyenKhuVuc] ([TinhThanh], [QuanHuyen]);
GO

-- [MỚI][PR #75 / AddBagWarrantySerials: serial bảo hành] (index)
CREATE UNIQUE INDEX [IX_SerialTuis_MaDH_MaTui_ThuTu] ON [SerialTuis] ([MaDH], [MaTui], [ThuTu]);
GO

-- [MỚI][PR #75 / AddBagWarrantySerials: serial bảo hành] (index)
CREATE UNIQUE INDEX [IX_SerialTuis_MaSerial] ON [SerialTuis] ([MaSerial]);
GO

-- [MỚI][PR #75 / AddBagWarrantySerials: serial bảo hành] (index)
CREATE INDEX [IX_SerialTuis_MaTui] ON [SerialTuis] ([MaTui]);
GO

-- [ĐỔI][PR #71 / AddRaceSafetyConstraints: chống đua dữ liệu (RowVersion, khóa đặt hàng, unique)] (thay UNIQUE(tendangnhap) cũ)
CREATE UNIQUE INDEX [IX_TaiKhoans_tenDangNhap] ON [TaiKhoans] ([tenDangNhap]);
GO

-- [ĐỔI][PR #71 / AddRaceSafetyConstraints: chống đua dữ liệu (RowVersion, khóa đặt hàng, unique)] (thay UNIQUE cũ)
CREATE UNIQUE INDEX [IX_ThuongHieus_tenThuongHieu] ON [ThuongHieus] ([tenThuongHieu]);
GO

-- [MỚI][commit 11576b1 / ThemTroChuyenNhanVien: chat khách hàng - nhân viên] (index)
CREATE INDEX [IX_TinNhans_maCTC_guiLuc] ON [TinNhans] ([maCTC], [guiLuc]);
GO

-- [MỚI][commit 11576b1 / ThemTroChuyenNhanVien: chat khách hàng - nhân viên] (index)
CREATE INDEX [IX_TinNhans_maTKNhanVien] ON [TinNhans] ([maTKNhanVien]);
GO

-- [MỚI][PR #74 / AddGiftOccasions: dịp tặng quà] (index)
CREATE INDEX [IX_TuiXachDipTang_MaTui] ON [TuiXachDipTang] ([MaTui]);
GO

-- [MỚI][commit 87561db / InitialCreate: schema EF ban đầu] (index FK do EF tạo)
CREATE INDEX [IX_TuiXachs_maKM] ON [TuiXachs] ([maKM]);
GO

-- [MỚI][commit 87561db / InitialCreate: schema EF ban đầu] (index FK do EF tạo)
CREATE INDEX [IX_TuiXachs_maLoai] ON [TuiXachs] ([maLoai]);
GO

-- [MỚI][commit 87561db / InitialCreate: schema EF ban đầu] (index FK do EF tạo)
CREATE INDEX [IX_TuiXachs_maThuongHieu] ON [TuiXachs] ([maThuongHieu]);
GO

-- [MỚI][PR #74 / AddCustomDesignRequests: yêu cầu thiết kế riêng] (index)
CREATE INDEX [IX_YeuCauThietKes_MaKH_TaoLuc] ON [YeuCauThietKes] ([MaKH], [TaoLuc]);
GO

-- [MỚI][PR #75 / AddTradeInRequests: thu cũ đổi mới] (index)
CREATE INDEX [IX_YeuCauThuCus_MaKH_TaoLuc] ON [YeuCauThuCus] ([MaKH], [TaoLuc]);
GO

-- [MỚI][PR #75 / AddTradeInRequests: thu cũ đổi mới] (index)
CREATE UNIQUE INDEX [IX_YeuCauThuCus_MaTra] ON [YeuCauThuCus] ([MaTra]);
GO

-- [MỚI][PR #75 / AddTradeInRequests: thu cũ đổi mới] (index)
CREATE UNIQUE INDEX [IX_YeuCauThuCus_MaVoucher] ON [YeuCauThuCus] ([MaVoucher]) WHERE [MaVoucher] IS NOT NULL;
GO

-- [MỚI][PR #68 / AddReviewsAndWishlist: đánh giá & yêu thích] (index)
CREATE INDEX [IX_YeuThichs_maTui] ON [YeuThichs] ([maTui]);
GO

-- [MỚI][commit 87561db / InitialCreate: schema EF ban đầu] (index FK do InitialCreate; DB tạo bằng migration vẫn có dù snapshot model không liệt kê - dư với IX_DonHangs_maKH_maGiamGia_ngayDat)
CREATE INDEX [IX_DonHangs_maKH] ON [DonHangs] ([maKH]);
GO

-- =====================================================================
-- PHẦN 3: LỊCH SỬ MIGRATION (để `dotnet ef database update` biết CSDL đã cập nhật)
-- =====================================================================
IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO
INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion]) VALUES
(N'20261021145911_InitialCreate', N'8.0.1'),
(N'20261119020807_AddCartOrderCheckConstraints', N'8.0.1'),
(N'20261119023107_AddCheckoutOptionsToDonHang', N'8.0.1'),
(N'20261125051802_ThemTroChuyenNhanVien', N'8.0.1'),
(N'20261128050058_AddIsVip', N'8.0.1'),
(N'20261130120000_SplitBackOfficeRoles', N'8.0.1'),
(N'20261130150000_AddBirthdayDiscount', N'8.0.1'),
(N'20261202162003_AddNgayLeCache', N'8.0.1'),
(N'20261203022713_AddBannerAnhCache', N'8.0.1'),
(N'20261203023148_ExtendBannerAnhCache', N'8.0.1'),
(N'20261212075154_AddOrderPaymentStatus', N'8.0.1'),
(N'20261212163016_AddReviewsAndWishlist', N'8.0.1'),
(N'20261212202313_AddRaceSafetyConstraints', N'8.0.1'),
(N'20261212202754_AddApiCache', N'8.0.1'),
(N'20261212210247_AddPasswordResetTokens', N'8.0.1'),
(N'20261212210506_AddAccountPhienQuyen', N'8.0.1'),
(N'20261213000849_AddStoreSettings', N'8.0.1'),
(N'20261213001210_AddGiftAndScheduledDelivery', N'8.0.1'),
(N'20261213001559_AddRegionalShippingFees', N'8.0.1'),
(N'20261213001903_AddBankWebhookTransactions', N'8.0.1'),
(N'20261213002321_AddGiftOccasions', N'8.0.1'),
(N'20261213002907_AddComputedProductBadges', N'8.0.1'),
(N'20261213003332_AddProductSpecifications', N'8.0.1'),
(N'20261213003836_AddCustomDesignRequests', N'8.0.1'),
(N'20261213010438_AddStockLedgerAndReceipts', N'8.0.1'),
(N'20261213011453_AddBagWarrantySerials', N'8.0.1'),
(N'20261213021239_AddTradeInRequests', N'8.0.1'),
(N'20261213021423_AddPromotionUsageLimits', N'8.0.1'),
(N'20261213021630_AddAddressBook', N'8.0.1'),
(N'20261213021822_AddOrderTimeline', N'8.0.1'),
(N'20261213022247_AddInstallmentPlans', N'8.0.1'),
(N'20261213022512_AddEmailVerification', N'8.0.1');
GO

-- =====================================================================
-- PHẦN 4: DỮ LIỆU MẪU (giữ từ bản cũ; cột mới dùng giá trị mặc định)
-- Lưu ý: app (DbInitializer) tự seed đầy đủ hơn khi bảng TuiXachs còn trống.
-- Nếu chạy phần này thì app sẽ bỏ qua bước seed túi/tài khoản.
-- =====================================================================

-- bảng TaiKhoans: matKhau là giá trị GIỮ CHỖ (không phải mật khẩu thật).
-- App sẽ băm khi khởi động; hãy đặt lại mật khẩu qua chức năng "Quên mật khẩu" hoặc tài khoản admin.
INSERT INTO TaiKhoans(tenDangNhap, matKhau, vaiTro)
VALUES
('admin', N'DOI_MAT_KHAU_SAU_KHI_NAP', N'Quản trị viên'),
('minhquan', N'DOI_MAT_KHAU_SAU_KHI_NAP', N'Khách hàng'),
('ngocanh', N'DOI_MAT_KHAU_SAU_KHI_NAP', N'Khách hàng'),
('thanhhoa', N'DOI_MAT_KHAU_SAU_KHI_NAP', N'Khách hàng'),
('quanghuy', N'DOI_MAT_KHAU_SAU_KHI_NAP', N'Khách hàng'),
('thimai', N'DOI_MAT_KHAU_SAU_KHI_NAP', N'Khách hàng');
GO

INSERT INTO KhachHangs(maTK, hoTen, email, sdt, diaChi)
VALUES
(2, N'Nguyễn Nhật Minh Quân', 'minhquan@gmail.com', '0901234567', N'TP. Hồ Chí Minh'),
(3, N'Trần Ngọc Anh', 'ngocanh@gmail.com', '0912345678', N'Bình Dương'),
(4, N'Lê Thanh Hòa', 'thanhhoa@gmail.com', '0923456789', N'Đồng Nai'),
(5, N'Phạm Quang Huy', 'quanghuy@gmail.com', '0934567890', N'Long An'),
(6, N'Võ Thị Mai', 'thimai@gmail.com', '0945678901', N'TP. Hồ Chí Minh');
GO

INSERT INTO ThuongHieus(tenThuongHieu)
VALUES (N'CHARLES & KEITH'), (N'Natoli'), (N'Pedro'), (N'ELLY'), (N'Jamlos');
GO

INSERT INTO LoaiTuis(tenLoai)
VALUES (N'Balo'), (N'Túi đeo chéo'), (N'Túi tote'), (N'Túi dự tiệc'), (N'Túi đeo vai'), (N'Clutch');
GO

INSERT INTO KhuyenMais(tenKM, phanTramGiam, ngayBatDau, ngayKetThuc, trangThai)
VALUES
(N'Khuyến mãi tháng 9', 10, '2026-09-01', '2026-09-30', 1),
(N'Sale cuối tuần', 15, '2026-09-05', '2026-09-30', 1),
(N'Ưu đãi khách hàng mới', 20, '2026-09-01', '2026-12-31', 1),
(N'Sale mùa thu', 25, '2026-09-15', '2026-10-15', 1),
(N'Siêu sale cuối năm', 30, '2026-12-01', '2026-12-31', 1);
GO

-- NgayTao là cột MỚI (AddComputedProductBadges): gán thời điểm nạp
INSERT INTO TuiXachs(tenTui, maThuongHieu, maLoai, donGia, soLuong, moTa, badge, maKM, NgayTao)
VALUES
(N'Túi đeo chéo nữ CHARLES & KEITH', 1, 2, 1599000, 10, N'Túi đeo chéo thiết kế hiện đại, phù hợp sử dụng hằng ngày.', N'Sale Off', 1, SYSDATETIME()),
(N'Túi đeo vai nữ CHARLES & KEITH', 1, 5, 1899000, 8, N'Túi đeo vai phong cách thanh lịch, phù hợp đi làm và đi chơi.', N'Best Seller', 2, SYSDATETIME()),
(N'Clutch dự tiệc nữ CHARLES & KEITH', 1, 6, 1999000, 6, N'Clutch thiết kế sang trọng, phù hợp các buổi tiệc và sự kiện.', N'Sale Off', 3, SYSDATETIME()),
(N'Túi đeo chéo nữ Natoli', 2, 2, 599000, 15, N'Túi đeo chéo nữ thiết kế trẻ trung, phù hợp sử dụng hằng ngày.', N'Best Seller', 1, SYSDATETIME()),
(N'Túi tote nam nữ Natoli', 2, 3, 699000, 12, N'Túi tote thiết kế đơn giản, phù hợp cho cả nam và nữ.', N'Sale Off', 2, SYSDATETIME()),
(N'Balo nam Natoli', 2, 1, 799000, 10, N'Balo nam kiểu dáng năng động, phù hợp đi học và đi làm.', N'Sale Off', 3, SYSDATETIME()),
(N'Túi đeo chéo nam nữ Pedro', 3, 2, 799000, 12, N'Túi đeo chéo thiết kế hiện đại, phù hợp cho cả nam và nữ.', N'Best Seller', 1, SYSDATETIME()),
(N'Túi đeo vai nam Pedro', 3, 5, 899000, 10, N'Túi đeo vai nam thiết kế thanh lịch, phù hợp đi làm và đi chơi.', N'Sale Off', 2, SYSDATETIME()),
(N'Clutch dự tiệc nữ Pedro', 3, 6, 999000, 8, N'Clutch thiết kế sang trọng, phù hợp các sự kiện.', N'Sale Off', 4, SYSDATETIME()),
(N'Túi đeo chéo nữ ELLY', 4, 2, 899000, 10, N'Túi đeo chéo nữ thiết kế sang trọng, phù hợp nhiều dịp.', N'Best Seller', 1, SYSDATETIME()),
(N'Túi đeo vai nữ ELLY', 4, 5, 1099000, 8, N'Túi đeo vai phong cách thanh lịch, phù hợp đi làm và dự tiệc.', N'Sale Off', 3, SYSDATETIME()),
(N'Balo nam nữ ELLY', 4, 1, 1199000, 7, N'Balo thiết kế hiện đại, phù hợp cho cả nam và nữ.', N'Sale Off', 4, SYSDATETIME()),
(N'Balo nam Jamlos', 5, 1, 699000, 15, N'Balo nam phong cách năng động, phù hợp đi học và đi làm.', N'New Arrival', NULL, SYSDATETIME()),
(N'Túi đeo chéo nam nữ Jamlos', 5, 2, 499000, 18, N'Túi đeo chéo thiết kế nhỏ gọn, phù hợp cho cả nam và nữ.', N'Sale Off', 2, SYSDATETIME()),
(N'Túi tote nam nữ Jamlos', 5, 3, 599000, 12, N'Túi tote thiết kế đơn giản, tiện dụng và năng động.', N'Best Seller', NULL, SYSDATETIME());
GO

INSERT INTO HinhAnhTuis(maTui, tenHinhAnh, laAnhChinh, thuTu)
VALUES
(1, 'tui1_1.png', 1, 1), (1, 'tui1_2.png', 0, 2), (1, 'tui1_3.png', 0, 3),
(2, 'tui2_1.png', 1, 1), (2, 'tui2_2.png', 0, 2), (2, 'tui2_3.png', 0, 3),
(3, 'tui3_1.png', 1, 1), (3, 'tui3_2.png', 0, 2), (3, 'tui3_3.png', 0, 3),
(4, 'tui4_1.png', 1, 1), (4, 'tui4_2.png', 0, 2), (4, 'tui4_3.png', 0, 3),
(5, 'tui5_1.png', 1, 1), (5, 'tui5_2.png', 0, 2), (5, 'tui5_3.png', 0, 3),
(6, 'tui6_1.png', 1, 1), (6, 'tui6_2.png', 0, 2), (6, 'tui6_3.png', 0, 3),
(7, 'tui7_1.png', 1, 1), (7, 'tui7_2.png', 0, 2), (7, 'tui7_3.png', 0, 3),
(8, 'tui8_1.png', 1, 1), (8, 'tui8_2.png', 0, 2), (8, 'tui8_3.png', 0, 3),
(9, 'tui9_1.png', 1, 1), (9, 'tui9_2.png', 0, 2), (9, 'tui9_3.png', 0, 3),
(10, 'tui10_1.png', 1, 1), (10, 'tui10_2.png', 0, 2), (10, 'tui10_3.png', 0, 3),
(11, 'tui11_1.png', 1, 1), (11, 'tui11_2.png', 0, 2), (11, 'tui11_3.png', 0, 3),
(12, 'tui12_1.png', 1, 1), (12, 'tui12_2.png', 0, 2), (12, 'tui12_3.png', 0, 3),
(13, 'tui13_1.png', 1, 1), (13, 'tui13_2.png', 0, 2), (13, 'tui13_3.png', 0, 3),
(14, 'tui14_1.png', 1, 1), (14, 'tui14_2.png', 0, 2), (14, 'tui14_3.png', 0, 3),
(15, 'tui15_1.png', 1, 1), (15, 'tui15_2.png', 0, 2), (15, 'tui15_3.png', 0, 3);
GO
