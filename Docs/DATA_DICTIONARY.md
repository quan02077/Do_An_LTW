# Từ điển dữ liệu

Sinh từ `DbContext_TuiXachModelSnapshot.cs` bằng `python Docs/generate_data_dictionary.py`. Kiểu và ràng buộc dưới đây phản ánh mô hình EF Core hiện tại; kiểm tra migration khi triển khai CSDL.

## `AnhThamKhaoThietKes`

Entity: `AnhThamKhaoThietKe`. Khóa chính: `Id`.

| Cột | Kiểu SQL Server | Bắt buộc |
| --- | --- | --- |
| `Id` | `int` | Có |
| `LoaiTep` | `nvarchar(20)` | Có |
| `TenLuu` | `nvarchar(80)` | Có |
| `YeuCauThietKeId` | `int` | Có |

Chỉ mục: `YeuCauThietKeId` (thường).

Quan hệ: `YeuCauThietKeId` → `YeuCauThietKe` (xóa: Cascade).

## `AnhThuCus`

Entity: `AnhThuCu`. Khóa chính: `Id`.

| Cột | Kiểu SQL Server | Bắt buộc |
| --- | --- | --- |
| `Id` | `int` | Có |
| `LoaiTep` | `nvarchar(20)` | Có |
| `TenLuu` | `nvarchar(80)` | Có |
| `YeuCauThuCuId` | `int` | Có |

Chỉ mục: `YeuCauThuCuId` (thường).

Quan hệ: `YeuCauThuCuId` → `YeuCauThuCu` (xóa: Cascade).

## `ApiCache`

Entity: `ApiCacheEntry`. Khóa chính: `Id`.

| Cột | Kiểu SQL Server | Bắt buộc |
| --- | --- | --- |
| `Id` | `int` | Có |
| `ContentType` | `nvarchar(100)` | Có |
| `DuLieu` | `varbinary(max)` | Có |
| `HetHanLuc` | `datetime2` | Không |
| `Khoa` | `nvarchar(300)` | Có |
| `KichThuoc` | `int` | Có |
| `LanTruyCapCuoi` | `datetime2` | Có |
| `Nguon` | `nvarchar(40)` | Có |
| `TaoLuc` | `datetime2` | Có |

Chỉ mục: `Khoa` (duy nhất); `Nguon, HetHanLuc` (thường); `Nguon, LanTruyCapCuoi` (thường).

## `BangGiaThuCus`

Entity: `BangGiaThuCu`. Khóa chính: `Id`.

| Cột | Kiểu SQL Server | Bắt buộc |
| --- | --- | --- |
| `Id` | `int` | Có |
| `CapNhatLuc` | `datetime2` | Có |
| `GiaThu` | `decimal(15,2)` | Có |
| `Hang` | `nvarchar(30)` | Có |
| `TinhTrang` | `nvarchar(1)` | Có |

Chỉ mục: `Hang, TinhTrang` (duy nhất).

## `BannerAnhCache`

Entity: `BannerAnh`. Khóa chính: `Hash`.

| Cột | Kiểu SQL Server | Bắt buộc |
| --- | --- | --- |
| `Hash` | `nvarchar(16)` | Không |
| `CapNhatLuc` | `datetime2` | Có |
| `ContentType` | `nvarchar(50)` | Có |
| `CreditUrl` | `nvarchar(max)` | Có |
| `DuLieu` | `varbinary(max)` | Có |
| `Khoa` | `nvarchar(80)` | Không |
| `NguonAnh` | `nvarchar(20)` | Có |
| `TuKhoa` | `nvarchar(max)` | Có |

Chỉ mục: `Khoa` (duy nhất, lọc `[Khoa] IS NOT NULL`).

## `CauHinhCuaHang`

Entity: `CauHinhCuaHang`. Khóa chính: `Khoa`.

| Cột | Kiểu SQL Server | Bắt buộc |
| --- | --- | --- |
| `Khoa` | `nvarchar(64)` | Không |
| `CapNhatBoi` | `int` | Không |
| `CapNhatLuc` | `datetime2` | Có |
| `GiaTri` | `nvarchar(500)` | Có |
| `KieuDuLieu` | `nvarchar(20)` | Có |
| `MoTa` | `nvarchar(200)` | Không |

