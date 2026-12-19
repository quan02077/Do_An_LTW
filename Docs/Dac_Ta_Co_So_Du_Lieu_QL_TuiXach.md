# BẢNG ĐẶC TẢ CHI TIẾT CƠ SỞ DỮ LIỆU

**ĐỒ ÁN: HỆ THỐNG WEBSITE BÁN TÚI XÁCH & BALO THỜI TRANG**

| Thông tin | Giá trị |
| --- | --- |
| **Tên Cơ sở dữ liệu** | `QL_TuiXach` (SQL Server / LocalDB) |
| **Công nghệ ORM** | Entity Framework Core 8 Code-First (`DbContext_TuiXach`) |
| **Mô hình kiến trúc** | ASP.NET Core 8 MVC (Repository, Service & SignalR) |
| **Số lượng bảng** | 27 bảng quan hệ chuẩn hóa |

## 1. TỔNG QUAN VỀ KIẾN TRÚC CƠ SỞ DỮ LIỆU

Cơ sở dữ liệu `QL_TuiXach` được xây dựng theo chuẩn mô hình dữ liệu quan hệ (Relational Database) bằng Entity Framework Core 8 Code-First, phục vụ toàn diện các nghiệp vụ thương mại điện tử bán túi xách & balo thời trang, quản lý kho, thanh toán đối soát ngân hàng, khuyến mãi, đánh giá và chăm sóc khách hàng trực tuyến. Hệ thống gồm **27 bảng** phân bổ thành **6 phân hệ chính**:

- **Phân hệ Người dùng, Xác thực & Khách hàng (4 bảng):** Quản lý tài khoản đăng nhập (`TaiKhoans`), hồ sơ khách hàng (`KhachHangs`), mã OTP/xác thực email & đặt lại mật khẩu (`MaXacThucs`) và nhật ký gửi email (`NhatKyEmails`).
- **Phân hệ Danh mục, Sản phẩm & Khuyến mãi (7 bảng):** Quản lý thương hiệu (`ThuongHieus`), loại túi (`LoaiTuis`), chương trình khuyến mãi & mã giảm giá (`KhuyenMais`), thông tin chi tiết & thông số kỹ thuật sản phẩm (`TuiXachs`), bộ sưu tập hình ảnh (`HinhAnhTuis`), dịp tặng quà (`DipTangs`) và liên kết sản phẩm – dịp tặng (`TuiXachDipTang`).
- **Phân hệ Giỏ hàng, Yêu thích & Đánh giá (4 bảng):** Quản lý giỏ hàng cá nhân (`GioHangs`), chi tiết mặt hàng trong giỏ (`ChiTietGioHangs`), danh sách yêu thích (`YeuThichs`) và đánh giá sao/nhận xét của khách hàng (`DanhGias`).
- **Phân hệ Đơn hàng, Thanh toán & Trả góp (6 bảng):** Quản lý đơn đặt hàng (`DonHangs`), chi tiết sản phẩm trong đơn (`ChiTietDonHangs`), lịch sử trạng thái đơn (`DonHangLichSus`), lịch sử sử dụng mã giảm giá (`KhuyenMaiSuDungs`), giao dịch chuyển khoản ngân hàng (`GiaoDichNganHang`) và cấu hình gói trả góp tham khảo (`GoiTraGops`).
- **Phân hệ Kho hàng & Nhập kho (3 bảng):** Quản lý phiếu nhập kho (`PhieuNhapKhos`), chi tiết dòng phiếu nhập (`DongPhieuNhapKhos`) và sổ cái biến động tồn kho tự động (`LichSuTonKhos`).
- **Phân hệ Hỗ trợ khách hàng & Giao diện (3 bảng):** Quản lý cuộc trò chuyện hỗ trợ trực tuyến (`CuocTroChuyens`), nội dung tin nhắn (`TinNhans`) và bộ nhớ đệm ảnh banner (`BannerAnhCache`).

## 2. SƠ ĐỒ MỐI QUAN HỆ THỰC THỂ (ERD - ENTITY RELATIONSHIP)

