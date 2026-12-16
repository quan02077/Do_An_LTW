# Kiến trúc hệ thống

Khi khách đặt hàng, web nhận form, kiểm tra giá và tồn kho, rồi lưu đơn trong SQL Server. Phần dưới có [sơ đồ phân lớp](#phân-lớp-và-tiến-trình-yêu-cầu), [sơ đồ bảng dữ liệu](#mô-hình-dữ-liệu) và [luồng đặt hàng](#luồng-đặt-hàng-và-thanh-toán). Có thể xem các sơ đồ Mermaid ngay trên GitHub. Controller MVC và API không nhận `DbContext_TuiXach` qua constructor. Trang kho dùng [InventoryService](../DoAnLTW/DoAnLTW/Areas/Admin/Services/InventoryService.cs) để lọc lịch sử, xuất CSV và nhập hàng. Các API đọc sản phẩm, danh mục, thương hiệu và đơn hàng cá nhân dùng [ReadApiService](../DoAnLTW/DoAnLTW/Services/ReadApiService.cs).

Tài liệu liên quan khi chấm và thuyết trình: [lối chấm thử](GRADING_DEMO.md), [kịch bản thuyết trình](KICH_BAN_THUYET_TRINH.md), [minh bạch dùng AI](AI_USAGE.md).

## Phân lớp và tiến trình yêu cầu

```mermaid
flowchart LR
  B[Trình duyệt] --> M[Middleware HTTPS nén phản hồi WebP tệp tĩnh routing rate limit xác thực phân quyền]
  M --> C[Controllers MVC và Admin Area]
  C --> S[Services giỏ hàng đơn hàng danh mục khuyến mãi chat]
  S --> D[DbContext_TuiXach EF Core]
  D --> SQL[(SQL Server)]
  C --> V[Views và ViewComponents]
  B <--> H[SignalR SupportChatHub NotificationHub]
  H --> S
  BG[Dịch vụ nền: StartupWarmup, NgayLeSyncService, BannerImageSyncService, PendingPaymentExpiryService, OrderEmailQueue] --> S
```

Ứng dụng dùng MVC để dựng trang, API để trả JSON và SignalR để gửi chat hoặc thông báo. Các service làm việc với SQL Server qua EF Core. Hệ thống đăng ký **6 tác vụ nền (`IHostedService`)**: `PendingPaymentExpiryService`, `StartupWarmup`, `BannerImageSyncService`, `NgayLeSyncService`, `MaXacThucCleanupService` và `OrderEmailQueue`.

Khi chạy ở Development, ứng dụng áp dụng migration, nạp dữ liệu mẫu và mở Swagger (và đọc thêm `appsettings.Local.json` cục bộ nếu có qua `LocalSettingsConfiguration`). Các môi trường khác dùng trang lỗi chung và HSTS. Xác thực dùng Cookie Authentication (kiểm tra `PhienQuyen` và `vaiTro` mỗi request) và hỗ trợ thêm đăng nhập Google OAuth qua `ExternalLoginService` (`/Account/GoogleLogin`) khi cấu hình đủ `Authentication:Google:ClientId`/`ClientSecret`. Static files hỗ trợ cache, nén và WebP. Middleware bảo mật đầu pipeline gắn `X-Content-Type-Options: nosniff`, `X-Frame-Options: SAMEORIGIN`, `Referrer-Policy: strict-origin-when-cross-origin`, `Permissions-Policy: camera=(self), microphone=(), geolocation=(self)` cho `/Admin/ScanOrder` và `camera=(), microphone=(), geolocation=(self)` cho các route khác (chưa có CSP). Mã cấu hình và thứ tự các middleware nằm trong [Program.cs](../DoAnLTW/DoAnLTW/Program.cs).

## Mô hình dữ liệu

`DipTang` có `Slug` duy nhất và quan hệ nhiều nhiều với `TuiXach` qua bảng `TuiXachDipTang` (khóa ghép). Catalog lọc dịp bằng truy vấn SQL; Admin gắn dịp qua form sản phẩm, kiểm tra mã dịp tồn tại trước khi lưu. `DbInitializer` nạp các dịp mặc định và gắn mẫu `FEAT-DEMO` theo tên sản phẩm seed.

Nhãn sản phẩm F3: `ProductBadgeService` tổng hợp số lượng bán của đơn chưa hủy trong 30 ngày, lấy tối đa 5 mã bán chạy và cache 2 phút; `NgayTao` xác định nhãn Mới trong 14 ngày. Giảm giá lấy từ giá áp dụng, sắp hết từ tồn kho 1–3. Nhãn tay chỉ hiện VIP/Cao cấp. Thanh thông báo dùng `IOptions<StoreSettings>` trên layout người dùng.

Sáu thông số nằm trực tiếp trong `TuiXach`, nullable để giữ sản phẩm chưa có thông số; kích thước/trọng lượng phải dương khi có. Catalog đọc sản phẩm liên quan cùng loại hoặc dịp. Danh sách so sánh (tối đa 3 ID) và đã xem gần đây (tối đa 8 ID) lưu cookie HttpOnly, SameSite Lax, 30 ngày; mọi ID được tra lại từ CSDL trước khi hiển thị.


Tên dưới đây là tên entity trong `DbContext_TuiXach` (26 `DbSet`) cộng bảng nối `TuiXachDipTang` (không có `DbSet`, cấu hình bằng `UsingEntity`), tổng 27 bảng vật lý (182 cột). Hai chỗ tên khác nhau: entity `BannerAnh` ánh xạ bảng `BannerAnhCache` (khóa chuỗi `Hash`, vẽ dưới tên bảng) và entity `MaXacThuc` ánh xạ bảng `MaXacThucs`. Ngày lễ nằm trong bộ nhớ hoặc snapshot JSON ngoài `wwwroot`. `DanhGia` có chỉ mục duy nhất `(maKH, maTui)` và CHECK `soSao` từ 1 đến 5. Mô hình chia thành bốn sơ đồ nhỏ theo nhóm; thực thể xuất hiện ở nhiều nhóm chỉ để nối quan hệ. Chi tiết đầy đủ 27 bảng và 182 cột xem [Từ điển dữ liệu](DATA_DICTIONARY.md) và [Đặc tả chi tiết CSDL](Dac_Ta_Co_So_Du_Lieu_QL_TuiXach.md).

### Tài khoản, xác thực và chat hỗ trợ

```mermaid
erDiagram
  TaiKhoan ||--o| KhachHang : "maTK, 1-1"
  TaiKhoan ||--o{ MaXacThuc : "maTK"
  KhachHang ||--o| CuocTroChuyen : "maKH, 1-1"
  CuocTroChuyen ||--o{ TinNhan : "maCTC"
  TaiKhoan |o--o{ TinNhan : "maTKNhanVien"
  TaiKhoan {
    int maTK PK
    string tenDangNhap UK
    string vaiTro
    int PhienQuyen
  }
  KhachHang {
    int maKH PK
    int maTK FK
    string email UK
    bool isVip
  }
  MaXacThuc {
    int Id PK
    int maTK FK
    string Loai
    string MaBam
    datetime HetHan
  }
  CuocTroChuyen {
    int maCTC PK
    int maKH FK
  }
  TinNhan {
    long maTN PK
    int maCTC FK
    int maTKNhanVien FK
  }
  NhatKyEmail {
    long Id PK
    string Loai
    datetime Luc
  }
```

`NhatKyEmail` là bảng độc lập (không khóa ngoại). Token xác minh email và đặt lại mật khẩu nằm ở `MaXacThuc` (bảng `MaXacThucs`).

### Sản phẩm, danh mục, đánh giá

```mermaid
erDiagram
  ThuongHieu ||--o{ TuiXach : "maThuongHieu"
  LoaiTui ||--o{ TuiXach : "maLoai"
  KhuyenMai |o--o{ TuiXach : "maKM"
  TuiXach ||--o{ HinhAnhTui : "maTui"
  TuiXach ||--o{ TuiXachDipTang : "MaTui"
  DipTang ||--o{ TuiXachDipTang : "DipTangId"
  KhachHang ||--o{ DanhGia : "maKH"
  TuiXach ||--o{ DanhGia : "maTui"
  KhachHang ||--o{ YeuThich : "maKH"
  TuiXach ||--o{ YeuThich : "maTui"
  TuiXach {
    int maTui PK
    int maLoai FK
    int maThuongHieu FK
    int maKM FK
    int soLuong
    binary RowVersion
  }
  ThuongHieu {
    int maThuongHieu PK
    string tenThuongHieu UK
  }
  LoaiTui {
    int maLoai PK
    string tenLoai UK
  }
  KhuyenMai {
    int maKM PK
    string maGiamGia UK
  }
  DipTang {
    int Id PK
    string Slug UK
  }
  TuiXachDipTang {
    int MaTui PK
    int DipTangId PK
  }
  HinhAnhTui {
    int maHinhAnh PK
    int maTui FK
  }
  DanhGia {
    int maDG PK
    int maKH FK
    int maTui FK
    int soSao
  }
  YeuThich {
    int maKH PK
    int maTui PK
  }
```

`KhuyenMai` nối `TuiXach` bằng `maKM` có thể rỗng. `TuiXachDipTang` là bảng nối nhiều nhiều giữa `TuiXach` và `DipTang`, khóa ghép `(MaTui, DipTangId)`; `YeuThich` khóa ghép `(maKH, maTui)`.

### Giỏ hàng, đơn hàng, thanh toán

```mermaid
erDiagram
  KhachHang ||--o| GioHang : "maKH, 1-1"
  GioHang ||--o{ ChiTietGioHang : "maGioHang"
  TuiXach ||--o{ ChiTietGioHang : "maTui"
  KhachHang ||--o{ DonHang : "maKH"
  DonHang ||--o{ ChiTietDonHang : "maDH"
  TuiXach ||--o{ ChiTietDonHang : "maTui"
  DonHang ||--o{ DonHangLichSu : "MaDH"
  DonHang |o--o{ GiaoDichNganHang : "MaDH, SetNull"
  DonHang ||--o{ KhuyenMaiSuDung : "MaDH"
  KhachHang ||--o{ KhuyenMaiSuDung : "MaKH"
  KhuyenMai ||--o{ KhuyenMaiSuDung : "MaKM"
  GioHang {
    int maGioHang PK
    int maKH FK
  }
  ChiTietGioHang {
    int maGioHang PK
    int maTui PK
    int soLuong
  }
  DonHang {
    int maDH PK
    int maKH FK
    string trangThai
    string trangThaiThanhToan
    decimal tongTien
    decimal phiVanChuyen
  }
  ChiTietDonHang {
    int maDH PK
    int maTui PK
    int soLuong
  }
  DonHangLichSu {
    long Id PK
    int MaDH FK
    string Loai
    datetime TaoLuc
  }
  GiaoDichNganHang {
    int Id PK
    int MaDH FK
    string MaGiaoDich UK
  }
  KhuyenMaiSuDung {
    long Id PK
    int MaKH FK
    int MaKM FK
    int MaDH FK
  }
```

`DonHangLichSu.Id` là `long`; cột `Loai` là mốc của dòng thời gian (`OrderTimelineEvent`: Đặt hàng, Chờ thanh toán, Đã thanh toán, Hết hạn giữ hàng...). `GiaoDichNganHang.MaDH` có thể rỗng (giao dịch không khớp đơn). Chi tiết đơn dùng khóa ghép `(maDH, maTui)`.

### Kho và bảng độc lập

```mermaid
erDiagram
  TaiKhoan |o--o{ PhieuNhapKho : "NguoiThucHienId"
  PhieuNhapKho ||--o{ DongPhieuNhapKho : "PhieuNhapKhoId"
  TuiXach ||--o{ DongPhieuNhapKho : "MaTui"
  TuiXach ||--o{ LichSuTonKho : "MaTui, Cascade"
  DonHang |o--o{ LichSuTonKho : "MaDH"
  TaiKhoan |o--o{ LichSuTonKho : "NguoiThucHienId"
  PhieuNhapKho {
    long Id PK
    string MaYeuCau UK
    int NguoiThucHienId FK
  }
  DongPhieuNhapKho {
    long Id PK
    long PhieuNhapKhoId FK
    int MaTui FK
    int SoLuong
  }
  LichSuTonKho {
    long Id PK
    int MaTui FK
    int MaDH FK
    int NguoiThucHienId FK
  }
  GoiTraGop {
    int Id PK
    int SoThang UK
  }
  BannerAnhCache {
    string Hash PK
    string Khoa UK
  }
```

`GoiTraGop` và `BannerAnhCache` (entity `BannerAnh`) không có khóa ngoại. `Khoa` của banner có thể rỗng nên chỉ mục duy nhất có lọc `Khoa IS NOT NULL`.

## Luồng đặt hàng và thanh toán

Hệ thống kiểm tra giỏ và tồn kho trước khi ghi đơn. Khách chọn COD hoặc chuyển khoản. Khi một đơn đủ điều kiện bị hủy, hệ thống trả lại số hàng đã giữ.

Đặt hàng, báo chuyển khoản và xác nhận tiền của Quản trị viên:

```mermaid
sequenceDiagram
  actor K as Khách hàng
  participant O as OrdersController
  participant S as OrderService
  participant DB as SQL Server
  participant N as NotificationService
  participant Q as OrderEmailQueue
  actor A as Admin
  K->>O: POST Checkout (COD hoặc chuyển khoản)
  O->>S: CheckoutAsync
  S->>DB: Giao dịch Serializable: trừ tồn, ghi đơn, lịch sử, phí vận chuyển 0
  S->>N: Sau commit: newOrder tới nhóm admins
  S->>Q: Xếp email xác nhận
  alt Chuyển khoản VietQR
    O-->>K: Trang Payment, QR nội dung BASAU DHxx
    K->>O: POST ConfirmTransferred
    O->>S: ConfirmTransferredAsync (ChoXacNhan)
    S->>N: transferReported tới admins
    A->>DB: ConfirmPayment (DaThanhToan)
  end
```

COD không có bước QR; khi Admin/Nhân viên chuyển đơn COD sang Hoàn tất thì `trangThaiThanhToan` thành `DaThanhToan` (thu tiền khi giao). Việc khách bấm báo chuyển khoản không tự kiểm chứng giao dịch ngân hàng. Tiền về được xác nhận bởi webhook ngân hàng hoặc bởi **Quản trị viên** qua `AdminOrderController.ConfirmPayment` (`[Authorize(Roles = Roles.Admin)]`). Khách chỉ hủy được đơn Chờ duyệt và chưa báo thanh toán (`CancelAsync`).

Webhook ngân hàng và hết hạn giữ chỗ:

```mermaid
sequenceDiagram
  participant B as Ngân hàng
  participant W as PaymentWebhookApiController
  participant S as BankWebhookService
  participant DB as SQL Server
  participant N as NotificationService
  participant E as PendingPaymentExpiryService
  B->>W: POST api/payments/webhook (timestamp, chữ ký)
  W->>S: ProcessSignedAsync
  S->>S: Kiểm HMAC-SHA256 và timestamp trong ±5 phút
  S->>DB: Khóa theo MaGiaoDich, kiểm giao dịch đã có chưa
  S->>DB: Tách mã BASAU DHxx, đối chiếu số tiền, ghi GiaoDichNganHang
  S->>DB: Khớp thì UPDATE có điều kiện DaThanhToan, ghi lịch sử
  S->>N: Sau commit: orderStatusChanged tới khách
  E->>DB: Mỗi phút quét đơn chuyển khoản quá hạn giữ chỗ
  E->>DB: Hủy đơn, hoàn kho, ghi lịch sử Hết hạn giữ hàng
  E->>N: Sau commit: orderStatusChanged tới khách
```

Giao dịch trùng `MaGiaoDich` được ghi nhận một lần (idempotent). Không khớp đơn, sai số tiền, đơn đã hủy hoặc đã thanh toán thì chỉ ghi giao dịch với trạng thái cần xử lý tay hoặc cần hoàn tiền. Thời gian giữ chỗ mặc định 30 phút (`Orders:BankTransferHoldMinutes`).

## Trạng thái đơn hàng

```mermaid
stateDiagram-v2
  state "Chờ duyệt" as ChoDuyet
  state "Đang giao" as DangGiao
  state "Hoàn tất" as HoanTat
  state "Đã hủy" as DaHuy
  [*] --> ChoDuyet : Đặt hàng
  ChoDuyet --> DangGiao : Admin cập nhật
  ChoDuyet --> DaHuy : Khách, Admin hoặc quá hạn giữ chỗ
  DangGiao --> HoanTat : Admin cập nhật
  DangGiao --> DaHuy : Admin cập nhật
  HoanTat --> [*]
  DaHuy --> [*]
```

Các chuyển trạng thái hợp lệ do `OrderStatus.CanTransition` quy định; Hoàn tất và Đã hủy là trạng thái kết thúc. Thanh toán là trường riêng `trangThaiThanhToan`: `ChuaThanhToan`, rồi `ChoXacNhan` khi khách báo đã chuyển khoản, rồi `DaThanhToan` khi webhook hoặc Quản trị viên xác nhận (COD thành `DaThanhToan` lúc Hoàn tất). Webhook chỉ tự xác nhận đơn đang Chờ duyệt.

## Lịch sử đơn hàng

```mermaid
sequenceDiagram
  actor K as Khách hàng
  participant O as OrdersController
  participant S as OrderService
  participant DB as SQL Server
  participant A as AdminOrderService
  actor AD as Admin
  K->>O: POST Checkout
  O->>S: CheckoutAsync
  S->>DB: Ghi đơn và DonHangLichSu: Đặt hàng, Chờ thanh toán
  K->>O: GET /Orders/History
  O->>S: GetHistoryAsync
  S->>DB: Đọc đơn kèm LichSu theo TaoLuc
  O-->>K: Thẻ đơn với dòng thời gian
  AD->>A: UpdateStatusAsync (trạng thái mới)
  A->>DB: Cập nhật trạng thái, thêm DonHangLichSu cùng giao dịch
  K->>O: GET /Orders/History
  O-->>K: Dòng thời gian có mốc mới
```

Mỗi mốc là một dòng `DonHangLichSu` (`Loai`, `GhiChu`, `NguonThucHien`, `TaoLuc`) do `OrderTimeline.Add` ghi cùng giao dịch với thay đổi trạng thái hoặc thanh toán, nên không có mốc của giao dịch đã rollback. Trang `/OrderTracking` công khai đã bỏ và chỉ chuyển hướng tới `/Orders/History`.

## Luồng thông báo SignalR

```mermaid
sequenceDiagram
  participant S as Service nghiệp vụ
  participant DB as SQL Server
  participant N as NotificationService
  participant H as NotificationHub
  actor AD as Nhân viên trong nhóm admins
  actor K as Khách trong nhóm customer-maKH
  S->>DB: Commit giao dịch đơn hàng
  alt Khách đặt, báo chuyển khoản hoặc hủy đơn
    S->>N: NotifyOrderCreated, TransferReported, CancelledByCustomer
    N->>H: Group admins
    H-->>AD: newOrder, transferReported, orderCancelled
  else Admin đổi trạng thái, webhook khớp hoặc quá hạn
    S->>N: NotifyOrderStatusChanged
    N->>H: Group customer-maKH
    H-->>K: orderStatusChanged
  end
```

Thông báo chỉ gửi sau khi giao dịch đã commit; lỗi gửi được `SendSafeAsync` ghi log và không làm hỏng nghiệp vụ. `NotificationHub` yêu cầu đăng nhập và đưa kết nối của nhân viên vào nhóm `admins`, kết nối của khách vào nhóm `customer-{maKH}`.

## Luồng banner và ngày lễ

Trang chủ ưu tiên chương trình khuyến mãi phù hợp. Lịch ngày lễ và ảnh đã lưu phục vụ các dịp còn lại.

```mermaid
flowchart LR
  N[NgayLeSyncService] --> NC[(IMemoryCache)]
  SNAP[Snapshot JSON 2026–2030] --> VH[VietnamHolidayService]
  NC --> VH
  CH[CommercialHolidays] --> PB[PromotionBannerService]
  VH --> PB
  KM[(KhuyenMai)] --> PB
  BI[BannerImageSyncService và BannerImageService] --> BA[(BannerAnhCache)]
  PB --> API[PromotionBannerApiController]
  BA --> IMG[BannerImagesController]
  API --> UI[Trang chủ]
  IMG --> UI
```

## Luồng hỗ trợ

```mermaid
sequenceDiagram
  actor K as Khách
  participant API as SupportChatApiController
  participant H as SupportChatHub
  participant S as SupportChatService
  actor NV as Nhân viên
  K->>API: GET me
  API->>S: Lấy lịch sử
  K->>H: SendToStaff
  H->>S: Lưu tin
  H-->>NV: Tin mới qua SignalR
  NV->>H: SendToCustomer
  H->>S: Lưu tin
  H-->>K: Tin mới qua SignalR
```

Chatbot ở `POST /api/chat` (xem mục Chatbot nghiệp vụ): `ChatbotService` điều phối guard, router nghiệp vụ, tìm sản phẩm qua `ChatProductSearch`, rồi thử Groq và OpenRouter khi có cấu hình, có phương án gợi ý từ CSDL khi không có LLM.

## Chatbot nghiệp vụ

```mermaid
flowchart TD
    A[POST api/chat] --> B[Chặn injection và câu ngoài phạm vi]
    B --> C{Router ý định xác định}
    C -->|Nghiệp vụ| D[Handler đọc CSDL theo khách đăng nhập]
    D --> E[Mẫu câu cố định]
    C -->|Tư vấn túi| F[ChatProductSearch]
    F --> G{Có bằng chứng liên quan túi}
    G -->|Không| H[Trả lời guard]
    G -->|Có| M[Chỉ lấy tiêu chí do code sinh và dữ liệu sản phẩm]
    M --> I[LLM]
    I --> J{Kiểm tra đầu ra và bám dữ liệu}
    J -->|Hợp lệ| K[Trả lời tư vấn]
    J -->|Code hoặc URL ngoài| L[Fallback từ CSDL]
```

| Ý định (`ChatBusinessRouter`) | Nguồn dữ liệu | Quyền |
| --- | --- | --- |
| `order_detail`, `my_orders`, `cancel_order`, `ask_order_code` | Đơn hàng lọc theo mã khách trong phiên (`order_detail` đơn Hoàn tất kèm hạn bảo hành qua `ShopInfo.WarrantyUntil`) | Khách đăng nhập, chỉ đơn của mình |
| `cart` | Hướng dẫn cố định kèm liên kết `/Cart` (không đọc CSDL giỏ) | Khách đăng nhập |
| `catalog_types` | `LoaiTuis` đang có sản phẩm (nhắc Clutch khi có trong dữ liệu) | Khách đăng nhập |
| `promotions`, `discount_code` | Khuyến mãi đang hiệu lực, luật mã từ `OrderService` | Khách đăng nhập |
| `vip` | Cờ VIP qua `OrderService.IsVipAsync` | Khách đăng nhập |
| `warranty` | Chính sách chung từ `StoreSettings.WarrantyMonths` và `Hotline` (kèm liên kết `/Warranty`, `/Orders/History`) | Khách đăng nhập |
| `installment` | `GoiTraGops` đang kích hoạt và ngưỡng `InstallmentService.MinPrice` (3.000.000 đ) | Khách đăng nhập |
| `bag_finder` | Hướng dẫn cố định kèm liên kết `/Catalog/Quiz` | Khách đăng nhập |
| `payment`, `shipping`, `returns`, `contact` | Hằng số hệ thống (`ShopInfo`, `PendingPayment`) và `StoreSettings` | Khách đăng nhập |
| `staff` | Trả lời cố định với `offerStaff = true` để chuyển chat nhân viên | Khách đăng nhập |
| `custom_design`, `trade_in` | Câu từ chối cố định trung thực (hai tính năng đã bị gỡ) | Khách đăng nhập |

Bot nghiệp vụ chỉ đọc; không gửi dữ liệu đơn cho nhà cung cấp AI. `POST /api/chat/handoff` làm sạch tối đa sáu lượt và lưu một tin vào cuộc hỗ trợ của khách.

| Thành phần (`Services/Chatbot/`) | Vai trò |
| --- | --- |
| `ChatScopeGuard` | Chặn tiêm lệnh, yêu cầu viết code và chủ đề ngoài phạm vi; chuẩn hóa Unicode trước khi so khớp |
| `ChatShopVocabulary` | Từ vựng cửa hàng (loại túi, ví, bóp, cặp, giỏ xách...) làm bằng chứng mua sắm, tránh chặn nhầm từ nhập nhằng |
| `ChatBusinessRouter` | Nhận diện ý định nghiệp vụ bằng quy tắc xác định, không dùng LLM |
| `ChatBusinessService` | Handler đọc CSDL theo mã khách trong phiên, trả mẫu câu cố định kèm liên kết và gợi ý |
| `ChatHandoffService` | Lưu tóm tắt hội thoại thành tin nhắn cho nhân viên, chặn trùng trong 60 giây |
| `ChatProductSearch`, `ChatModelChain` | Tìm sản phẩm theo tiêu chí do code sinh; chuỗi Groq → OpenRouter |

Phản hồi `/api/chat` có `source` (`llm`, `fallback`, `guard`, `business`), `intent`, `links`, `suggestions`, `offerStaff`; xem [API.md](API.md).

LLM chỉ nhận tiêu chí sản phẩm do `ChatProductSearch` phân tích và dữ liệu sản phẩm giới hạn từ CSDL. Câu hỏi tự do và `history` từ trình duyệt không được đưa vào message gửi nhà cung cấp AI; câu hỗn hợp chỉ phục vụ phần túi và có lời nhắc cố định từ server. Thiết kế này giữ ranh giới ngay cả khi câu khách dùng ngôn ngữ hoặc cách viết chưa có trong bộ từ khóa chặn.

## Lưu đệm API bên ngoài và vận hành ngoại tuyến

```mermaid
flowchart LR
  UI[Trình duyệt, chỉ gọi cùng origin] --> QR[Orders PaymentQr: VietQrService]
  UI --> Geo[api geo tile và reverse: GeoProxyService]
  UI --> Chat[api chat: ChatbotService]
  QR --> Cache[ApiCacheService]
  Geo --> Cache
  Chat --> Cache
  Cache --> RAM[(Bộ nhớ trong tiến trình, tối đa 128 MB)]
  Geo -.->|chưa có| OSM[OSM Tile và Nominatim]
  Chat -.->|chưa có| LLM[Groq hoặc OpenRouter]
  UI --> Static[wwwroot lib và font cục bộ]
```

| Dịch vụ / API bên ngoài | Nơi lưu | Chính sách hết hạn & dung lượng | Hành vi khi mất mạng / lỗi API |
| --- | --- | --- | --- |
| **Tallyfy** (Lịch ngày lễ VN) | `IMemoryCache` sau đồng bộ, rồi snapshot `Data/Fallback/ngay-le-2026-2030.json` | Đồng bộ nền hằng ngày năm hiện tại và kế tiếp, thử lại khi lỗi | Giữ dữ liệu bộ nhớ cũ; nếu chưa có thì dùng snapshot và `CommercialHolidays`; không gọi mạng khi mở trang |
| **Pixabay** (Ảnh banner lễ) | Bảng `BannerAnhCache` (29 ảnh seed sẵn `Khoa` + cache theo `Hash`) + đĩa cục bộ | Vĩnh viễn trong DB; chỉ gọi Pixabay khi thiếu và có API key; `BannerImagesController` trả kèm ETag | Phục vụ ảnh seed/đã lưu từ DB; nếu thiếu dùng ảnh `mac-dinh` hoặc `/images/holiday-banner-fallback.png` |
| **VietQR** (QR chuyển khoản) | Tự sinh EMVCo NAPAS 247 (CRC16-CCITT) ở server bằng `QRCoder`, lưu PNG trong bộ nhớ | TTL 7 ngày, khóa gồm `maDH` + hash(BIN, STK, số tiền, nội dung), quota nguồn 16 MB; `Cache-Control: private` | **Hoàn toàn offline** (không gọi `img.vietqr.io`); lỗi render thì hiện fallback hướng dẫn chuyển khoản thủ công |
| **OpenStreetMap Tile** (Ảnh nền bản đồ) | Proxy tải theo nhu cầu `/api/geo/tile/{z}/{x}/{y}.png` → bộ nhớ (`osm-tile`) | TTL 14 ngày, mỗi mục ≤ 512 KB, tổng nguồn ≤ 64 MB (LRU), rate limit 120 req/phút, `Cache-Control: public, max-age=86400` + ETag | Phục vụ tile đã lưu (kể cả bản stale trong 7 ngày); tile chưa lưu trả `204 No Content` |
| **Nominatim Reverse** (Tọa độ → địa chỉ) | Proxy `/api/geo/reverse` (`[Authorize]`, làm tròn 4 chữ số thập phân) → bộ nhớ (`nominatim`) | TTL 30 ngày, tổng nguồn ≤ 16 MB, cổng toàn cục ≤ 1 req/giây (`NominatimRateGate`), rate limit 20 req/phút/người dùng | Trả bản đã lưu (kể cả stale trong 7 ngày) nếu có; chưa có trả `503` kèm thông báo nhập địa chỉ tay |
| **LLM (Groq / OpenRouter)** (Tư vấn túi) | Lưu câu tư vấn đã làm sạch & kiểm bám dữ liệu trong bộ nhớ (`llm`) theo hash(tiêu chí cấu trúc + `MaTui`/giá/tồn kho) | TTL 20 phút, tổng nguồn ≤ 8 MB; tự vô hiệu khi giá/tồn kho/danh sách sản phẩm thay đổi; **không lưu văn bản tự do hay PII** | Chế độ offline dùng `Fallback` gợi ý trực tiếp từ CSDL |
| **Thư viện & phông giao diện** (Bootstrap 5.3.3, Icons 1.11.3, SweetAlert2 11.14.5, model-viewer 3.5.0, Leaflet, SignalR, Josefin Sans, Oswald, Inter) | Tệp tĩnh cục bộ trong `wwwroot/lib/` và `wwwroot/font/` (có `asp-append-version="true"`); **ngoại lệ duy nhất:** `/Admin/ScanOrder` nạp `html5-qrcode@2.3.8` từ `unpkg.com` kèm SRI | Cache trình duyệt 1 năm khi có `?v=`, 30 ngày cho `/lib` | Các trang khách và quản trị chung chạy **hoàn toàn offline** (0 request ngoài origin); trên `/Admin/ScanOrder`, nhập tay mã đơn vẫn hoạt động khi mất mạng |
| **SMTP Email** (Xác nhận đơn / đặt lại mật khẩu) | Không lưu cache (là tác vụ gửi đi); xếp hàng bất đồng bộ qua `OrderEmailQueue` (`System.Threading.Channels`) | Gửi nền không chặn thao tác đặt hàng | Lỗi mạng được ghi log trong `OrderEmailQueue`, không làm lỗi luồng đặt hàng |

- **Đặt lại mật khẩu & thu hồi quyền tức thì:** Token đặt lại mật khẩu lưu vào bảng `MaXacThucs` trên SQL Server chỉ dưới dạng băm SHA-256 (`MaBam`, không lưu token thô) và tiêu thụ nguyên tử một lần bằng `UPDATE ... WHERE DaDungLuc IS NULL AND HetHan > @now` kiểm tra đúng 1 dòng ảnh hưởng (`AccountService`), dọn định kỳ trong vòng lặp mặc định mỗi **1 giờ** (`Auth:VerificationCleanupHours`) của `MaXacThucCleanupService`. Cột `TaiKhoan.PhienQuyen` (mặc định `1`) tăng lên mỗi khi đổi vai trò (`RoleManagementService`), đổi mật khẩu hoặc đặt lại mật khẩu; cookie auth lưu claim `phien_quyen` và `OnValidatePrincipal` đối chiếu trực tiếp với DB ở mỗi HTTP request để từ chối/đăng xuất ngay cookie lỗi thời, đồng thời `SupportChatHub` kiểm tra lại quyền và `PhienQuyen` khi nhân viên gửi tin trên kết nối WebSocket đang mở (lưu ý: kết nối SignalR đã mở sẵn chưa tự bị ngắt chủ động khỏi nhóm `"admins"`/`"support-staff"` ngay lúc admin bấm gỡ quyền cho tới khi nhân viên tải lại trang hoặc gửi tin). `AccountService.UpdateProfileAsync` chạy trong `ConcurrencyGuard.RunSerializableAsync` + `LockAccountAsync(maTK)` để tránh trùng `KhachHang` hoặc ghi đè `ngaySinh` khi 2 request gửi song song.

## Triển khai sau reverse proxy (rate limit theo IP)

> Hướng dẫn triển khai đầy đủ (DB, biến môi trường, quyền thư mục, checklist): [DEPLOY.md](DEPLOY.md).

Rate limit các đường công khai (đăng nhập, đăng ký, quên mật khẩu, tra cứu bảo hành...) phân vùng theo `RemoteIpAddress`. Sau Nginx/IIS/Cloudflare, mọi người dùng sẽ chung một IP của proxy nếu không bật chuyển tiếp header. Mặc định **tắt** để client không giả `X-Forwarded-For` đổi IP né giới hạn. Bật bằng cấu hình (biến môi trường dạng `ForwardedHeaders__Enabled=true`):

```json
"ForwardedHeaders": { "Enabled": true, "KnownProxies": ["10.0.0.5"] }
```

Chỉ header `X-Forwarded-For` đến từ IP trong `KnownProxies` mới được tin (`ForwardLimit = 1`); bật mà không có IP hợp lệ thì vẫn bỏ qua header và ghi cảnh báo khi khởi động. `X-Forwarded-Proto` **không** được tin mặc định; chỉ khi proxy luôn ghi đè header này mới đặt `"TrustProto": true` (biến môi trường `ForwardedHeaders__TrustProto=true`). Mã: `Infrastructure/ForwardedHeadersSetup.cs`.

## Thành phần giao diện

| Loại | Vị trí và cách dùng |
| --- | --- |
| Layout khách | `Views/Shared/_Layout_user.cshtml` |
| Layout quản trị | `Areas/Admin/Views/Shared/_Layout_admin.cshtml` |
| ViewComponent | `CartSummary`, `VipBadge`, `Menu`, `FlashSaleBanner` trong `ViewComponents/`; view ở `Views/Shared/Components/<Tên>/Default.cshtml` |
| Partial | `_Header`, `_Footer`, `_OrderCard`, `_ProductTags`, `_Pager` (phân trang dùng chung), `_ValidationScriptsPartial` trong `Views/Shared/` |

## Quyết định trong mã

`WebpNegotiationMiddleware` chọn ảnh WebP theo yêu cầu trình duyệt; `CachedHomeRender` chỉ cache view model trang chủ cho GET ẩn danh không cookie, TTL mặc định 45 giây và chặn tối đa 60 giây; `StartupWarmup` gọi trang chủ sau khi server sẵn sàng nếu kết nối DB được. Email đơn hàng đi qua `OrderEmailQueue` nền. Chi tiết tối ưu tại [PERFORMANCE.md](PERFORMANCE.md).

## Đánh giá và yêu thích

`DanhGia` liên kết `KhachHang` và `TuiXach`, khóa `maDG`, chỉ mục duy nhất `(maKH, maTui)` và chỉ mục `maTui`. `YeuThich` liên kết cùng hai bảng, khóa chính ghép `(maKH, maTui)`. `ReviewService` kiểm tra lịch sử đơn Hoàn tất; `WishlistService` luôn lọc theo mã khách do `ICurrentCustomerService` xác định. Migration `AddReviewsAndWishlist` chỉ tạo hai bảng mới. DbInitializer nạp ba đơn Hoàn tất đã thanh toán và sáu đánh giá mẫu một lần, nhận diện bằng ghi chú `SEED-DEMO-REVIEW`; đơn demo không làm thay đổi tồn kho.

## Thống kê và phân trang quản trị

`AdminStatsService` đọc đơn hàng, chi tiết và sản phẩm bằng `AsNoTracking`, rồi tổng hợp doanh thu của đơn hoàn tất và đã xác nhận thanh toán chuyển khoản. `HomeController` kế thừa `AdminBaseController`, bảo vệ dashboard và CSV cho Admin/Staff. CSV thêm dấu nháy đơn vào ô bắt đầu bằng ký tự công thức.

Catalog dùng `CountAsync` rồi `Skip/Take` sau thứ tự ổn định (`maTui` làm khóa phụ). Đơn hàng và sản phẩm quản trị cũng phân trang ở DB. `_Pager` dùng chung cho ba màn hình.

## Chiến lược xử lý đồng thời

Nguyên tắc: **hai bên cùng "nhận" một đối tượng thì chỉ một bên thắng**, bên thua nhận thông báo tiếng Việt thân thiện (không lỗi 500) và không mất dữ liệu đang nhập. Cơ chế dùng chung nằm ở `Services/ConcurrencyGuard.cs`:

- `RunSerializableAsync`: chạy nghiệp vụ trong giao dịch `Serializable`; nếu thua cuộc đua (SqlException 1205 deadlock, 1222 timeout khóa, 3960/3961 xung đột snapshot, `DbUpdateConcurrencyException`, kể cả khi bọc trong `DbUpdateException`) thì rollback hoàn toàn, xóa `ChangeTracker`, chờ 20–80 ms ngẫu nhiên rồi thử lại, tối đa 3 lần; hết lượt ném `InvalidOperationException` thông báo thân thiện. Thông báo SignalR và email chỉ gửi **sau** khi hàm này trả về (sau commit), nên không bao giờ gửi cho giao dịch đã rollback.
- Khóa ứng dụng theo giao dịch (`sp_getapplock`, tự nhả khi commit/rollback, hiệu lực giữa nhiều instance): theo khách (`customer:{id}`), theo đơn (`order:{id}`), theo tài khoản (`account:{id}`). Ai giữ khóa trước là bên "nhận" đối tượng; bên sau chờ rồi **đọc lại trạng thái** và thấy đối tượng đã đổi. Đây là dạng nhận việc nguyên tử tương đương `UPDATE ... WHERE trạng_thái_cũ`.
- Khóa ghi dòng sản phẩm theo thứ tự `maTui` tăng dần (`LockProductsAsync`: `UPDATE ... SET soLuong = soLuong WHERE maTui IN (...)`) trước khi đọc tồn kho, để hai giao dịch xếp hàng thay vì cùng giữ khóa đọc rồi cùng xin nâng khóa (deadlock chuyển đổi) và để đơn nhiều sản phẩm theo thứ tự ngược nhau không deadlock.
- Lưới an toàn ở CSDL: `CHECK soLuong >= 0`, chỉ số duy nhất (tên đăng nhập, email, tên loại/thương hiệu, mã giảm giá, khóa đặt hàng, `GioHang.maKH`, `CuocTroChuyen.maKH`, đánh giá theo (khách, túi), `BannerAnhCache.Khoa`), khóa ngoại `Restrict` cho chi tiết đơn và loại/thương hiệu, `rowversion` cho `TuiXach`. Service bắt vi phạm (SqlException 2601/2627/547) và đổi thành kết quả thân thiện.
- Không giữ hàng trong giỏ (chỉ cảnh báo tồn tại thời điểm xem); tồn kho chỉ bị trừ ở bước đặt hàng, đọc từ CSDL chứ không từ cache. Chỉ đơn **chuyển khoản chưa báo** giữ hàng có hạn (mặc định 30 phút, cấu hình `Orders:BankTransferHoldMinutes`, biến môi trường `Orders__BankTransferHoldMinutes`, 0 = tắt), sau đó `PendingPaymentExpiryService` tự hủy và hoàn kho.

### Khi hai người cùng sửa hoặc đặt hàng

Các test SQL Server thật nằm trong `DoAnLTW.Tests/Services/*SqlServerTests.cs`, mỗi kịch bản lặp 10–20 vòng với hàng rào đồng bộ (`SqlServerRaceDb.RaceAsync`).

| # | Kịch bản đua | Các bên tranh | Cơ chế | Test chứng minh |
|---|---|---|---|---|
| 1 | Hai khách mua món cuối | Checkout × Checkout | khóa khách + khóa dòng sản phẩm theo thứ tự + Serializable + thử lại; người thua nhận "đã hết/còn N, kiểm tra lại giỏ hàng", giỏ giữ nguyên | `OrderRaceSqlServerTests.TwoCustomersBuyLastItem...` |
| 2 | 10 khách, kho 3 | Checkout × 10 | như trên | `...TenCustomersBuyThreeItems...` (3 thành công, 7 hết hàng, kho 0) |
| 3 | Bấm đúp, hai tab cùng giỏ | Checkout × Checkout (cùng khách) | khóa khách; thêm khóa đặt hàng một lần (`KhoaDatHang`, chỉ số duy nhất) trả lại đơn đã tạo, không thông báo hai lần | `...DoubleClick_SameCart...`, `ClassicConcurrency...SameCheckoutKeySubmittedTwiceInParallel...` |
| 4 | Mã dùng một lần (SINHNHAT, mã chiến dịch) hai tab | Checkout × Checkout | kiểm tra mã trong cùng giao dịch Serializable, sau khóa khách | `...OneTimeCodes_TwoTabsSameCustomer...` |
| 5 | Khách hủy × Admin hủy | CancelAsync × UpdateStatusAsync | khóa đơn + kiểm tra lại trạng thái; hoàn kho đúng một lần; một thông báo | `...CustomerCancelAndAdminCancel...` |
| 6 | Khách báo chuyển khoản × khách hủy | ConfirmTransferred × Cancel | khóa đơn; hoặc Đã hủy (kho hoàn) hoặc ChoXacNhan (kho giữ) | `...TransferReportVersusCustomerCancel...` |
| 7 | Quá hạn tự hủy × (2 lượt quét, khách hủy, báo chuyển khoản, Admin xác nhận tiền, Admin hủy) | `ExpireUnpaidTransferOrdersAsync` × các bên | khóa đơn, kiểm tra lại trạng thái trong giao dịch mỗi đơn, idempotent | `ExpiryRaceSqlServerTests` (5 ca) và `PendingPaymentExpiryTests` |
| 8 | Admin sửa sản phẩm × đơn vừa trừ kho | ProductService.UpdateAsync × Checkout | `rowversion` mang theo trong form; lệch thì từ chối "Sản phẩm vừa được thay đổi bởi người khác..." | `ClassicConcurrencySqlServerTests.AdminSavesStaleForm...`, `AdminSaveRacingCheckout...`, `AdminEditsNameAndPrice...` |
| 9 | Giá/khuyến mãi/VIP đổi giữa lúc xem và bấm Đặt | Admin × Checkout | form gửi kèm tổng tạm tính và cờ VIP đã thấy (chỉ để so sánh); lệch thì không đặt, hiện lại trang với số mới (`PriceChangedException`) | `...PriceChangesBetweenCheckoutPageAndSubmit...`, `...VipRemovedBetweenPageAndSubmit...`, `...PriceUpdateRacingCheckout...` |
| 10 | Thêm cùng sản phẩm vào giỏ song song; tạo giỏ lần đầu; sản phẩm bị xóa lúc thêm | CartService × CartService | khóa khách + Serializable; chỉ số duy nhất `GioHang.maKH` (bắt trùng, dùng giỏ có sẵn); FK → "không tìm thấy" | `DataIntegrityRaceSqlServerTests.Cart_*` |
| 11 | Đăng ký trùng tên đăng nhập/email | AccountService × AccountService | chỉ số duy nhất (không phân biệt hoa thường) + bắt 2601/2627 | `...Phantom_TwoRegistrations...` |
| 12 | Thêm trùng tên loại/thương hiệu; xóa loại/thương hiệu × thêm sản phẩm | CategoryService, ProductService | chỉ số duy nhất; xóa nằm trong giao dịch Serializable (khóa khoảng); FK `Restrict` thay vì xóa dây chuyền | `...CategoryAndBrand_SameName...`, `...AdminDeletesCategory_RacingProductAdd...` |
| 13 | Xóa sản phẩm × khách vừa đặt | ProductService.DeleteAsync × Checkout | kiểm tra + xóa trong Serializable, cùng khóa dòng sản phẩm; FK `Restrict` cho chi tiết đơn (trước đây xóa dây chuyền mất dòng đơn) | `...AdminDeletesProduct_RacingCheckout...` |
| 14 | Hai Admin tạo cùng mã giảm giá; gán sản phẩm × xóa khuyến mãi | PromotionService | chỉ số duy nhất lọc có sẵn + bắt vi phạm → "Mã giảm giá đã tồn tại" / "vừa được thay đổi, tải lại" | `...Promotion_SameDiscountCode...` |
| 15 | Tin nhắn đầu tiên song song của một khách | SupportChatService | chỉ số duy nhất `CuocTroChuyen.maKH`, bắt trùng rồi dùng cuộc có sẵn; bộ đếm chưa đọc tính bằng truy vấn nên không mất cập nhật | `...SupportChat_FirstMessagesInParallel...` |
| 16 | Hai Admin đổi quyền cùng tài khoản | RoleManagementService | khóa tài khoản + Serializable; người sau nhận "không ở trạng thái có thể đổi quyền" | `...RoleChange_TwoAdminsOnSameAccount...` |
| 17 | Dùng lại token đặt lại mật khẩu song song | AccountService.ResetPasswordWithTokenAsync | kiểm tra và xóa token trong cùng một khóa (nhận một lần) | `ResetTokenRaceTests` (50 vòng × 4 luồng) |

### Năm lỗi thường gặp khi ghi dữ liệu cùng lúc

| Lỗi | Luồng có thể dính | Cách xử lý | Test (SQL Server thật) |
|---|---|---|---|
| Lost update | trừ/cộng kho (Checkout, hủy, tự hủy, Admin hủy), Admin sửa sản phẩm, thêm giỏ cùng dòng | đọc dưới khóa ghi (khóa dòng + Serializable), `rowversion` cho form Admin, khóa khách cho giỏ; `CHECK soLuong >= 0` là lưới cuối | `LostUpdate_TwoBuyersOfDifferentQuantities...` (50−10−20=20), `AdminSavesStaleForm...`, `Cart_ParallelAdds...` |
| Dirty read | mọi luồng | không dùng `NOLOCK`/`READ UNCOMMITTED` (có test quét mã nguồn); CSDL do EF tạo có thể bật `READ_COMMITTED_SNAPSHOT=ON`, còn `QL_TuiXach` đang `OFF`, hệ thống vẫn đúng ở cả hai chế độ vì các luồng ghi nhạy cảm dùng `Serializable` và `UPDLOCK` | `DirtyRead_UncommittedStockChangeIsInvisible...`, `DirtyRead_NoNolockOrReadUncommittedAnywhere...` |
| Non-repeatable read | giá/tồn/khuyến mãi/VIP giữa trang Checkout và lúc đặt; tính tổng tiền | trong giao dịch đọc giỏ+sản phẩm đúng một lần dưới khóa ghi rồi dùng bản đọc đó để tính; so khớp giá đã thấy ở #9 | `PriceUpdateRacingCheckout...`, `PriceChangesBetweenCheckoutPageAndSubmit...` |
| Phantom | mã dùng một lần theo khách, đăng ký trùng, tên loại/thương hiệu, tạo giỏ/cuộc chat lần đầu | Serializable (khóa khoảng) cho mã dùng một lần; chỉ số duy nhất ở CSDL cho các luồng còn lại | `OneTimeCodes_TwoTabs...`, `Phantom_TwoRegistrations...`, `CategoryAndBrand_SameName...` |
| Deadlock | đơn nhiều sản phẩm thứ tự ngược; hủy×đặt cùng sản phẩm | khóa dòng theo `maTui` tăng dần, khóa ứng dụng theo đơn/khách, thử lại ≤3 lần với jitter 20–80 ms, hết lượt báo thân thiện | `Deadlock_OppositeProductOrder...` (A mua [1,2], B mua [2,1], tồn kho bảo toàn), `ConcurrencyGuardTests` (giả lập 1205) |
| Rollback toàn bộ | Checkout thiếu tồn/lỗi CSDL giữa chừng | một giao dịch: đơn, chi tiết, kho, giỏ, mã dùng đều rollback; thông báo/email chỉ sau commit | `InsufficientStockOnSecondLine_RollsBackEverything`, `DatabaseErrorMidTransaction_RollsBack...` |

Mức cô lập: các luồng ghi nghiệp vụ (đặt/hủy/báo chuyển khoản/Admin đổi trạng thái/xác nhận tiền/tự hủy quá hạn/giỏ/đổi quyền/xóa danh mục, xóa sản phẩm) dùng `Serializable` vì phải đúng tuyệt đối và đoạn găng ngắn; đọc hiển thị dùng mặc định `READ COMMITTED` với `AsNoTracking` vì chấp nhận số liệu cũ vài trăm mili giây.

### Kịch bản không áp dụng hoặc chỉ ghi nhận

- Giữ hàng trong giỏ: không làm (xem DECISIONS); giỏ chỉ cảnh báo "chỉ còn N".
- Giới hạn lượt mã giảm giá đã có ở PR #75. Checkout kiểm tra hạn mỗi khách và hạn tổng trong cùng giao dịch. Giới hạn tồn riêng cho một đợt Flash Sale nằm ngoài phạm vi hiện tại.
- Đánh giá đúng lúc đơn bị hủy: trạng thái `Hoàn tất` là trạng thái kết thúc (không thể hủy sau đó) và chỉ số duy nhất (khách, túi) chặn đánh giá trùng, nên không có tổ hợp vô lý.
- Điểm/tổng chi tiêu VIP: được tính khi cấp VIP bằng truy vấn tổng (không có bộ đếm lưu), cấp VIP nằm trong khóa tài khoản + Serializable nên không lost update.
- Gán nhân viên nhận cuộc chat: không có khái niệm "nhận cuộc", mọi nhân viên cùng thấy và trả lời; tin nhắn là INSERT độc lập nên không mất tin.
- Hồ sơ cá nhân hai tab: chấp nhận "ghi sau thắng" cho họ tên/SĐT/địa chỉ (người dùng tự sửa dữ liệu của chính mình, không có tiền/kho); email trùng được chặn bằng chỉ số duy nhất. Đổi mật khẩu song song: ghi sau thắng, cả hai đều cần mật khẩu cũ đúng.
- Cache hiển thị: trang chủ cho khách chưa đăng nhập cache tối đa 45 giây (`HomeCacheSeconds`) nên số "còn hàng"/giá có thể cũ tối đa 45 giây; Catalog/Detail/Checkout đọc CSDL trực tiếp (không cache) và Checkout luôn kiểm tồn/giá thật trong giao dịch. Trang thống kê Admin không có cache.
- Khi gỡ quyền, cookie cũ bị từ chối ở lần gửi yêu cầu HTTP tiếp theo. Thao tác chat của nhân viên kiểm tra lại quyền. Cần kiểm tra việc kết nối SignalR đã mở còn nhận thông báo sau khi thu hồi quyền.
- Dịch vụ nền nhiều instance: tự hủy quá hạn an toàn (khóa đơn ở CSDL); đồng bộ banner chặn trùng bằng chỉ số duy nhất trên `BannerAnhCache` và bắt lỗi ghi log (ngày lễ lưu trong `IMemoryCache` + snapshot JSON, không còn bảng SQL); hàng đợi email là `Channel` trong tiến trình, mỗi email chỉ do instance tạo ra gửi (không gửi trùng); token đặt lại mật khẩu lưu dạng băm SHA-256 trong bảng SQL Server `MaXacThucs` và tiêu thụ nguyên tử một lần nên an toàn giữa nhiều instance.
- Ảnh sản phẩm bị Admin đổi/xóa lúc trang đang hiển thị: 404 ảnh tạm thời, đã có `onerror` thay ảnh mặc định; không sửa thêm.

Tham khảo (chỉ ý tưởng, không sao chép mã): đồ án môn Hệ quản trị CSDL của nhóm (`Database-management-system`, `CSDL/QL_LinhKien_PC.sql`) minh họa 5 lỗi đồng thời cổ điển và giao tác bán hàng có rollback; các test `ClassicConcurrencySqlServerTests` chứng minh tương ứng trên web BaSau.
## Sổ kho

`DbContext_TuiXach.SaveChanges` ghi `LichSuTonKho` cùng lệnh lưu khi `TuiXach.soLuong` thay đổi. Migration `AddStockLedgerAndReceipts` ghi số dư đầu kỳ cho sản phẩm đang có. Phiếu nhập nhiều dòng dùng khóa ứng dụng theo mã yêu cầu, khóa sản phẩm theo thứ tự mã và chỉ số unique của mã yêu cầu để tránh nhập lặp.

```mermaid
erDiagram
  TuiXach ||--o{ LichSuTonKho : "MaTui"
  TuiXach ||--o{ DongPhieuNhapKho : "MaTui"
  PhieuNhapKho ||--o{ DongPhieuNhapKho : "PhieuNhapKhoId"
  DonHang |o--o{ LichSuTonKho : "MaDH"
```

## Bảo hành theo mã đơn

Tra cứu bảo hành bằng mã đơn và số điện thoại dùng lại `OrderTrackingService` (có chuẩn hóa SĐT qua `PhoneNumber.Normalize` cho tiền tố `+84`/`84`, khoảng trắng và ký tự phân tách). Chỉ đơn hàng `Hoàn tất` đủ điều kiện bảo hành; hạn bảo hành bằng ngày đặt hàng cộng số tháng trong `StoreSettings.WarrantyMonths`, thời gian còn lại hoặc đã hết hạn do `WarrantyDuration` tính qua `TimeProvider`/`VietnamTime`. Hệ thống không còn lưu bảng serial.

QR mã đơn: `OrderQrController` kiểm tra quyền rồi tạo PNG bằng QRCoder chứa URL bảo hành tuyệt đối (`/Warranty?maDon=DH…`, không chứa SĐT). `ScanOrderController` trong area Admin phân tích mã ở server, xác nhận đơn tồn tại và trả đường dẫn chi tiết; trang `/Admin/ScanOrder` đang nạp `html5-qrcode@2.3.8` từ `unpkg.com` kèm SRI. Header `Permissions-Policy` cho phép `camera=(self)` tại `/Admin/ScanOrder` và chặn camera trên các trang khác (`camera=()`); chức năng quét camera/tải ảnh QR chưa được kiểm chứng trên thiết bị thật; nhập tay mã đơn vẫn hoạt động bình thường kể cả khi không có camera hay mất mạng.

## Theo dõi đơn và vận chuyển

Vận chuyển bàn giao cho đơn vị bên thứ ba (ví dụ VNPost, Viettel Post); hệ thống chỉ ghi nhận trạng thái đơn, KHÔNG tích hợp API của hãng vận chuyển. Trang theo dõi đơn công khai (`OrderTrackingController`, view và rate-limit `order-tracking`) đã gỡ; `GET /OrderTracking` chỉ còn chuyển hướng tới `/Orders/History` để khách xem lại đơn sau khi đăng nhập. Tra cứu bảo hành công khai tại `/Warranty` giữ nguyên bằng mã đơn + SĐT vì chỉ hiện tên túi, số lượng, hạn và thời gian còn lại.

```mermaid
flowchart LR
  K[Khách] --> R[OrderTracking chuyển hướng]
  R --> H[Orders History]
  H --> T[Thẻ đơn và dòng thời gian DonHangLichSu]
```

```mermaid
flowchart LR
  W1[Mã đơn DHxx và SĐT tại Warranty] --> M[OrderTrackingService khớp đơn]
  W2[Warranty MyOrder id, khách đã đăng nhập] --> O[Đơn của chính khách]
  M --> C[Đơn Hoàn tất: tên túi, số lượng, ngày đặt]
  O --> C
  C --> E[WarrantyDuration: hạn và thời gian còn lại]
```

## Xác nhận thông tin nhận hàng

Một cột `DonHang.XacNhanThongTinLuc` (`datetime2`, NULL = chưa xác nhận) là khóa duy nhất; migration `AddReceiverInfoConfirmation` đặt mốc bằng `ngayDat` cho đơn cũ. `OrderService.ConfirmReceiverInfoAsync` chạy trong `ConcurrencyGuard.RunSerializableAsync` với `LockOrderAsync`, kiểm tra chủ đơn, trạng thái Chờ duyệt và khóa chưa đóng, validate ba trường tên, số điện thoại, địa chỉ bằng đúng quy tắc của checkout, ghi mốc và một dòng `OrderTimeline`. `AdminOrderService.UpdateStatusAsync` kiểm tra cùng khóa đơn: chuyển sang Đang giao hoặc Hoàn tất mà chưa có mốc thì bị từ chối, nên không thể có đơn đã duyệt mà chưa xác nhận. Giao diện chỉ phản ánh quy tắc này. Hạn chế đã biết: nếu khách không xác nhận thì đơn đứng yên ở Chờ duyệt; nhân viên liên hệ khách hoặc hủy đơn và hoàn tiền thủ công. Hệ thống không có hẹn giờ hay tự xác nhận, đây là lựa chọn có chủ đích.