Chỉ mục: `CapNhatBoi` (thường).

CHECK: `CK_CauHinhCuaHang_KieuDuLieu`: `[KieuDuLieu] IN (N'string', N'decimal', N'int', N'bool')`.

Quan hệ: `CapNhatBoi` → `TaiKhoan` (xóa: SetNull).

## `ChiTietDonHangs`

Entity: `ChiTietDonHang`. Khóa chính: `maDH, maTui`.

| Cột | Kiểu SQL Server | Bắt buộc |
| --- | --- | --- |
| `maDH` | `int` | Có |
| `maTui` | `int` | Có |
| `donGia` | `decimal(15,2)` | Có |
| `soLuong` | `int` | Có |
| `thanhTien` | `decimal(15,2)` | Có |

Chỉ mục: `maTui` (thường).

CHECK: `CK_ChiTietDonHang_donGia`: `[donGia] >= 0`; `CK_ChiTietDonHang_soLuong`: `[soLuong] > 0`; `CK_ChiTietDonHang_thanhTien`: `[thanhTien] >= 0`.

Quan hệ: `maDH` → `DonHang` (xóa: Cascade); `maTui` → `TuiXach` (xóa: Restrict).

## `ChiTietGioHangs`

Entity: `ChiTietGioHang`. Khóa chính: `maGioHang, maTui`.

| Cột | Kiểu SQL Server | Bắt buộc |
| --- | --- | --- |
| `maGioHang` | `int` | Có |
| `maTui` | `int` | Có |
| `soLuong` | `int` | Có |

Chỉ mục: `maTui` (thường).

CHECK: `CK_ChiTietGioHang_soLuong`: `[soLuong] > 0`.

Quan hệ: `maGioHang` → `GioHang` (xóa: Cascade); `maTui` → `TuiXach` (xóa: Cascade).

## `CuocTroChuyens`

Entity: `CuocTroChuyen`. Khóa chính: `maCTC`.

| Cột | Kiểu SQL Server | Bắt buộc |
| --- | --- | --- |
| `maCTC` | `int` | Có |
| `capNhatLuc` | `datetime2` | Có |
| `maKH` | `int` | Có |

Chỉ mục: `maKH` (duy nhất).

Quan hệ: `maKH` → `KhachHang` (xóa: Cascade).

## `DanhGias`

Entity: `DanhGia`. Khóa chính: `maDG`.

| Cột | Kiểu SQL Server | Bắt buộc |
| --- | --- | --- |
| `maDG` | `int` | Có |
| `maKH` | `int` | Có |
| `maTui` | `int` | Có |
| `ngayTao` | `datetime2` | Có |
| `noiDung` | `nvarchar(1000)` | Không |
| `soSao` | `int` | Có |

Chỉ mục: `maTui` (thường); `maKH, maTui` (duy nhất).

CHECK: `CK_DanhGia_soSao`: `[soSao] BETWEEN 1 AND 5`.

Quan hệ: `maKH` → `KhachHang` (xóa: Cascade); `maTui` → `TuiXach` (xóa: Cascade).

## `DiaChiGiaoHangs`

Entity: `DiaChiGiaoHang`. Khóa chính: `Id`.

| Cột | Kiểu SQL Server | Bắt buộc |
| --- | --- | --- |
| `Id` | `int` | Có |
| `DiaChi` | `nvarchar(255)` | Có |
| `MaKH` | `int` | Có |
| `MacDinh` | `bit` | Có |
| `Nhan` | `nvarchar(20)` | Có |
| `Sdt` | `nvarchar(15)` | Có |
| `TaoLuc` | `datetime2` | Có |
| `TenNguoiNhan` | `nvarchar(100)` | Có |
| `TinhThanh` | `nvarchar(100)` | Không |

Chỉ mục: `MaKH` (duy nhất, lọc `[MacDinh] = 1`).

Quan hệ: `MaKH` → `KhachHang` (xóa: Cascade).

## `DipTangs`

Entity: `DipTang`. Khóa chính: `Id`.