```mermaid
erDiagram
    TaiKhoans ||--o| KhachHangs : "1-1 lien ket"
    TaiKhoans ||--o{ MaXacThucs : "co ma xac thuc"
    TaiKhoans ||--o{ PhieuNhapKhos : "lap phieu"
    TaiKhoans ||--o{ LichSuTonKhos : "thuc hien"
    TaiKhoans ||--o{ TinNhans : "nhan vien tra loi"

    KhachHangs ||--o| GioHangs : "1-1 gio hang"
    KhachHangs ||--o| CuocTroChuyens : "1-1 ho tro"
    KhachHangs ||--o{ DonHangs : "dat hang"
    KhachHangs ||--o{ DanhGias : "danh gia"
    KhachHangs ||--o{ YeuThichs : "yeu thich"
    KhachHangs ||--o{ KhuyenMaiSuDungs : "su dung ma"

    ThuongHieus ||--o{ TuiXachs : "so huu"
    LoaiTuis ||--o{ TuiXachs : "phan loai"
    KhuyenMais ||--o{ TuiXachs : "ap dung giam gia"
    KhuyenMais ||--o{ KhuyenMaiSuDungs : "luot dung"

    TuiXachs ||--o{ HinhAnhTuis : "co hinh anh"
    TuiXachs ||--o{ ChiTietGioHangs : "trong gio"
    TuiXachs ||--o{ ChiTietDonHangs : "trong don"
    TuiXachs ||--o{ DanhGias : "duoc danh gia"
    TuiXachs ||--o{ YeuThichs : "duoc yeu thich"
    TuiXachs ||--o{ TuiXachDipTang : "gan dip tang"
    TuiXachs ||--o{ DongPhieuNhapKhos : "nhap kho"
    TuiXachs ||--o{ LichSuTonKhos : "bien dong ton"

    DipTangs ||--o{ TuiXachDipTang : "thuoc dip"

    GioHangs ||--o{ ChiTietGioHangs : "chua san pham"

    DonHangs ||--o{ ChiTietDonHangs : "chua dong hang"
    DonHangs ||--o{ DonHangLichSus : "ghi nhan lich su"
    DonHangs ||--o{ KhuyenMaiSuDungs : "ap dung ma"
    DonHangs ||--o{ GiaoDichNganHang : "doi soat chuyen khoan"
    DonHangs ||--o{ LichSuTonKhos : "xuat hoan ton"

    PhieuNhapKhos ||--o{ DongPhieuNhapKhos : "chua dong nhap"

    CuocTroChuyens ||--o{ TinNhans : "chua tin nhan"

    TaiKhoans {
        int maTK PK
        nvarchar tenDangNhap UK
        nvarchar matKhau
        nvarchar vaiTro
        bit EmailDaXacMinh
        int PhienQuyen
    }

    KhachHangs {
        int maKH PK
        int maTK FK, UK
        nvarchar hoTen
        nvarchar email UK
        nvarchar sdt
        nvarchar diaChi
        date ngaySinh
        bit isVip
    }

    MaXacThucs {
        int Id PK
        int MaTK FK
        nvarchar Loai
        nvarchar MaBam
        nvarchar Muoi
        datetime2 TaoLuc
        datetime2 HetHan
        datetime2 DaDungLuc
        int SoLanThu
    }

    ThuongHieus {
        int maThuongHieu PK
        nvarchar tenThuongHieu UK
    }

    LoaiTuis {
        int maLoai PK
        nvarchar tenLoai UK
    }

    KhuyenMais {
        int maKM PK
        nvarchar tenKM
        nvarchar maGiamGia UK
        decimal phanTramGiam
        decimal DonToiThieu
        int GioiHanMoiNguoi
        int TongLuotToiDa
        datetime2 ngayBatDau
        datetime2 ngayKetThuc
        bit trangThai
    }

    TuiXachs {
        int maTui PK
        nvarchar tenTui
        int maThuongHieu FK
        int maLoai FK
        int maKM FK
        decimal donGia
        int soLuong
        nvarchar badge
        nvarchar ChatLieu
        nvarchar MauSac
        decimal RongCm
        decimal CaoCm
        decimal SauCm
        int TrongLuongGram
        datetime2 NgayTao
        rowversion RowVersion
    }

    HinhAnhTuis {
        int maHinhAnh PK
        int maTui FK
        nvarchar tenHinhAnh
        bit laAnhChinh
        int thuTu
    }

    DipTangs {
        int Id PK
        nvarchar Slug UK
        nvarchar Ten
    }

    TuiXachDipTang {
        int DipTangId PK, FK
        int MaTui PK, FK
    }

    GioHangs {
        int maGioHang PK
        int maKH FK, UK
        datetime2 ngayTao
    }

    ChiTietGioHangs {
        int maGioHang PK, FK
        int maTui PK, FK
        int soLuong
    }

    YeuThichs {
        int maKH PK, FK
        int maTui PK, FK
        datetime2 ngayThem
    }

    DanhGias {
        int maDG PK
        int maKH FK
        int maTui FK
        int soSao
        nvarchar noiDung
        datetime2 ngayTao
    }

    DonHangs {
        int maDH PK
        int maKH FK
        datetime2 ngayDat
        decimal tongTien
        nvarchar trangThai
        nvarchar phuongThucThanhToan
        nvarchar trangThaiThanhToan
        decimal phiVanChuyen
        decimal phiGoiQua
        decimal soTienGiamGia
        nvarchar maGiamGia
        uniqueidentifier khoaDatHang UK
    }

    ChiTietDonHangs {
        int maDH PK, FK
        int maTui PK, FK
        int soLuong
        decimal donGia
        decimal thanhTien
    }

    DonHangLichSus {
        bigint Id PK
        int MaDH FK
        nvarchar Loai
        nvarchar NguonThucHien
        int NguoiThucHienId
        nvarchar GhiChu
        datetime2 TaoLuc
    }

    KhuyenMaiSuDungs {
        bigint Id PK
        int MaKH FK
        int MaKM FK
        int MaDH FK
        nvarchar MaGiamGia
        datetime2 TaoLuc
    }

    GiaoDichNganHang {
        int Id PK
        int MaDH FK
        nvarchar MaGiaoDich UK
        decimal SoTien
        nvarchar NoiDung
        nvarchar TrangThaiXuLy
        bit DaXuLyThuCong
    }

    PhieuNhapKhos {
        bigint Id PK
        nvarchar MaYeuCau UK
        int NguoiThucHienId FK
        nvarchar GhiChu
        datetime2 TaoLuc
    }

    DongPhieuNhapKhos {
        bigint Id PK
        bigint PhieuNhapKhoId FK
        int MaTui FK
        int SoLuong
    }

    LichSuTonKhos {
        bigint Id PK
        int MaTui FK
        int MaDH FK
        int NguoiThucHienId FK
        nvarchar Loai
        int SoLuongThayDoi
        int TonSau
        datetime2 TaoLuc
    }

    CuocTroChuyens {
        int maCTC PK
        int maKH FK, UK
        datetime2 capNhatLuc
    }

    TinNhans {
        bigint maTN PK
        int maCTC FK
        int maTKNhanVien FK
        bit tuKhach
        nvarchar noiDung
        bit daDoc
        datetime2 guiLuc
    }

    NhatKyEmails {
        bigint Id PK
        nvarchar Loai
        nvarchar NguoiNhan
        nvarchar TrangThai
        datetime2 Luc
    }

    GoiTraGops {
        int Id PK
        int SoThang UK
        decimal LaiSuatNamPhanTram
        decimal PhiPhanTram
        bit KichHoat
        datetime2 CapNhatLuc
    }

    BannerAnhCache {
        nvarchar Hash PK
        nvarchar Khoa UK
        nvarchar NguonAnh
        nvarchar ContentType
        varbinary DuLieu
        datetime2 CapNhatLuc
    }
```

> Lưu ý: Ba bảng độc lập (`NhatKyEmails`, `GoiTraGops`, `BannerAnhCache`) không có khóa ngoại sang bảng khác; chúng phục vụ ghi nhật ký gửi email, cấu hình bảng tính trả góp và bộ nhớ đệm ảnh banner.

## 3. ĐẶC TẢ CHI TIẾT 27 BẢNG DỮ LIỆU

### 3.1. Bảng `TaiKhoans` (Tài khoản người dùng)

Lưu trữ thông tin tài khoản đăng nhập, mật khẩu mã hóa (hash), phân quyền, trạng thái xác minh email và phiên bản quyền để vô hiệu hóa cookie khi đổi quyền/mật khẩu.

| Tên cột | Kiểu dữ liệu | Khóa | Ràng buộc | Ý nghĩa / Diễn giải |
| --- | --- | --- | --- | --- |
| `maTK` | `INT` | PK | `IDENTITY(1,1)` | Mã định danh tài khoản tự tăng |
| `tenDangNhap` | `NVARCHAR(50)` | - | `NOT NULL`, `UNIQUE` | Tên đăng nhập hệ thống (không trùng lặp) |
| `matKhau` | `NVARCHAR(255)` | - | `NOT NULL` | Mật khẩu đã được băm (hash) an toàn |
| `vaiTro` | `NVARCHAR(20)` | - | `NOT NULL` | Phân quyền: `'Quản trị viên'`, `'Nhân viên bán hàng'`, `'Khách hàng'` |
| `EmailDaXacMinh` | `BIT` | - | `NOT NULL` | Trạng thái đã xác minh địa chỉ email (`1`: Đã xác minh, `0`: Chưa) |
| `PhienQuyen` | `INT` | - | `NOT NULL`, `DEFAULT 1` | Số phiên quyền/đăng nhập, tăng lên khi thu hồi phiên cũ |

### 3.2. Bảng `KhachHangs` (Hồ sơ khách hàng)

Lưu trữ hồ sơ cá nhân của người mua hàng, liên kết 1-1 với tài khoản đăng nhập.

| Tên cột | Kiểu dữ liệu | Khóa | Ràng buộc | Ý nghĩa / Diễn giải |
| --- | --- | --- | --- | --- |
| `maKH` | `INT` | PK | `IDENTITY(1,1)` | Mã khách hàng tự tăng |
| `maTK` | `INT` | FK | `NOT NULL`, `UNIQUE` | Tham chiếu 1-1 tới `TaiKhoans(maTK)` |
| `hoTen` | `NVARCHAR(100)` | - | `NOT NULL` | Họ và tên đầy đủ của khách hàng |
| `email` | `NVARCHAR(100)` | - | `NULL`, `UNIQUE` (`WHERE email IS NOT NULL`) | Địa chỉ email liên hệ (duy nhất nếu có nhập) |
| `sdt` | `NVARCHAR(15)` | - | `NULL` | Số điện thoại liên hệ |
| `diaChi` | `NVARCHAR(255)` | - | `NULL` | Địa chỉ giao nhận hàng mặc định |
| `ngaySinh` | `DATE` | - | `NULL` | Ngày sinh của khách hàng |
| `isVip` | `BIT` | - | `NOT NULL`, `DEFAULT 0` | Cờ đánh dấu khách hàng thân thiết / VIP |