| Cột | Kiểu SQL Server | Bắt buộc |
| --- | --- | --- |
| `Id` | `int` | Có |
| `Slug` | `nvarchar(80)` | Có |
| `Ten` | `nvarchar(80)` | Có |

Chỉ mục: `Slug` (duy nhất).

## `DongPhieuNhapKhos`

Entity: `DongPhieuNhapKho`. Khóa chính: `Id`.

| Cột | Kiểu SQL Server | Bắt buộc |
| --- | --- | --- |
| `Id` | `bigint` | Có |
| `MaTui` | `int` | Có |
| `PhieuNhapKhoId` | `bigint` | Có |
| `SoLuong` | `int` | Có |

Chỉ mục: `MaTui` (thường); `PhieuNhapKhoId, MaTui` (duy nhất).

Quan hệ: `MaTui` → `TuiXach` (xóa: Restrict); `PhieuNhapKhoId` → `PhieuNhapKho` (xóa: Cascade).

## `DonHangLichSus`

Entity: `DonHangLichSu`. Khóa chính: `Id`.

| Cột | Kiểu SQL Server | Bắt buộc |
| --- | --- | --- |
| `Id` | `bigint` | Có |
| `GhiChu` | `nvarchar(300)` | Không |
| `Loai` | `nvarchar(40)` | Có |
| `MaDH` | `int` | Có |
| `NguoiThucHienId` | `int` | Không |
| `NguonThucHien` | `nvarchar(30)` | Có |
| `TaoLuc` | `datetime2` | Có |

Chỉ mục: `MaDH, TaoLuc` (thường).

Quan hệ: `MaDH` → `DonHang` (xóa: Cascade).

## `DonHangs`

Entity: `DonHang`. Khóa chính: `maDH`.

| Cột | Kiểu SQL Server | Bắt buộc |
| --- | --- | --- |
| `maDH` | `int` | Có |
| `anGiaTrenPhieu` | `bit` | Có |
| `canHoanTien` | `bit` | Có |
| `canXuLyThanhToan` | `bit` | Có |
| `diaChiNhan` | `nvarchar(255)` | Có |
| `ghiChu` | `nvarchar(500)` | Không |
| `goiQua` | `bit` | Có |
| `khoaDatHang` | `uniqueidentifier` | Không |
| `khuVucGiao` | `nvarchar(160)` | Không |
| `khungGioGiao` | `nvarchar(20)` | Không |
| `laQuaTang` | `bit` | Có |
| `loiNhanThiep` | `nvarchar(200)` | Không |
| `maGiamGia` | `nvarchar(30)` | Không |
| `maKH` | `int` | Có |
| `ngayDat` | `datetime2` | Có |
| `ngayHenGiao` | `datetime2` | Không |
| `ngayThanhToan` | `datetime2` | Không |
| `phiGoiQua` | `decimal(15,2)` | Có |
| `phiVanChuyen` | `decimal(15,2)` | Có |
| `phuongThucThanhToan` | `nvarchar(20)` | Có |
| `sdtNguoiNhan` | `nvarchar(15)` | Có |
| `soTienGiamGia` | `decimal(15,2)` | Có |
| `tenNguoiNhan` | `nvarchar(100)` | Có |
| `thoiGianGiaoDuKien` | `nvarchar(60)` | Không |
| `tongTien` | `decimal(15,2)` | Có |
| `trangThai` | `nvarchar(50)` | Có |
| `trangThaiThanhToan` | `nvarchar(20)` | Có |

Chỉ mục: `khoaDatHang` (duy nhất, lọc `[khoaDatHang] IS NOT NULL`); `maKH, maGiamGia, ngayDat` (thường).

CHECK: `CK_DonHang_khungGioGiao`: `[khungGioGiao] IS NULL OR [khungGioGiao] IN (N'08-12', N'13-17', N'18-21')`; `CK_DonHang_phiGoiQua`: `[phiGoiQua] >= 0`; `CK_DonHang_phiVanChuyen`: `[phiVanChuyen] >= 0`; `CK_DonHang_phuongThucThanhToan`: `[phuongThucThanhToan] IN (N'COD', N'ChuyenKhoan')`; `CK_DonHang_tongTien`: `[tongTien] >= 0`; `CK_DonHang_trangThai`: `[trangThai] IN (N'Chờ duyệt', N'Đang giao', N'Hoàn tất', N'Đã hủy')`; `CK_DonHang_trangThaiThanhToan`: `[trangThaiThanhToan] IN (N'ChuaThanhToan', N'ChoXacNhan', N'DaThanhToan')`.