### 3.3. Bảng `MaXacThucs` (Mã xác thực & Đặt lại mật khẩu)

Lưu trữ mã OTP / token băm dùng cho luồng xác minh email và quên mật khẩu, có thời hạn và đếm số lần thử.

| Tên cột | Kiểu dữ liệu | Khóa | Ràng buộc | Ý nghĩa / Diễn giải |
| --- | --- | --- | --- | --- |
| `Id` | `INT` | PK | `IDENTITY(1,1)` | Mã định danh bản ghi xác thực tự tăng |
| `MaTK` | `INT` | FK | `NOT NULL`, `UNIQUE` (`WHERE Loai = 'XacMinhEmail'`) | Tham chiếu tới `TaiKhoans(maTK)` |
| `Loai` | `NVARCHAR(20)` | - | `NOT NULL` | Loại mã (VD: `'XacMinhEmail'`, đặt lại mật khẩu) |
| `MaBam` | `NVARCHAR(64)` | - | `NOT NULL`, `INDEX` | Chuỗi băm của mã xác thực |
| `Muoi` | `NVARCHAR(32)` | - | `NULL` | Salt dùng khi băm mã xác thực |
| `TaoLuc` | `DATETIME2` | - | `NOT NULL` | Thời điểm tạo mã |
| `HetHan` | `DATETIME2` | - | `NOT NULL`, `INDEX` | Thời điểm hết hạn mã |
| `DaDungLuc` | `DATETIME2` | - | `NULL` | Thời điểm mã được sử dụng (NULL nếu chưa dùng) |
| `SoLanThu` | `INT` | - | `NOT NULL` | Số lần người dùng nhập sai mã |

### 3.4. Bảng `NhatKyEmails` (Nhật ký gửi email)

Ghi nhận lịch sử các email hệ thống đã gửi (xác minh tài khoản, đặt lại mật khẩu, thông báo đơn hàng).

| Tên cột | Kiểu dữ liệu | Khóa | Ràng buộc | Ý nghĩa / Diễn giải |
| --- | --- | --- | --- | --- |
| `Id` | `BIGINT` | PK | `IDENTITY(1,1)` | Mã nhật ký tự tăng |
| `Loai` | `NVARCHAR(30)` | - | `NOT NULL` | Phân loại email hệ thống |
| `NguoiNhan` | `NVARCHAR(120)` | - | `NULL` | Địa chỉ email người nhận |
| `TrangThai` | `NVARCHAR(30)` | - | `NOT NULL` | Kết quả gửi email (thành công / thất bại) |
| `Luc` | `DATETIME2` | - | `NOT NULL`, `INDEX` | Thời điểm thực hiện gửi |

### 3.5. Bảng `ThuongHieus` (Thương hiệu sản phẩm)

Danh mục các thương hiệu thời trang cửa hàng kinh doanh.

| Tên cột | Kiểu dữ liệu | Khóa | Ràng buộc | Ý nghĩa / Diễn giải |
| --- | --- | --- | --- | --- |
| `maThuongHieu` | `INT` | PK | `IDENTITY(1,1)` | Mã thương hiệu tự tăng |
| `tenThuongHieu` | `NVARCHAR(100)` | - | `NOT NULL`, `UNIQUE` | Tên thương hiệu (CHARLES & KEITH, Natoli, Pedro, ELLY, Jamlos...) |

### 3.6. Bảng `LoaiTuis` (Phân loại túi xách)

Danh mục các chủng loại, kiểu dáng túi xách và balo.

| Tên cột | Kiểu dữ liệu | Khóa | Ràng buộc | Ý nghĩa / Diễn giải |
| --- | --- | --- | --- | --- |
| `maLoai` | `INT` | PK | `IDENTITY(1,1)` | Mã loại túi tự tăng |
| `tenLoai` | `NVARCHAR(100)` | - | `NOT NULL`, `UNIQUE` | Tên thể loại (Balo, Túi đeo chéo, Túi tote, Túi dự tiệc, Túi đeo vai, Clutch) |

### 3.7. Bảng `KhuyenMais` (Chương trình khuyến mãi & Mã giảm giá)

Quản lý cả chương trình khuyến mãi gắn trực tiếp trên sản phẩm lẫn mã giảm giá (voucher) áp dụng theo đơn hàng.

| Tên cột | Kiểu dữ liệu | Khóa | Ràng buộc | Ý nghĩa / Diễn giải |
| --- | --- | --- | --- | --- |
| `maKM` | `INT` | PK | `IDENTITY(1,1)` | Mã chương trình khuyến mãi tự tăng |
| `tenKM` | `NVARCHAR(100)` | - | `NOT NULL` | Tên chương trình khuyến mãi |
| `maGiamGia` | `NVARCHAR(30)` | - | `NULL`, `UNIQUE` (`WHERE maGiamGia IS NOT NULL`) | Mã voucher khách nhập khi thanh toán (NULL nếu chỉ giảm trực tiếp sản phẩm) |
| `phanTramGiam` | `DECIMAL(5,2)` | - | `NOT NULL` | Phần trăm giảm giá (VD: 10%, 15%, 20%, 25%, 30%) |
| `DonToiThieu` | `DECIMAL(15,2)` | - | `NULL` | Giá trị đơn hàng tối thiểu để áp dụng mã giảm giá |
| `GioiHanMoiNguoi` | `INT` | - | `NOT NULL` | Số lần tối đa mỗi khách hàng được dùng mã |
| `TongLuotToiDa` | `INT` | - | `NULL` | Tổng số lượt sử dụng tối đa của toàn chương trình |
| `ngayBatDau` | `DATETIME2` | - | `NOT NULL` | Thời điểm bắt đầu áp dụng |
| `ngayKetThuc` | `DATETIME2` | - | `NOT NULL` | Thời điểm kết thúc áp dụng |
| `trangThai` | `BIT` | - | `NOT NULL` | Trạng thái hoạt động (`1`: Kích hoạt, `0`: Ngưng áp dụng) |

### 3.8. Bảng `TuiXachs` (Sản phẩm túi xách)

Lưu trữ thông tin chi tiết từng mặt hàng túi xách, giá niêm yết, tồn kho, thông số kỹ thuật và hỗ trợ kiểm soát đồng thời lạc quan (`RowVersion`).