Quan hệ: `maKH` → `KhachHang` (xóa: Cascade).

## `GiaoDichNganHang`

Entity: `GiaoDichNganHang`. Khóa chính: `Id`.

| Cột | Kiểu SQL Server | Bắt buộc |
| --- | --- | --- |
| `Id` | `int` | Có |
| `DaXuLyThuCong` | `bit` | Có |
| `GhiChuXuLy` | `nvarchar(300)` | Không |
| `MaDH` | `int` | Không |
| `MaGiaoDich` | `nvarchar(100)` | Có |
| `NhanLuc` | `datetime2` | Có |
| `NoiDung` | `nvarchar(300)` | Có |
| `SoTien` | `decimal(15,2)` | Có |
| `ThoiGianGiaoDich` | `datetime2` | Có |
| `TrangThaiXuLy` | `nvarchar(30)` | Có |

Chỉ mục: `MaDH` (thường); `MaGiaoDich` (duy nhất); `TrangThaiXuLy, DaXuLyThuCong` (thường).

CHECK: `CK_GiaoDichNganHang_SoTien`: `[SoTien] > 0`; `CK_GiaoDichNganHang_TrangThaiXuLy`: `[TrangThaiXuLy] IN (N'DaKhop', N'CanHoanTien', N'CanXuLyTay', N'KhongKhopDon')`.

Quan hệ: `MaDH` → `DonHang` (xóa: SetNull).

## `GioHangs`

Entity: `GioHang`. Khóa chính: `maGioHang`.

| Cột | Kiểu SQL Server | Bắt buộc |
| --- | --- | --- |
| `maGioHang` | `int` | Có |
| `maKH` | `int` | Có |
| `ngayTao` | `datetime2` | Có |

Chỉ mục: `maKH` (duy nhất).

Quan hệ: `maKH` → `KhachHang` (xóa: Cascade).

## `GoiTraGops`

Entity: `GoiTraGop`. Khóa chính: `Id`.

| Cột | Kiểu SQL Server | Bắt buộc |
| --- | --- | --- |
| `Id` | `int` | Có |
| `CapNhatLuc` | `datetime2` | Có |
| `KichHoat` | `bit` | Có |
| `LaiSuatNamPhanTram` | `decimal(5,2)` | Có |
| `PhiPhanTram` | `decimal(5,2)` | Có |
| `SoThang` | `int` | Có |

Chỉ mục: `SoThang` (duy nhất).

## `HinhAnhTuis`

Entity: `HinhAnhTui`. Khóa chính: `maHinhAnh`.

| Cột | Kiểu SQL Server | Bắt buộc |
| --- | --- | --- |
| `maHinhAnh` | `int` | Có |
| `laAnhChinh` | `bit` | Có |
| `maTui` | `int` | Có |
| `tenHinhAnh` | `nvarchar(255)` | Có |
| `thuTu` | `int` | Có |

Chỉ mục: `maTui` (thường).

Quan hệ: `maTui` → `TuiXach` (xóa: Cascade).

## `KhachHangs`

Entity: `KhachHang`. Khóa chính: `maKH`.

| Cột | Kiểu SQL Server | Bắt buộc |
| --- | --- | --- |
| `maKH` | `int` | Có |
| `diaChi` | `nvarchar(255)` | Không |
| `email` | `nvarchar(100)` | Không |
| `hoTen` | `nvarchar(100)` | Có |
| `isVip` | `bit` | Có |
| `maTK` | `int` | Có |
| `ngaySinh` | `date` | Không |
| `sdt` | `nvarchar(15)` | Không |

Chỉ mục: `email` (duy nhất, lọc `[email] IS NOT NULL`); `maTK` (duy nhất).

Quan hệ: `maTK` → `TaiKhoan` (xóa: Cascade).

## `KhuyenMais`