| Tên cột | Kiểu dữ liệu | Khóa | Ràng buộc | Ý nghĩa / Diễn giải |
| --- | --- | --- | --- | --- |
| `maTui` | `INT` | PK | `IDENTITY(1,1)` | Mã túi xách tự tăng |
| `tenTui` | `NVARCHAR(150)` | - | `NOT NULL` | Tên sản phẩm túi xách đầy đủ |
| `maThuongHieu` | `INT` | FK | `NOT NULL`, `INDEX` | Tham chiếu tới `ThuongHieus(maThuongHieu)` |
| `maLoai` | `INT` | FK | `NOT NULL`, `INDEX` | Tham chiếu tới `LoaiTuis(maLoai)` |
| `maKM` | `INT` | FK | `NULL`, `INDEX` | Tham chiếu tới `KhuyenMais(maKM)` (NULL nếu bán giá gốc) |
| `donGia` | `DECIMAL(15,2)` | - | `NOT NULL`, `CHECK (donGia >= 0)` | Đơn giá gốc niêm yết (VNĐ) |
| `soLuong` | `INT` | - | `NOT NULL`, `CHECK (soLuong >= 0)` | Số lượng sản phẩm thực tế còn trong kho |
| `moTa` | `NVARCHAR(MAX)` | - | `NULL` | Mô tả chi tiết chất liệu, thiết kế, công năng |
| `badge` | `NVARCHAR(50)` | - | `NULL` | Huy hiệu hiển thị (`'Sale Off'`, `'Best Seller'`, `'New Arrival'`) |
| `ChatLieu` | `NVARCHAR(100)` | - | `NULL` | Chất liệu sản phẩm (VD: Da tổng hợp, Vải polyester) |
| `MauSac` | `NVARCHAR(80)` | - | `NULL` | Màu sắc sản phẩm (VD: Đen, Nâu, Xám) |
| `RongCm` | `DECIMAL(8,1)` | - | `NULL`, `CHECK (RongCm IS NULL OR RongCm > 0)` | Chiều rộng túi (cm) |
| `CaoCm` | `DECIMAL(8,1)` | - | `NULL`, `CHECK (CaoCm IS NULL OR CaoCm > 0)` | Chiều cao túi (cm) |
| `SauCm` | `DECIMAL(8,1)` | - | `NULL`, `CHECK (SauCm IS NULL OR SauCm > 0)` | Chiều sâu / độ dày túi (cm) |
| `TrongLuongGram` | `INT` | - | `NULL`, `CHECK (TrongLuongGram IS NULL OR TrongLuongGram > 0)` | Trọng lượng sản phẩm (gram) |
| `NgayTao` | `DATETIME2` | - | `NOT NULL` | Thời điểm tạo sản phẩm |
| `RowVersion` | `ROWVERSION` | - | `NULL` (Concurrency Token) | Dấu phiên bản chống ghi đè tồn kho khi cập nhật đồng thời |

### 3.9. Bảng `HinhAnhTuis` (Hình ảnh sản phẩm)

Lưu trữ bộ sưu tập hình ảnh nhiều góc nhìn cho từng sản phẩm túi xách.

| Tên cột | Kiểu dữ liệu | Khóa | Ràng buộc | Ý nghĩa / Diễn giải |
| --- | --- | --- | --- | --- |
| `maHinhAnh` | `INT` | PK | `IDENTITY(1,1)` | Mã hình ảnh tự tăng |
| `maTui` | `INT` | FK | `NOT NULL`, `INDEX` | Tham chiếu tới `TuiXachs(maTui)` |
| `tenHinhAnh` | `NVARCHAR(255)` | - | `NOT NULL` | Tên file ảnh (VD: `tui1_1.png`, `tui1_2.png`...) |
| `laAnhChinh` | `BIT` | - | `NOT NULL` | Cờ ảnh đại diện chính (`1`: Ảnh chính, `0`: Ảnh phụ) |
| `thuTu` | `INT` | - | `NOT NULL` | Thứ tự hiển thị trong gallery (1, 2, 3...) |

### 3.10. Bảng `DipTangs` (Dịp tặng quà)

Danh mục các dịp tặng quà giúp khách hàng lọc và chọn gợi ý quà tặng.

| Tên cột | Kiểu dữ liệu | Khóa | Ràng buộc | Ý nghĩa / Diễn giải |
| --- | --- | --- | --- | --- |
| `Id` | `INT` | PK | `IDENTITY(1,1)` | Mã dịp tặng tự tăng |
| `Slug` | `NVARCHAR(80)` | - | `NOT NULL`, `UNIQUE` | Đường dẫn thân thiện không dấu (VD: `sinh-nhat`, `tot-nghiep`) |
| `Ten` | `NVARCHAR(80)` | - | `NOT NULL` | Tên dịp tặng hiển thị (Sinh nhật, Tốt nghiệp, Quà công sở...) |

### 3.11. Bảng `TuiXachDipTang` (Liên kết Túi xách – Dịp tặng)

Bảng trung gian thể hiện quan hệ nhiều-nhiều (N-N) giữa sản phẩm `TuiXachs` và danh mục `DipTangs`.

| Tên cột | Kiểu dữ liệu | Khóa | Ràng buộc | Ý nghĩa / Diễn giải |
| --- | --- | --- | --- | --- |
| `DipTangId` | `INT` | PK, FK | `NOT NULL` | Tham chiếu tới `DipTangs(Id)` |
| `MaTui` | `INT` | PK, FK | `NOT NULL`, `INDEX` | Tham chiếu tới `TuiXachs(maTui)` |

### 3.12. Bảng `GioHangs` (Giỏ hàng của khách hàng)

Quản lý giỏ hàng hiện thời của từng khách hàng theo quan hệ 1-1.

| Tên cột | Kiểu dữ liệu | Khóa | Ràng buộc | Ý nghĩa / Diễn giải |
| --- | --- | --- | --- | --- |
| `maGioHang` | `INT` | PK | `IDENTITY(1,1)` | Mã giỏ hàng tự tăng |
| `maKH` | `INT` | FK | `NOT NULL`, `UNIQUE` | Tham chiếu 1-1 tới `KhachHangs(maKH)` |
| `ngayTao` | `DATETIME2` | - | `NOT NULL` | Thời điểm khởi tạo giỏ hàng |

### 3.13. Bảng `ChiTietGioHangs` (Chi tiết mặt hàng trong giỏ)

Bảng trung gian lưu các sản phẩm và số lượng khách hàng đang chọn mua trong giỏ.

| Tên cột | Kiểu dữ liệu | Khóa | Ràng buộc | Ý nghĩa / Diễn giải |
| --- | --- | --- | --- | --- |
| `maGioHang` | `INT` | PK, FK | `NOT NULL` | Tham chiếu tới `GioHangs(maGioHang)` |
| `maTui` | `INT` | PK, FK | `NOT NULL`, `INDEX` | Tham chiếu tới `TuiXachs(maTui)` |
| `soLuong` | `INT` | - | `NOT NULL`, `CHECK (soLuong > 0)` | Số lượng mặt hàng khách muốn đặt mua |

### 3.14. Bảng `YeuThichs` (Danh sách sản phẩm yêu thích)

Lưu danh sách các túi xách mà khách hàng đánh dấu yêu thích (Wishlist).

| Tên cột | Kiểu dữ liệu | Khóa | Ràng buộc | Ý nghĩa / Diễn giải |
| --- | --- | --- | --- | --- |
| `maKH` | `INT` | PK, FK | `NOT NULL` | Tham chiếu tới `KhachHangs(maKH)` |
| `maTui` | `INT` | PK, FK | `NOT NULL`, `INDEX` | Tham chiếu tới `TuiXachs(maTui)` |
| `ngayThem` | `DATETIME2` | - | `NOT NULL` | Thời điểm thêm vào danh sách yêu thích |

### 3.15. Bảng `DanhGias` (Đánh giá sản phẩm)

Lưu trữ số sao và nhận xét của khách hàng đã mua hàng cho từng sản phẩm (mỗi khách chỉ đánh giá 1 lần / sản phẩm).

| Tên cột | Kiểu dữ liệu | Khóa | Ràng buộc | Ý nghĩa / Diễn giải |
| --- | --- | --- | --- | --- |
| `maDG` | `INT` | PK | `IDENTITY(1,1)` | Mã đánh giá tự tăng |
| `maKH` | `INT` | FK | `NOT NULL`, `UNIQUE(maKH, maTui)` | Tham chiếu tới `KhachHangs(maKH)` |
| `maTui` | `INT` | FK | `NOT NULL`, `INDEX` | Tham chiếu tới `TuiXachs(maTui)` |
| `soSao` | `INT` | - | `NOT NULL`, `CHECK (soSao BETWEEN 1 AND 5)` | Điểm đánh giá từ 1 đến 5 sao |
| `noiDung` | `NVARCHAR(1000)` | - | `NULL` | Nội dung nhận xét chi tiết của khách hàng |
| `ngayTao` | `DATETIME2` | - | `NOT NULL` | Thời điểm gửi đánh giá |

### 3.16. Bảng `DonHangs` (Đơn đặt hàng)

Lưu trữ thông tin hóa đơn đặt hàng, người nhận, lịch giao hàng, gói quà, mã giảm giá, phương thức & trạng thái thanh toán và khóa chống đặt trùng (`khoaDatHang`).

| Tên cột | Kiểu dữ liệu | Khóa | Ràng buộc | Ý nghĩa / Diễn giải |
| --- | --- | --- | --- | --- |
| `maDH` | `INT` | PK | `IDENTITY(1,1)` | Mã đơn hàng tự tăng |
| `maKH` | `INT` | FK | `NOT NULL`, `INDEX(maKH, maGiamGia, ngayDat)` | Tham chiếu tới `KhachHangs(maKH)` |
| `ngayDat` | `DATETIME2` | - | `NOT NULL` | Thời điểm khách hàng đặt đơn |
| `tongTien` | `DECIMAL(15,2)` | - | `NOT NULL`, `CHECK (tongTien >= 0)` | Tổng số tiền thanh toán cuối cùng (VNĐ) |
| `trangThai` | `NVARCHAR(50)` | - | `NOT NULL`, `CHECK IN ('Chờ duyệt', 'Đang giao', 'Hoàn tất', 'Đã hủy')` | Trạng thái xử lý đơn hàng |
| `tenNguoiNhan` | `NVARCHAR(100)` | - | `NOT NULL` | Họ tên người nhận hàng |
| `sdtNguoiNhan` | `NVARCHAR(15)` | - | `NOT NULL` | Số điện thoại người nhận |
| `diaChiNhan` | `NVARCHAR(255)` | - | `NOT NULL` | Địa chỉ giao hàng chi tiết |
| `khuVucGiao` | `NVARCHAR(160)` | - | `NULL` | Khu vực giao hàng để tính phí vận chuyển |
| `thoiGianGiaoDuKien` | `NVARCHAR(60)` | - | `NULL` | Thời gian giao dự kiến |
| `ngayHenGiao` | `DATETIME2` | - | `NULL` | Ngày khách hẹn nhận hàng |
| `khungGioGiao` | `NVARCHAR(20)` | - | `NULL`, `CHECK IS NULL OR IN ('08-12', '13-17', '18-21')` | Khung giờ hẹn giao hàng |
| `phiVanChuyen` | `DECIMAL(15,2)` | - | `NOT NULL`, `CHECK (phiVanChuyen >= 0)` | Phí vận chuyển (VNĐ) |
| `maGiamGia` | `NVARCHAR(30)` | - | `NULL` | Mã giảm giá áp dụng cho đơn |
| `soTienGiamGia` | `DECIMAL(15,2)` | - | `NOT NULL` | Số tiền đã giảm từ mã giảm giá (VNĐ) |
| `laQuaTang` | `BIT` | - | `NOT NULL` | Đánh dấu đơn hàng là quà tặng |
| `goiQua` | `BIT` | - | `NOT NULL` | Yêu cầu dịch vụ gói quà |
| `phiGoiQua` | `DECIMAL(15,2)` | - | `NOT NULL`, `CHECK (phiGoiQua >= 0)` | Phí gói quà (VNĐ) |
| `anGiaTrenPhieu` | `BIT` | - | `NOT NULL` | Ẩn đơn giá trên phiếu giao hàng |
| `loiNhanThiep` | `NVARCHAR(200)` | - | `NULL` | Lời nhắn in trên thiệp tặng |
| `phuongThucThanhToan` | `NVARCHAR(20)` | - | `NOT NULL`, `CHECK IN ('COD', 'ChuyenKhoan')` | Phương thức thanh toán |
| `trangThaiThanhToan` | `NVARCHAR(20)` | - | `NOT NULL`, `DEFAULT 'ChuaThanhToan'`, `CHECK IN ('ChuaThanhToan', 'ChoXacNhan', 'DaThanhToan')` | Trạng thái thanh toán |
| `ngayThanhToan` | `DATETIME2` | - | `NULL` | Thời điểm xác nhận đã thanh toán |
| `canHoanTien` | `BIT` | - | `NOT NULL` | Cờ báo đơn cần hoàn tiền cho khách |
| `canXuLyThanhToan` | `BIT` | - | `NOT NULL` | Cờ báo thanh toán lệch cần nhân viên kiểm tra |
| `khoaDatHang` | `UNIQUEIDENTIFIER` | - | `NULL`, `UNIQUE` (`WHERE khoaDatHang IS NOT NULL`) | Idempotency key chống tạo trùng đơn hàng |
| `XacNhanThongTinLuc` | `DATETIME2` | - | `NULL` | Thời điểm khách xác nhận thông tin người nhận đơn hàng |
| `ghiChu` | `NVARCHAR(500)` | - | `NULL` | Ghi chú bổ sung của khách hàng |

### 3.17. Bảng `ChiTietDonHangs` (Chi tiết các mặt hàng trong đơn hàng)

Bảo toàn lịch sử các sản phẩm trong đơn hàng với đơn giá chốt tại thời điểm mua.

| Tên cột | Kiểu dữ liệu | Khóa | Ràng buộc | Ý nghĩa / Diễn giải |
| --- | --- | --- | --- | --- |
| `maDH` | `INT` | PK, FK | `NOT NULL` | Tham chiếu tới `DonHangs(maDH)` |
| `maTui` | `INT` | PK, FK | `NOT NULL`, `INDEX` | Tham chiếu tới `TuiXachs(maTui)` |
| `soLuong` | `INT` | - | `NOT NULL`, `CHECK (soLuong > 0)` | Số lượng mặt hàng đã mua |
| `donGia` | `DECIMAL(15,2)` | - | `NOT NULL`, `CHECK (donGia >= 0)` | Đơn giá chốt tại thời điểm đặt hàng |
| `thanhTien` | `DECIMAL(15,2)` | - | `NOT NULL`, `CHECK (thanhTien >= 0)` | Thành tiền của dòng sản phẩm (`soLuong * donGia`) |

### 3.18. Bảng `DonHangLichSus` (Lịch sử trạng thái đơn hàng)

Ghi nhận đầy đủ các mốc thay đổi vòng đời đơn hàng và thanh toán (ai thực hiện, từ nguồn nào, lúc nào).