Entity: `KhuyenMai`. Khóa chính: `maKM`.

| Cột | Kiểu SQL Server | Bắt buộc |
| --- | --- | --- |
| `maKM` | `int` | Có |
| `DonToiThieu` | `decimal(15,2)` | Không |
| `GioiHanMoiNguoi` | `int` | Có |
| `TongLuotToiDa` | `int` | Không |
| `maGiamGia` | `nvarchar(30)` | Không |
| `ngayBatDau` | `datetime2` | Có |
| `ngayKetThuc` | `datetime2` | Có |
| `phanTramGiam` | `decimal(5,2)` | Có |
| `tenKM` | `nvarchar(100)` | Có |
| `trangThai` | `bit` | Có |

Chỉ mục: `maGiamGia` (duy nhất, lọc `[maGiamGia] IS NOT NULL`).

## `KhuyenMaiSuDungs`

Entity: `KhuyenMaiSuDung`. Khóa chính: `Id`.

| Cột | Kiểu SQL Server | Bắt buộc |
| --- | --- | --- |
| `Id` | `bigint` | Có |
| `MaDH` | `int` | Có |
| `MaGiamGia` | `nvarchar(30)` | Có |
| `MaKH` | `int` | Có |
| `MaKM` | `int` | Có |
| `TaoLuc` | `datetime2` | Có |

Chỉ mục: `MaDH` (thường); `MaKM` (thường); `MaKH, MaGiamGia, MaDH` (duy nhất).

Quan hệ: `MaDH` → `DonHang` (xóa: Cascade); `MaKH` → `KhachHang` (xóa: Restrict); `MaKM` → `KhuyenMai` (xóa: Restrict).

## `LichSuTonKhos`

Entity: `LichSuTonKho`. Khóa chính: `Id`.

| Cột | Kiểu SQL Server | Bắt buộc |
| --- | --- | --- |
| `Id` | `bigint` | Có |
| `Loai` | `nvarchar(30)` | Có |
| `MaDH` | `int` | Không |
| `MaTui` | `int` | Có |
| `NguoiThucHienId` | `int` | Không |
| `SoLuongThayDoi` | `int` | Có |
| `TaoLuc` | `datetime2` | Có |
| `ThamChieu` | `nvarchar(80)` | Không |
| `TonSau` | `int` | Có |

Chỉ mục: `MaDH` (thường); `NguoiThucHienId` (thường); `MaTui, TaoLuc` (thường).

Quan hệ: `MaDH` → `DonHang` (xóa: Restrict); `MaTui` → `TuiXach` (xóa: Cascade); `NguoiThucHienId` → `TaiKhoan` (xóa: SetNull).

## `LoaiTuis`

Entity: `LoaiTui`. Khóa chính: `maLoai`.

| Cột | Kiểu SQL Server | Bắt buộc |
| --- | --- | --- |
| `maLoai` | `int` | Có |
| `tenLoai` | `nvarchar(100)` | Có |

Chỉ mục: `tenLoai` (duy nhất).

## `MaXacMinhEmails`

Entity: `MaXacMinhEmail`. Khóa chính: `Id`.

| Cột | Kiểu SQL Server | Bắt buộc |
| --- | --- | --- |
| `Id` | `int` | Có |
| `DaDung` | `bit` | Có |
| `GuiLuc` | `datetime2` | Có |
| `HetHan` | `datetime2` | Có |
| `MaBam` | `nvarchar(64)` | Có |
| `MaTK` | `int` | Có |
| `Muoi` | `nvarchar(32)` | Có |
| `SoLanThu` | `int` | Có |

Chỉ mục: `MaTK` (duy nhất).

Quan hệ: `MaTK` → `TaiKhoan` (xóa: Cascade).

## `NgayLeCache`

Entity: `NgayLe`. Khóa chính: `Id`.

| Cột | Kiểu SQL Server | Bắt buộc |
| --- | --- | --- |
| `Id` | `int` | Có |
| `CapNhatLuc` | `datetime2` | Có |
| `Nam` | `int` | Có |
| `Ngay` | `date` | Không |
| `NguonDuLieu` | `nvarchar(50)` | Có |
| `Ten` | `nvarchar(200)` | Có |

Chỉ mục: `Nam` (thường); `Ngay, Ten` (duy nhất).

## `NhatKyCauHinh`

Entity: `NhatKyCauHinh`. Khóa chính: `Id`.

| Cột | Kiểu SQL Server | Bắt buộc |
| --- | --- | --- |
| `Id` | `int` | Có |
| `GiaTriCu` | `nvarchar(500)` | Không |
| `GiaTriMoi` | `nvarchar(500)` | Không |
| `Khoa` | `nvarchar(64)` | Có |
| `NguoiSuaId` | `int` | Không |
| `NguoiSuaTen` | `nvarchar(100)` | Có |
| `SuaLuc` | `datetime2` | Có |

Chỉ mục: `NguoiSuaId` (thường); `SuaLuc` (thường); `Khoa, SuaLuc` (thường).

Quan hệ: `NguoiSuaId` → `TaiKhoan` (xóa: SetNull).

## `NhatKyEmails`

Entity: `NhatKyEmail`. Khóa chính: `Id`.

| Cột | Kiểu SQL Server | Bắt buộc |
| --- | --- | --- |
| `Id` | `bigint` | Có |
| `Loai` | `nvarchar(30)` | Có |
| `Luc` | `datetime2` | Có |
| `NguoiNhan` | `nvarchar(120)` | Không |
| `TrangThai` | `nvarchar(30)` | Có |

Chỉ mục: `Luc` (thường).

## `PasswordResetTokens`

Entity: `PasswordResetToken`. Khóa chính: `Id`.

| Cột | Kiểu SQL Server | Bắt buộc |
| --- | --- | --- |
| `Id` | `int` | Có |
| `HetHan` | `datetime2` | Có |
| `TaoLuc` | `datetime2` | Có |
| `TokenHash` | `nvarchar(64)` | Có |
| `UsedAt` | `datetime2` | Không |
| `maTK` | `int` | Có |

Chỉ mục: `HetHan` (thường); `TokenHash` (duy nhất); `maTK` (thường).

Quan hệ: `maTK` → `TaiKhoan` (xóa: Cascade).

## `PhieuNhapKhos`

Entity: `PhieuNhapKho`. Khóa chính: `Id`.

| Cột | Kiểu SQL Server | Bắt buộc |
| --- | --- | --- |
| `Id` | `bigint` | Có |
| `GhiChu` | `nvarchar(300)` | Không |
| `MaYeuCau` | `nvarchar(64)` | Có |
| `NguoiThucHienId` | `int` | Không |
| `TaoLuc` | `datetime2` | Có |

Chỉ mục: `MaYeuCau` (duy nhất); `NguoiThucHienId` (thường).

Quan hệ: `NguoiThucHienId` → `TaiKhoan` (xóa: SetNull).

## `PhiVanChuyenKhuVuc`

Entity: `PhiVanChuyenKhuVuc`. Khóa chính: `Id`.

| Cột | Kiểu SQL Server | Bắt buộc |
| --- | --- | --- |
| `Id` | `int` | Có |
| `HoatDong` | `bit` | Có |
| `MaKhuVuc` | `nvarchar(40)` | Có |
| `NguongMienPhi` | `decimal(15,2)` | Không |
| `PhiShip` | `decimal(15,2)` | Có |
| `QuanHuyen` | `nvarchar(100)` | Không |
| `TenKhuVuc` | `nvarchar(120)` | Có |
| `ThoiGianGiaoDuKien` | `nvarchar(60)` | Có |
| `ThuTu` | `int` | Có |
| `TinhThanh` | `nvarchar(100)` | Có |

Chỉ mục: `MaKhuVuc` (duy nhất); `TinhThanh, QuanHuyen` (thường).

CHECK: `CK_PhiVanChuyenKhuVuc_NguongMienPhi`: `[NguongMienPhi] IS NULL OR [NguongMienPhi] >= 0`; `CK_PhiVanChuyenKhuVuc_PhiShip`: `[PhiShip] >= 0`.

## `SerialTuis`

Entity: `SerialTui`. Khóa chính: `Id`.