| Tên cột | Kiểu dữ liệu | Khóa | Ràng buộc | Ý nghĩa / Diễn giải |
| --- | --- | --- | --- | --- |
| `Id` | `BIGINT` | PK | `IDENTITY(1,1)` | Mã bản ghi lịch sử tự tăng |
| `MaDH` | `INT` | FK | `NOT NULL`, `INDEX(MaDH, TaoLuc)` | Tham chiếu tới `DonHangs(maDH)` |
| `Loai` | `NVARCHAR(40)` | - | `NOT NULL` | Loại sự kiện (đặt đơn, duyệt, giao hàng, hoàn tất, hủy, thanh toán...) |
| `NguonThucHien` | `NVARCHAR(30)` | - | `NOT NULL` | Nguồn phát sinh (Khách hàng, Quản trị, Webhook...) |
| `NguoiThucHienId` | `INT` | - | `NULL` | Mã tài khoản thực hiện thao tác (nếu có) |
| `GhiChu` | `NVARCHAR(300)` | - | `NULL` | Diễn giải chi tiết thay đổi |
| `TaoLuc` | `DATETIME2` | - | `NOT NULL` | Thời điểm phát sinh sự kiện |

### 3.19. Bảng `KhuyenMaiSuDungs` (Lịch sử sử dụng mã giảm giá)

Theo dõi lượt sử dụng mã khuyến mãi theo từng khách hàng và đơn hàng để kiểm soát giới hạn lượt dùng.

| Tên cột | Kiểu dữ liệu | Khóa | Ràng buộc | Ý nghĩa / Diễn giải |
| --- | --- | --- | --- | --- |
| `Id` | `BIGINT` | PK | `IDENTITY(1,1)` | Mã bản ghi tự tăng |
| `MaKH` | `INT` | FK | `NOT NULL`, `UNIQUE(MaKH, MaGiamGia, MaDH)` | Tham chiếu tới `KhachHangs(maKH)` |
| `MaKM` | `INT` | FK | `NOT NULL`, `INDEX` | Tham chiếu tới `KhuyenMais(maKM)` |
| `MaDH` | `INT` | FK | `NOT NULL`, `INDEX` | Tham chiếu tới `DonHangs(maDH)` |
| `MaGiamGia` | `NVARCHAR(30)` | - | `NOT NULL` | Mã giảm giá đã áp dụng |
| `TaoLuc` | `DATETIME2` | - | `NOT NULL` | Thời điểm ghi nhận lượt dùng |

### 3.20. Bảng `GiaoDichNganHang` (Giao dịch chuyển khoản ngân hàng)

Lưu trữ các giao dịch nhận từ webhook ngân hàng để tự động đối soát với đơn hàng chuyển khoản và xử lý ngoại lệ.

| Tên cột | Kiểu dữ liệu | Khóa | Ràng buộc | Ý nghĩa / Diễn giải |
| --- | --- | --- | --- | --- |
| `Id` | `INT` | PK | `IDENTITY(1,1)` | Mã bản ghi giao dịch tự tăng |
| `MaDH` | `INT` | FK | `NULL`, `INDEX` | Tham chiếu tới `DonHangs(maDH)` (NULL nếu không khớp đơn) |
| `MaGiaoDich` | `NVARCHAR(100)` | - | `NOT NULL`, `UNIQUE` | Mã giao dịch duy nhất từ phía ngân hàng |
| `SoTien` | `DECIMAL(15,2)` | - | `NOT NULL`, `CHECK (SoTien > 0)` | Số tiền chuyển khoản nhận được (VNĐ) |
| `NoiDung` | `NVARCHAR(300)` | - | `NOT NULL` | Nội dung chuyển khoản |
| `ThoiGianGiaoDich` | `DATETIME2` | - | `NOT NULL` | Thời gian phát sinh giao dịch tại ngân hàng |
| `NhanLuc` | `DATETIME2` | - | `NOT NULL` | Thời điểm hệ thống tiếp nhận webhook |
| `TrangThaiXuLy` | `NVARCHAR(30)` | - | `NOT NULL`, `CHECK IN ('DaKhop', 'CanHoanTien', 'CanXuLyTay', 'KhongKhopDon')`, `INDEX(TrangThaiXuLy, DaXuLyThuCong)` | Kết quả đối soát tự động |
| `DaXuLyThuCong` | `BIT` | - | `NOT NULL` | Cờ xác nhận nhân viên đã xử lý ngoại lệ |
| `GhiChuXuLy` | `NVARCHAR(300)` | - | `NULL` | Ghi chú của quản trị viên khi xử lý thủ công |

### 3.21. Bảng `GoiTraGops` (Cấu hình gói trả góp tham khảo)

Lưu cấu hình kỳ hạn, lãi suất năm và phí chuyển đổi phục vụ bảng tính trả góp trên trang chi tiết sản phẩm.

| Tên cột | Kiểu dữ liệu | Khóa | Ràng buộc | Ý nghĩa / Diễn giải |
| --- | --- | --- | --- | --- |
| `Id` | `INT` | PK | `IDENTITY(1,1)` | Mã gói trả góp tự tăng |
| `SoThang` | `INT` | - | `NOT NULL`, `UNIQUE` | Kỳ hạn trả góp theo tháng (3, 6, 12...) |
| `LaiSuatNamPhanTram` | `DECIMAL(5,2)` | - | `NOT NULL` | Lãi suất tham khảo theo năm (%) |
| `PhiPhanTram` | `DECIMAL(5,2)` | - | `NOT NULL` | Phí chuyển đổi trả góp (%) |
| `KichHoat` | `BIT` | - | `NOT NULL` | Trạng thái hiển thị gói (`1`: Đang áp dụng, `0`: Ẩn) |
| `CapNhatLuc` | `DATETIME2` | - | `NOT NULL` | Thời điểm cập nhật cấu hình gần nhất |

### 3.22. Bảng `PhieuNhapKhos` (Phiếu nhập kho)

Quản lý chứng từ nhập thêm hàng vào kho, kèm mã yêu cầu chống nhập trùng.

| Tên cột | Kiểu dữ liệu | Khóa | Ràng buộc | Ý nghĩa / Diễn giải |
| --- | --- | --- | --- | --- |
| `Id` | `BIGINT` | PK | `IDENTITY(1,1)` | Mã phiếu nhập tự tăng |
| `MaYeuCau` | `NVARCHAR(64)` | - | `NOT NULL`, `UNIQUE` | Mã yêu cầu nhập kho duy nhất (idempotency) |
| `NguoiThucHienId` | `INT` | FK | `NULL`, `INDEX` | Tham chiếu tới `TaiKhoans(maTK)` (nhân viên/quản trị lập phiếu) |
| `GhiChu` | `NVARCHAR(300)` | - | `NULL` | Ghi chú đợt nhập hàng |
| `TaoLuc` | `DATETIME2` | - | `NOT NULL` | Thời điểm lập phiếu nhập |

### 3.23. Bảng `DongPhieuNhapKhos` (Chi tiết dòng phiếu nhập kho)

Lưu từng sản phẩm và số lượng nhập tương ứng trong mỗi phiếu nhập kho.

| Tên cột | Kiểu dữ liệu | Khóa | Ràng buộc | Ý nghĩa / Diễn giải |
| --- | --- | --- | --- | --- |
| `Id` | `BIGINT` | PK | `IDENTITY(1,1)` | Mã dòng phiếu nhập tự tăng |
| `PhieuNhapKhoId` | `BIGINT` | FK | `NOT NULL`, `UNIQUE(PhieuNhapKhoId, MaTui)` | Tham chiếu tới `PhieuNhapKhos(Id)` |
| `MaTui` | `INT` | FK | `NOT NULL`, `INDEX` | Tham chiếu tới `TuiXachs(maTui)` |
| `SoLuong` | `INT` | - | `NOT NULL` | Số lượng sản phẩm nhập thêm |

### 3.24. Bảng `LichSuTonKhos` (Sổ cái biến động tồn kho)