| Cột | Kiểu SQL Server | Bắt buộc |
| --- | --- | --- |
| `Id` | `bigint` | Có |
| `HanBaoHanh` | `datetime2` | Có |
| `MaDH` | `int` | Có |
| `MaSerial` | `nvarchar(32)` | Có |
| `MaTui` | `int` | Có |
| `NgayBan` | `datetime2` | Có |
| `ThuTu` | `int` | Có |

Chỉ mục: `MaSerial` (duy nhất); `MaTui` (thường); `MaDH, MaTui, ThuTu` (duy nhất).

Quan hệ: `MaDH` → `DonHang` (xóa: Cascade); `MaTui` → `TuiXach` (xóa: Restrict).

## `TaiKhoans`

Entity: `TaiKhoan`. Khóa chính: `maTK`.

| Cột | Kiểu SQL Server | Bắt buộc |
| --- | --- | --- |
| `maTK` | `int` | Có |
| `EmailDaXacMinh` | `bit` | Có |
| `PhienQuyen` | `int` | Có |
| `matKhau` | `nvarchar(255)` | Có |
| `tenDangNhap` | `nvarchar(50)` | Có |
| `vaiTro` | `nvarchar(20)` | Có |

Chỉ mục: `tenDangNhap` (duy nhất).

## `ThongSoTuis`

Entity: `ThongSoTui`. Khóa chính: `MaTui`.

| Cột | Kiểu SQL Server | Bắt buộc |
| --- | --- | --- |
| `MaTui` | `int` | Có |
| `CaoCm` | `decimal(8,1)` | Không |
| `ChatLieu` | `nvarchar(100)` | Không |
| `MauSac` | `nvarchar(80)` | Không |
| `RongCm` | `decimal(8,1)` | Không |
| `SauCm` | `decimal(8,1)` | Không |
| `TrongLuongGram` | `int` | Không |

CHECK: `CK_ThongSoTui_Cao`: `[CaoCm] IS NULL OR [CaoCm] > 0`; `CK_ThongSoTui_Rong`: `[RongCm] IS NULL OR [RongCm] > 0`; `CK_ThongSoTui_Sau`: `[SauCm] IS NULL OR [SauCm] > 0`; `CK_ThongSoTui_TrongLuong`: `[TrongLuongGram] IS NULL OR [TrongLuongGram] > 0`.

Quan hệ: `MaTui` → `TuiXach` (xóa: Cascade).

## `ThuongHieus`

Entity: `ThuongHieu`. Khóa chính: `maThuongHieu`.

| Cột | Kiểu SQL Server | Bắt buộc |
| --- | --- | --- |
| `maThuongHieu` | `int` | Có |
| `tenThuongHieu` | `nvarchar(100)` | Có |

Chỉ mục: `tenThuongHieu` (duy nhất).

## `TinNhans`

Entity: `TinNhan`. Khóa chính: `maTN`.

| Cột | Kiểu SQL Server | Bắt buộc |
| --- | --- | --- |
| `maTN` | `bigint` | Có |
| `daDoc` | `bit` | Có |
| `guiLuc` | `datetime2` | Có |
| `maCTC` | `int` | Có |
| `maTKNhanVien` | `int` | Không |
| `noiDung` | `nvarchar(1000)` | Có |
| `tuKhach` | `bit` | Có |

Chỉ mục: `maTKNhanVien` (thường); `maCTC, guiLuc` (thường).

CHECK: `CK_TinNhan_noiDung`: `LEN(LTRIM(RTRIM([noiDung]))) > 0`.

Quan hệ: `maCTC` → `CuocTroChuyen` (xóa: Cascade); `maTKNhanVien` → `TaiKhoan` (xóa: Restrict).

## `TuiXachDipTang`

Entity: `TuiXachDipTang`. Khóa chính: `DipTangId, MaTui`.

| Cột | Kiểu SQL Server | Bắt buộc |
| --- | --- | --- |
| `DipTangId` | `int` | Có |
| `MaTui` | `int` | Có |

Chỉ mục: `MaTui` (thường).

Quan hệ: `DipTangId` → `DipTang` (xóa: Cascade); `MaTui` → `TuiXach` (xóa: Cascade).

## `TuiXachs`

Entity: `TuiXach`. Khóa chính: `maTui`.