Tự động ghi nhận mọi biến động tăng/giảm số lượng tồn của `TuiXachs` trong `SaveChanges` (nhập kho, bán hàng, hủy hoàn, điều chỉnh).

| Tên cột | Kiểu dữ liệu | Khóa | Ràng buộc | Ý nghĩa / Diễn giải |
| --- | --- | --- | --- | --- |
| `Id` | `BIGINT` | PK | `IDENTITY(1,1)` | Mã bản ghi sổ cái tự tăng |
| `MaTui` | `INT` | FK | `NOT NULL`, `INDEX(MaTui, TaoLuc)` | Tham chiếu tới `TuiXachs(maTui)` |
| `MaDH` | `INT` | FK | `NULL`, `INDEX` | Tham chiếu tới `DonHangs(maDH)` (nếu biến động do đơn hàng) |
| `NguoiThucHienId` | `INT` | FK | `NULL`, `INDEX` | Tham chiếu tới `TaiKhoans(maTK)` |
| `Loai` | `NVARCHAR(30)` | - | `NOT NULL` | Loại biến động (`'Nhập'`, `'Bán'`, `'Hủy hoàn'`, `'Điều chỉnh'`) |
| `SoLuongThayDoi` | `INT` | - | `NOT NULL` | Mức thay đổi tồn kho (dương khi nhập/hoàn, âm khi bán) |
| `TonSau` | `INT` | - | `NOT NULL` | Số lượng tồn kho sau khi biến động |
| `ThamChieu` | `NVARCHAR(80)` | - | `NULL` | Mã chứng từ tham chiếu (Phiếu nhập / Đơn hàng) |
| `TaoLuc` | `DATETIME2` | - | `NOT NULL` | Thời điểm ghi nhận biến động |

### 3.25. Bảng `CuocTroChuyens` (Cuộc trò chuyện hỗ trợ trực tuyến)

Quản lý phòng trò chuyện hỗ trợ giữa mỗi khách hàng và đội ngũ nhân viên qua SignalR (quan hệ 1-1 với khách hàng).

| Tên cột | Kiểu dữ liệu | Khóa | Ràng buộc | Ý nghĩa / Diễn giải |
| --- | --- | --- | --- | --- |
| `maCTC` | `INT` | PK | `IDENTITY(1,1)` | Mã cuộc trò chuyện tự tăng |
| `maKH` | `INT` | FK | `NOT NULL`, `UNIQUE` | Tham chiếu 1-1 tới `KhachHangs(maKH)` |
| `capNhatLuc` | `DATETIME2` | - | `NOT NULL` | Thời điểm phát sinh tin nhắn mới nhất |

### 3.26. Bảng `TinNhans` (Tin nhắn hỗ trợ)

Lưu trữ toàn bộ nội dung trao đổi trong cuộc trò chuyện giữa khách hàng và nhân viên hỗ trợ.

| Tên cột | Kiểu dữ liệu | Khóa | Ràng buộc | Ý nghĩa / Diễn giải |
| --- | --- | --- | --- | --- |
| `maTN` | `BIGINT` | PK | `IDENTITY(1,1)` | Mã tin nhắn tự tăng |
| `maCTC` | `INT` | FK | `NOT NULL`, `INDEX(maCTC, guiLuc)` | Tham chiếu tới `CuocTroChuyens(maCTC)` |
| `maTKNhanVien` | `INT` | FK | `NULL`, `INDEX` | Tham chiếu tới `TaiKhoans(maTK)` (NULL nếu khách gửi) |
| `tuKhach` | `BIT` | - | `NOT NULL` | Cờ phân biệt chiều gửi (`1`: Từ khách hàng, `0`: Từ nhân viên) |
| `noiDung` | `NVARCHAR(1000)` | - | `NOT NULL`, `CHECK (LEN(LTRIM(RTRIM(noiDung))) > 0)` | Nội dung tin nhắn (không được rỗng) |
| `daDoc` | `BIT` | - | `NOT NULL` | Trạng thái đã đọc (`1`: Đã đọc, `0`: Chưa đọc) |
| `guiLuc` | `DATETIME2` | - | `NOT NULL` | Thời điểm gửi tin nhắn |

### 3.27. Bảng `BannerAnhCache` (Bộ nhớ đệm ảnh banner)

Lưu trữ nhị phân hình ảnh banner trang chủ đã tải về từ nguồn ngoài kèm thông tin ghi công để tránh phụ thuộc mạng khi hiển thị.

| Tên cột | Kiểu dữ liệu | Khóa | Ràng buộc | Ý nghĩa / Diễn giải |
| --- | --- | --- | --- | --- |
| `Hash` | `NVARCHAR(16)` | PK | `NOT NULL` | Mã băm định danh ảnh banner |
| `Khoa` | `NVARCHAR(80)` | - | `NULL`, `UNIQUE` (`WHERE Khoa IS NOT NULL`) | Khóa vị trí banner (duy nhất nếu có) |
| `NguonAnh` | `NVARCHAR(20)` | - | `NOT NULL` | Tên nguồn ảnh gốc |
| `TuKhoa` | `NVARCHAR(MAX)` | - | `NOT NULL` | Từ khóa tìm ảnh |
| `CreditUrl` | `NVARCHAR(MAX)` | - | `NOT NULL` | Liên kết ghi công tác giả/nguồn ảnh |
| `ContentType` | `NVARCHAR(50)` | - | `NOT NULL` | MIME type của ảnh (VD: `image/jpeg`, `image/webp`) |
| `DuLieu` | `VARBINARY(MAX)` | - | `NOT NULL` | Dữ liệu nhị phân của file ảnh |
| `CapNhatLuc` | `DATETIME2` | - | `NOT NULL` | Thời điểm cập nhật cache |

## 4. BẢNG TỔNG HỢP CÁC RÀNG BUỘC TOÀN VẸN (KHÓA NGOẠI)

| Bảng con | Cột khóa ngoại | Bảng cha tham chiếu | Cột khóa chính | Hành vi khi xóa (`OnDelete`) | Ý nghĩa quan hệ |
| --- | --- | --- | --- | --- | --- |
| `KhachHangs` | `maTK` | `TaiKhoans` | `maTK` | `Cascade` | 1 Khách hàng liên kết 1 Tài khoản (1-1) |
| `MaXacThucs` | `MaTK` | `TaiKhoans` | `maTK` | `Cascade` | 1 Tài khoản có các mã xác thực email / mật khẩu (1-N) |
| `TuiXachs` | `maThuongHieu` | `ThuongHieus` | `maThuongHieu` | `Restrict` | Túi xách thuộc về một Thương hiệu (chặn xóa cha nếu còn sản phẩm) |
| `TuiXachs` | `maLoai` | `LoaiTuis` | `maLoai` | `Restrict` | Túi xách thuộc về một Loại túi (chặn xóa cha nếu còn sản phẩm) |
| `TuiXachs` | `maKM` | `KhuyenMais` | `maKM` | `ClientSetNull` / mặc định | Túi xách có thể gắn chương trình khuyến mãi (nullable) |
| `HinhAnhTuis` | `maTui` | `TuiXachs` | `maTui` | `Cascade` | 1 Túi xách có nhiều ảnh góc chụp (1-N) |
| `TuiXachDipTang` | `DipTangId` | `DipTangs` | `Id` | `Cascade` | Liên kết N-N sản phẩm với dịp tặng quà |
| `TuiXachDipTang` | `MaTui` | `TuiXachs` | `maTui` | `Cascade` | Liên kết N-N sản phẩm với dịp tặng quà |
| `GioHangs` | `maKH` | `KhachHangs` | `maKH` | `Cascade` | 1 Khách hàng có 1 Giỏ hàng cá nhân (1-1) |
| `ChiTietGioHangs` | `maGioHang` | `GioHangs` | `maGioHang` | `Cascade` | Dòng chi tiết thuộc Giỏ hàng |
| `ChiTietGioHangs` | `maTui` | `TuiXachs` | `maTui` | `Cascade` | Mặt hàng trong giỏ tham chiếu Túi xách |
| `YeuThichs` | `maKH` | `KhachHangs` | `maKH` | `Cascade` | Danh sách sản phẩm yêu thích của Khách hàng |
| `YeuThichs` | `maTui` | `TuiXachs` | `maTui` | `Cascade` | Sản phẩm được đánh dấu yêu thích |
| `DanhGias` | `maKH` | `KhachHangs` | `maKH` | `Cascade` | Khách hàng viết đánh giá sản phẩm |
| `DanhGias` | `maTui` | `TuiXachs` | `maTui` | `Cascade` | Sản phẩm được đánh giá |
| `DonHangs` | `maKH` | `KhachHangs` | `maKH` | `Cascade` | 1 Khách hàng đặt nhiều Đơn hàng (1-N) |
| `ChiTietDonHangs` | `maDH` | `DonHangs` | `maDH` | `Cascade` | Dòng sản phẩm thuộc Đơn hàng |
| `ChiTietDonHangs` | `maTui` | `TuiXachs` | `maTui` | `Restrict` | Bảo toàn chứng từ bán hàng, chặn xóa sản phẩm đã bán |
| `DonHangLichSus` | `MaDH` | `DonHangs` | `maDH` | `Cascade` | Lịch sử các mốc trạng thái của Đơn hàng |
| `KhuyenMaiSuDungs` | `MaDH` | `DonHangs` | `maDH` | `Cascade` | Lượt dùng mã gắn với Đơn hàng |
| `KhuyenMaiSuDungs` | `MaKH` | `KhachHangs` | `maKH` | `Restrict` | Khách hàng đã sử dụng mã giảm giá |
| `KhuyenMaiSuDungs` | `MaKM` | `KhuyenMais` | `maKM` | `Restrict` | Chương trình khuyến mãi đã phát sinh lượt dùng |
| `GiaoDichNganHang` | `MaDH` | `DonHangs` | `maDH` | `SetNull` | Giao dịch ngân hàng đối soát với Đơn hàng |
| `PhieuNhapKhos` | `NguoiThucHienId` | `TaiKhoans` | `maTK` | `SetNull` | Tài khoản lập phiếu nhập kho |
| `DongPhieuNhapKhos` | `PhieuNhapKhoId` | `PhieuNhapKhos` | `Id` | `Cascade` | Chi tiết sản phẩm thuộc Phiếu nhập kho |
| `DongPhieuNhapKhos` | `MaTui` | `TuiXachs` | `maTui` | `Restrict` | Sản phẩm được nhập kho |
| `LichSuTonKhos` | `MaTui` | `TuiXachs` | `maTui` | `Cascade` | Sổ cái tồn kho theo từng sản phẩm |
| `LichSuTonKhos` | `MaDH` | `DonHangs` | `maDH` | `Restrict` | Biến động tồn kho gắn với Đơn hàng (nếu có) |
| `LichSuTonKhos` | `NguoiThucHienId` | `TaiKhoans` | `maTK` | `SetNull` | Tài khoản thực hiện thay đổi tồn kho |
| `CuocTroChuyens` | `maKH` | `KhachHangs` | `maKH` | `Cascade` | 1 Khách hàng có 1 Cuộc trò chuyện hỗ trợ (1-1) |
| `TinNhans` | `maCTC` | `CuocTroChuyens` | `maCTC` | `Cascade` | Tin nhắn thuộc Cuộc trò chuyện |
| `TinNhans` | `maTKNhanVien` | `TaiKhoans` | `maTK` | `Restrict` | Nhân viên trả lời tin nhắn (giữ toàn vẹn lịch sử chat) |

## 5. TỔNG HỢP DỮ LIỆU MẪU BAN ĐẦU (SEED DATA TRONG `DbInitializer.cs`)

Dữ liệu mẫu ban đầu được khởi tạo tự động thông qua `DoAnLTW/DoAnLTW/Data/DbInitializer.cs` sau khi chạy `Database.MigrateAsync()`:

- **Tài khoản người dùng (6 tài khoản):** 1 tài khoản Quản trị viên (`admin` / mật khẩu demo `123456` đã hash, vai trò `'Quản trị viên'`) và 5 tài khoản khách hàng (`minhquan`, `ngocanh`, `thanhhoa`, `quanghuy`, `thimai`, vai trò `'Khách hàng'`).
- **Khách hàng (5 hồ sơ):** Đầy đủ họ tên, email, số điện thoại và địa chỉ tại TP. Hồ Chí Minh, Bình Dương, Đồng Nai, Long An.
- **Thương hiệu (5 thương hiệu):** `CHARLES & KEITH`, `Natoli`, `Pedro`, `ELLY`, `Jamlos`.
- **Loại túi (6 phân loại):** `Balo`, `Túi đeo chéo`, `Túi tote`, `Túi dự tiệc`, `Túi đeo vai`, `Clutch`.
- **Khuyến mãi (5 chương trình):** Khuyến mãi tháng 9 (10%), Sale cuối tuần (15%), Ưu đãi khách hàng mới (20%), Sale mùa thu (25%), Siêu sale cuối năm (30%).
- **Dịp tặng quà (6 dịp):** Sinh nhật (`sinh-nhat`), Tốt nghiệp (`tot-nghiep`), Quà công sở (`cong-so`), Kỷ niệm (`ky-niem`), Tân gia (`tan-gia`), Quà tặng mẹ (`tang-me`) — gắn sẵn cho 3 sản phẩm mẫu.
- **Gói trả góp tham khảo (3 kỳ hạn):** 3 tháng (lãi 0%, phí 0%), 6 tháng (lãi 0%, phí 1.5%), 12 tháng (lãi 12%/năm, phí 0%).
- **Sản phẩm túi xách (15 sản phẩm):** Đầy đủ đơn giá, tồn kho (6 – 18 sản phẩm), mô tả, huy hiệu (`'Sale Off'`, `'Best Seller'`, `'New Arrival'`), gắn khuyến mãi; trong đó 3 sản phẩm mẫu được điền sẵn thông số kỹ thuật (`ChatLieu`, `MauSac`, kích thước, trọng lượng) và mẫu *Túi đeo vai nữ CHARLES & KEITH* được đặt giá `3.500.000 VNĐ` để minh họa tính năng trả góp.
- **Bộ sưu tập ảnh (45 hình ảnh):** Mỗi sản phẩm có 3 góc ảnh (`tui1_1.png` đến `tui15_3.png`) lưu tại `wwwroot/HinhAnh`.
- **Đơn hàng & Đánh giá demo (3 đơn hàng hoàn tất, 6 đánh giá):** Tạo sẵn đơn hàng hoàn tất (`ghiChu = 'SEED-DEMO-REVIEW'`) kèm 6 đánh giá từ 3 đến 5 sao của `thanhhoa`, `quanghuy`, `thimai` cho 2 mẫu túi `CHARLES & KEITH`.