| Cột | Kiểu SQL Server | Bắt buộc |
| --- | --- | --- |
| `maTui` | `int` | Có |
| `NgayTao` | `datetime2` | Có |
| `RowVersion` | `rowversion` | Không |
| `badge` | `nvarchar(50)` | Không |
| `donGia` | `decimal(15,2)` | Có |
| `maKM` | `int` | Không |
| `maLoai` | `int` | Có |
| `maThuongHieu` | `int` | Có |
| `moTa` | `nvarchar(max)` | Không |
| `soLuong` | `int` | Có |
| `tenTui` | `nvarchar(150)` | Có |

Chỉ mục: `maKM` (thường); `maLoai` (thường); `maThuongHieu` (thường).

CHECK: `CK_TuiXach_donGia`: `[donGia] >= 0`; `CK_TuiXach_soLuong`: `[soLuong] >= 0`.

Quan hệ: `maKM` → `KhuyenMai` (xóa: mặc định); `maLoai` → `LoaiTui` (xóa: Restrict); `maThuongHieu` → `ThuongHieu` (xóa: Restrict).

## `YeuCauThietKes`

Entity: `YeuCauThietKe`. Khóa chính: `Id`.

| Cột | Kiểu SQL Server | Bắt buộc |
| --- | --- | --- |
| `Id` | `int` | Có |
| `CapNhatLuc` | `datetime2` | Có |
| `ChatLieu` | `nvarchar(100)` | Có |
| `GhiChu` | `nvarchar(1000)` | Không |
| `GiaBao` | `decimal(15,2)` | Không |
| `LoaiTui` | `nvarchar(80)` | Có |
| `MaKH` | `int` | Có |
| `MauSac` | `nvarchar(80)` | Có |
| `NganSach` | `decimal(15,2)` | Có |
| `PhanHoi` | `nvarchar(1000)` | Không |
| `TaoLuc` | `datetime2` | Có |
| `TrangThai` | `nvarchar(30)` | Có |

Chỉ mục: `MaKH, TaoLuc` (thường).

CHECK: `CK_YeuCauThietKe_NganSach`: `[NganSach] > 0`.

Quan hệ: `MaKH` → `KhachHang` (xóa: Restrict).

## `YeuCauThuCus`

Entity: `YeuCauThuCu`. Khóa chính: `Id`.

| Cột | Kiểu SQL Server | Bắt buộc |
| --- | --- | --- |
| `Id` | `int` | Có |
| `CapNhatLuc` | `datetime2` | Có |
| `GhiChu` | `nvarchar(1000)` | Không |
| `GiaChot` | `decimal(15,2)` | Không |
| `GiaUocTinh` | `decimal(15,2)` | Có |
| `HanVoucher` | `datetime2` | Không |
| `Hang` | `nvarchar(30)` | Có |
| `LoaiTui` | `nvarchar(80)` | Có |
| `MaDHSuDung` | `int` | Không |
| `MaKH` | `int` | Có |
| `MaTra` | `nvarchar(16)` | Có |
| `MaVoucher` | `nvarchar(20)` | Không |
| `PhanHoi` | `nvarchar(1000)` | Không |
| `TaoLuc` | `datetime2` | Có |
| `ThuongHieu` | `nvarchar(80)` | Có |
| `TinhTrang` | `nvarchar(1)` | Có |
| `TrangThai` | `nvarchar(30)` | Có |

Chỉ mục: `MaTra` (duy nhất); `MaVoucher` (duy nhất, lọc `[MaVoucher] IS NOT NULL`); `MaKH, TaoLuc` (thường).

Quan hệ: `MaKH` → `KhachHang` (xóa: Restrict).

## `YeuThichs`

Entity: `YeuThich`. Khóa chính: `maKH, maTui`.

| Cột | Kiểu SQL Server | Bắt buộc |
| --- | --- | --- |
| `maKH` | `int` | Có |
| `maTui` | `int` | Có |
| `ngayThem` | `datetime2` | Có |

Chỉ mục: `maTui` (thường).

Quan hệ: `maKH` → `KhachHang` (xóa: Cascade); `maTui` → `TuiXach` (xóa: Cascade).
