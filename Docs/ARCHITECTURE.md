# Kiến trúc hệ thống

Sơ đồ Mermaid render trên GitHub; nếu cần ảnh để nộp báo cáo thì xuất bằng mermaid.live.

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
  BG[StartupWarmup NgayLeSyncService BannerImageSyncService OrderEmailQueue] --> S
```

`Program.cs` chỉ bật ExceptionHandler và HSTS ngoài môi trường Development; Development chạy `DbInitializer` để áp migration và seed. Pipeline tiếp theo là HTTPS redirection, response compression, Swagger ở Development (hoặc khi bật `Swagger:Enabled`), StatusCodePages cho điều hướng HTML, WebP negotiation, static files, routing, rate limiter, authentication, authorization và route hub/MVC. API, hub và tệp tĩnh giữ phản hồi lỗi thô. Một middleware inline đặt đầu pipeline thêm header bảo mật vào mọi phản hồi (`X-Content-Type-Options: nosniff`, `X-Frame-Options: SAMEORIGIN`, `Referrer-Policy: strict-origin-when-cross-origin`, `Permissions-Policy` chỉ cho phép `geolocation=(self)`); chưa có `Content-Security-Policy`. Các service khác có `AccountService`, `CatalogService`, `ProductPricingService`, `PromotionBannerService`, `VietnamHolidayService`, `SupportChatService`, `ChatbotService`, `ReviewService`, `WishlistService`, `AdminStatsService`, `CurrentCustomerService`.

## Mô hình dữ liệu

`DipTang` có `Slug` duy nhất và quan hệ nhiều nhiều với `TuiXach` qua bảng `TuiXachDipTang` (khóa ghép). Catalog lọc dịp bằng truy vấn SQL; Admin gắn dịp qua form sản phẩm, kiểm tra mã dịp tồn tại trước khi lưu. `DbInitializer` nạp các dịp mặc định và gắn mẫu `FEAT-DEMO` theo tên sản phẩm seed.

Nhãn sản phẩm F3: `ProductBadgeService` tổng hợp số lượng bán của đơn chưa hủy trong 30 ngày, lấy tối đa 5 mã bán chạy và cache 2 phút; `NgayTao` xác định nhãn Mới trong 14 ngày. Giảm giá lấy từ giá áp dụng, sắp hết từ tồn kho 1–3. Nhãn tay chỉ hiện VIP/Cao cấp. Thanh thông báo dùng `IStoreSettingsService` trên layout người dùng.

`ThongSoTui` liên kết 1–1 với `TuiXach`, khóa chính cũng là mã túi; thông số kích thước/trọng lượng phải dương khi có. Catalog đọc sản phẩm liên quan cùng loại hoặc dịp. Danh sách so sánh (tối đa 3 ID) và đã xem gần đây (tối đa 8 ID) lưu cookie HttpOnly, SameSite Lax, 30 ngày; mọi ID được tra lại từ CSDL trước khi hiển thị.

Yêu cầu thiết kế F4 lưu `YeuCauThietKe` và tối đa ba `AnhThamKhaoThietKe`. Ảnh được kiểm tra magic bytes, đặt tên GUID và lưu trong `App_Data/DesignRequests` ngoài web root; endpoint ảnh kiểm quyền khách sở hữu hoặc vai BackOffice. Chuyển trạng thái bằng `ExecuteUpdateAsync` với điều kiện trạng thái cũ và mã khách (khi khách quyết định), mỗi lượt chỉ một cập nhật thành công. SignalR thông báo trạng thái cho nhóm khách và Admin sau khi ghi CSDL.

Tên dưới đây chủ yếu là tên entity trong `DbContext_TuiXach`; `NgayLe` và `BannerAnh` ánh xạ lần lượt sang bảng `NgayLeCache` và `BannerAnhCache`. Khóa ghép của hai bảng chi tiết và của `YeuThich` được cấu hình trong DbContext. `DanhGia` có chỉ mục duy nhất `(maKH, maTui)` (mỗi khách một đánh giá cho mỗi sản phẩm) và CHECK `soSao` từ 1 đến 5.

```mermaid
erDiagram
  TaiKhoan ||--o| KhachHang : maTK
  KhachHang ||--o| GioHang : maKH
  GioHang ||--o{ ChiTietGioHang : maGioHang
  TuiXach ||--o{ ChiTietGioHang : maTui
  KhachHang ||--o{ DonHang : maKH
  DonHang ||--o{ ChiTietDonHang : maDH
  TuiXach ||--o{ ChiTietDonHang : maTui
  TuiXach ||--o| ThongSoTui : MaTui
  TuiXach ||--o{ TuiXachDipTang : MaTui
  DipTang ||--o{ TuiXachDipTang : DipTangId
  KhachHang ||--o{ YeuCauThietKe : MaKH
  YeuCauThietKe ||--o{ AnhThamKhaoThietKe : YeuCauThietKeId
  DonHang ||--o{ GiaoDichNganHang : MaDH
  TaiKhoan ||--o{ NhatKyCauHinh : NguoiSuaId
  ThuongHieu ||--o{ TuiXach : maThuongHieu
  LoaiTui ||--o{ TuiXach : maLoai
  KhuyenMai |o--o{ TuiXach : maKM
  TuiXach ||--o{ HinhAnhTui : maTui
  KhachHang ||--o| CuocTroChuyen : maKH
  CuocTroChuyen ||--o{ TinNhan : maCTC
  TaiKhoan |o--o{ TinNhan : maTKNhanVien
  KhachHang ||--o{ DanhGia : maKH
  TuiXach ||--o{ DanhGia : maTui
  KhachHang ||--o{ YeuThich : maKH
  TuiXach ||--o{ YeuThich : maTui
  KhachHang ||--o{ KhuyenMaiSuDung : MaKH
  KhuyenMai ||--o{ KhuyenMaiSuDung : MaKM
  DonHang ||--o{ KhuyenMaiSuDung : MaDH
  KhachHang ||--o{ DiaChiGiaoHang : MaKH
  DonHang ||--o{ DonHangLichSu : MaDH
  TaiKhoan { int maTK PK int PhienQuyen }
  KhachHang { int maKH PK int maTK FK }
  GioHang { int maGioHang PK int maKH FK }
  ChiTietGioHang { int maGioHang PK int maTui PK }
  DonHang { int maDH PK int maKH FK }
  ChiTietDonHang { int maDH PK int maTui PK }
  TuiXach { int maTui PK }
  ThongSoTui { int MaTui PK string ChatLieu string MauSac decimal RongCm decimal CaoCm decimal SauCm int TrongLuongGram }
  DipTang { int Id PK string Slug UK string Ten }
  TuiXachDipTang { int MaTui PK int DipTangId PK }
  YeuCauThietKe { int Id PK int MaKH FK string TrangThai decimal GiaBao }
  AnhThamKhaoThietKe { int Id PK int YeuCauThietKeId FK string TenLuu }
  GiaoDichNganHang { int Id PK int MaDH FK string MaGiaoDich UK }
  CauHinhCuaHang { string Khoa PK string GiaTri }
  NhatKyCauHinh { int Id PK string Khoa int NguoiSuaId FK }
  PhiVanChuyenKhuVuc { int Id PK string MaKhuVuc UK string TenKhuVuc decimal PhiShip }
  ThuongHieu { int maThuongHieu PK }
  LoaiTui { int maLoai PK }
  KhuyenMai { int maKM PK }
  HinhAnhTui { int maHinhAnh PK int maTui FK }
  CuocTroChuyen { int maCTC PK int maKH FK }
  TinNhan { int maTN PK int maCTC FK int maTKNhanVien FK }
  DanhGia { int maDG PK int maTui FK int maKH FK int soSao string noiDung datetime ngayTao }
  YeuThich { int maKH PK int maTui PK datetime ngayThem }
  KhuyenMaiSuDung { long Id PK int MaKH FK int MaKM FK int MaDH FK string MaGiamGia }
  DiaChiGiaoHang { int Id PK int MaKH FK bool MacDinh }
  DonHangLichSu { int Id PK int MaDH FK string TrangThai }
  GoiTraGop { int Id PK int SoThang UK decimal LaiSuatNamPhanTram decimal PhiPhanTram bool KichHoat }
  NgayLeCache { int Id PK int Nam }
  BannerAnhCache { string Hash PK string Khoa }
  ApiCache { int Id PK string Khoa UK string Nguon datetime TaoLuc datetime HetHanLuc int KichThuoc }
  MaXacThucs { int Id PK int MaTK FK string Loai string MaBam string Muoi datetime TaoLuc datetime HetHan int SoLanThu datetime DaDungLuc }
```

## Luồng đặt hàng và thanh toán

```mermaid
sequenceDiagram
  actor K as Khách hàng
  participant O as OrdersController
  participant S as OrderService
  participant DB as SQL Server
  participant Q as OrderEmailQueue
  participant A as AdminOrderController
  K->>O: Checkout COD hoặc chuyển khoản
  O->>S: CheckoutAsync
  S->>DB: Lưu đơn và chi tiết
  S->>Q: Xếp email xác nhận
  alt Chuyển khoản VietQR
    K->>O: ConfirmTransferred
    O->>S: ConfirmTransferredAsync
    A->>S: ConfirmPaymentAsync
  end
```

Việc khách nhấn xác nhận chuyển khoản không tự kiểm chứng giao dịch ngân hàng; admin xác nhận thanh toán qua `AdminOrderController`.

## Luồng banner và ngày lễ

```mermaid
flowchart LR
  N[NgayLeSyncService] --> NC[(NgayLeCache)]
  NC --> VH[VietnamHolidayService]
  CH[CommercialHolidays] --> PB[PromotionBannerService]
  VH --> PB
  KM[(KhuyenMai)] --> PB
  BI[BannerImageSyncService và BannerImageService] --> BA[(BannerAnhCaches)]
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

| Ý định | Nguồn dữ liệu | Quyền |
| --- | --- | --- |
| `order_detail`, `my_orders`, `cancel_order` | Đơn hàng lọc theo mã khách trong phiên | Khách đăng nhập, chỉ đơn của mình |
| `promotions`, `discount_code` | Khuyến mãi đang hiệu lực, luật mã từ OrderService | Khách đăng nhập |
| `vip` | Cờ VIP qua OrderService | Khách đăng nhập |
| `warranty` | Đơn Hoàn tất và ShopInfo | Khách đăng nhập, chỉ đơn của mình |
| `payment`, `shipping`, `returns`, `contact` | Hằng số hệ thống và thông tin cửa hàng | Khách đăng nhập |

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

## Lưu đệm API bên ngoài và vận hành ngoại tuyến (`ApiCache`)

```mermaid
flowchart LR
  UI[Trình duyệt<br/>Chỉ gọi cùng origin] --> Static[wwwroot/lib & wwwroot/font<br/>Bootstrap, Icons, SweetAlert2, Leaflet, SignalR, model-viewer, Google/Inter woff2]
  UI --> QR[/Orders/PaymentQr/maDH<br/>VietQrService + QRCoder/]
  UI --> Geo[/api/geo/tile & /api/geo/reverse<br/>GeoController + GeoProxyService/]
  UI --> Chat[/api/chat<br/>ChatbotService/]
  QR --> Cache[ApiCacheService<br/>Single-flight + Stale-while-error + Quota]
  Geo --> Cache
  Chat --> Cache
  Cache --> DB[(Bảng ApiCache<br/>Unique Khoa)]
  Geo -. Miss .-> OSM[OSM Tile / Nominatim<br/>Rate limit + User-Agent]
  Chat -. Miss .-> LLM[Groq / OpenRouter]
  BG[NgayLeSyncService / BannerImageSyncService] --> Legacy[(NgayLeCache / BannerAnhCache)]
  BG -. Dọn định kỳ .-> Cache
```

| Dịch vụ / API bên ngoài | Nơi lưu | Chính sách hết hạn & dung lượng | Hành vi khi mất mạng / lỗi API |
| --- | --- | --- | --- |
| **Tallyfy** (Lịch ngày lễ VN) | Bảng `NgayLeCache` + `IMemoryCache` mỏng (`MaXacThucCleanupService`, đồng bộ 2026–2030) | Đồng bộ nền hằng ngày (năm hiện tại + kế tiếp); unique `(Ngay, Ten)` | Giữ nguyên dữ liệu trong `NgayLeCache` + `CommercialHolidays` tính tại chỗ; không gọi mạng khi mở trang |
| **Pixabay** (Ảnh banner lễ) | Bảng `BannerAnhCache` (29 ảnh seed sẵn `Khoa` + cache theo `Hash`) + đĩa cục bộ | Vĩnh viễn trong DB; chỉ gọi Pixabay khi thiếu và có API key; `BannerImagesController` trả kèm ETag | Phục vụ ảnh seed/đã lưu từ DB; nếu thiếu dùng ảnh `mac-dinh` hoặc `/images/holiday-banner-fallback.png` |
| **VietQR** (QR chuyển khoản) | Tự sinh EMVCo NAPAS 247 (CRC16-CCITT) ở server bằng `QRCoder`, lưu PNG vào bảng `ApiCache` (`Nguon = vietqr`) | TTL 7 ngày, khóa gồm `maDH` + hash(BIN, STK, số tiền, nội dung), quota nguồn 16 MB; `Cache-Control: private` | **Hoàn toàn offline** (không gọi `img.vietqr.io`); lỗi render thì hiện fallback hướng dẫn chuyển khoản thủ công |
| **OpenStreetMap Tile** (Ảnh nền bản đồ) | Proxy tải theo nhu cầu `/api/geo/tile/{z}/{x}/{y}.png` → bảng `ApiCache` (`Nguon = osm-tile`) | TTL 14 ngày, mỗi mục ≤ 512 KB, tổng nguồn ≤ 64 MB (dọn hết hạn/LRU), rate limit 120 req/phút, `Cache-Control: public, max-age=86400` + ETag | Phục vụ tile đã lưu (kể cả bản stale); tile chưa lưu trả `204 No Content`, giao diện thông báo nhẹ và vẫn cho nhập địa chỉ tay |
| **Nominatim Reverse** (Tọa độ → địa chỉ) | Proxy `/api/geo/reverse` (`[Authorize]`, làm tròn 4 chữ số thập phân) → bảng `ApiCache` (`Nguon = nominatim`) | TTL 30 ngày, tổng nguồn ≤ 16 MB, cổng toàn cục ≤ 1 req/giây (`NominatimRateGate`), rate limit 20 req/phút/người dùng | Trả bản đã lưu (kể cả stale) nếu có; chưa có trả `503` kèm thông báo thân thiện để nhập địa chỉ tay, không chặn đặt hàng |
| **LLM (Groq / OpenRouter)** (Tư vấn túi) | Lưu câu tư vấn đã làm sạch & kiểm bám dữ liệu vào `ApiCache` (`Nguon = llm`) theo hash(tiêu chí cấu trúc + `MaTui`/giá/tồn kho) | TTL 20 phút, tổng nguồn ≤ 8 MB; tự vô hiệu khi giá/tồn kho/danh sách sản phẩm thay đổi; **không lưu văn bản tự do hay PII** | Trả bản đã lưu nếu trùng tiêu chí + trạng thái sản phẩm; nếu không tự chuyển `Fallback` gợi ý trực tiếp từ CSDL |
| **Thư viện & phông CDN** (Bootstrap 5.3.3, Icons 1.11.3, SweetAlert2 11.14.5, model-viewer 3.5.0, Leaflet, SignalR, Josefin Sans, Oswald, Inter) | Tệp tĩnh cục bộ trong `wwwroot/lib/` và `wwwroot/font/` (có `asp-append-version="true"`) | Cache trình duyệt 1 năm khi có `?v=`, 30 ngày cho `/lib` | **Hoàn toàn offline**, 0 request ra ngoài origin |
| **SMTP Email** (Xác nhận đơn / đặt lại mật khẩu) | Không lưu cache (là tác vụ gửi đi); xếp hàng bất đồng bộ qua `OrderEmailQueue` (`System.Threading.Channels`) | Gửi nền không chặn thao tác đặt hàng | Lỗi mạng được ghi log trong `OrderEmailQueue`, không làm lỗi luồng đặt hàng |

- **Đặt lại mật khẩu & thu hồi quyền tức thì:** Token đặt lại mật khẩu lưu vào bảng `MaXacThucs` chỉ dưới dạng băm SHA-256 (`MaBam`, không lưu token thô) và tiêu thụ nguyên tử một lần bằng `UPDATE ... WHERE DaDungLuc IS NULL AND HetHan > @now` kiểm tra đúng 1 dòng ảnh hưởng (`AccountService`), dọn định kỳ trong vòng lặp hằng ngày của `MaXacThucCleanupService`. Cột `TaiKhoan.PhienQuyen` (mặc định `1`) tăng lên mỗi khi đổi vai trò (`RoleManagementService`), đổi mật khẩu hoặc đặt lại mật khẩu; cookie auth lưu claim `phien_quyen` và `OnValidatePrincipal` đối chiếu trực tiếp với DB để từ chối/đăng xuất ngay cookie lỗi thời, đồng thời `SupportChatHub`/`NotificationHub`/`SupportChatService` kiểm tra lại quyền và `PhienQuyen` trước khi cho phép nhân viên thao tác trên kết nối WebSocket đang mở. `AccountService.UpdateProfileAsync` chạy trong `ConcurrencyGuard.RunSerializableAsync` + `LockAccountAsync(maTK)` để tránh trùng `KhachHang` hoặc ghi đè `ngaySinh` khi 2 request gửi song song.

## Triển khai sau reverse proxy (rate limit theo IP)

> Hướng dẫn triển khai đầy đủ (DB, biến môi trường, quyền thư mục, checklist): [DEPLOY.md](DEPLOY.md).

Rate limit các đường công khai (đăng nhập, đăng ký, quên mật khẩu, tra cứu đơn...) phân vùng theo `RemoteIpAddress`. Sau Nginx/IIS/Cloudflare, mọi người dùng sẽ chung một IP của proxy nếu không bật chuyển tiếp header. Mặc định **tắt** để client không giả `X-Forwarded-For` đổi IP né giới hạn. Bật bằng cấu hình (biến môi trường dạng `ForwardedHeaders__Enabled=true`):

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
- Lưới an toàn ở CSDL: `CHECK soLuong >= 0`, chỉ số duy nhất (tên đăng nhập, email, tên loại/thương hiệu, mã giảm giá, khóa đặt hàng, `GioHang.maKH`, `CuocTroChuyen.maKH`, đánh giá theo (khách, túi), banner, ngày lễ), khóa ngoại `Restrict` cho chi tiết đơn và loại/thương hiệu, `rowversion` cho `TuiXach`. Service bắt vi phạm (SqlException 2601/2627/547) và đổi thành kết quả thân thiện.
- Không giữ hàng trong giỏ (chỉ cảnh báo tồn tại thời điểm xem); tồn kho chỉ bị trừ ở bước đặt hàng, đọc từ CSDL chứ không từ cache. Chỉ đơn **chuyển khoản chưa báo** giữ hàng có hạn (mặc định 30 phút, cấu hình `Orders:BankTransferHoldMinutes`, biến môi trường `Orders__BankTransferHoldMinutes`, 0 = tắt), sau đó `PendingPaymentExpiryService` tự hủy và hoàn kho.

### Ma trận kịch bản đua (luồng → cơ chế → test chứng minh)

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

### Ma trận 5 lỗi đồng thời cổ điển và mức cô lập (mục "Cô lập giao tác")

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
- Giới hạn số lượng riêng của flash sale/khuyến mãi và giới hạn **tổng** lượt dùng mã giảm giá: dự án không có khái niệm này (`KhuyenMai` chỉ có phần trăm và khoảng ngày; mã giới hạn theo từng khách), nên không có bộ đếm để làm nguyên tử và không thêm tính năng mới.
- Đánh giá đúng lúc đơn bị hủy: trạng thái `Hoàn tất` là trạng thái kết thúc (không thể hủy sau đó) và chỉ số duy nhất (khách, túi) chặn đánh giá trùng, nên không có tổ hợp vô lý.
- Điểm/tổng chi tiêu VIP: được tính khi cấp VIP bằng truy vấn tổng (không có bộ đếm lưu), cấp VIP nằm trong khóa tài khoản + Serializable nên không lost update.
- Gán nhân viên nhận cuộc chat: không có khái niệm "nhận cuộc", mọi nhân viên cùng thấy và trả lời; tin nhắn là INSERT độc lập nên không mất tin.
- Hồ sơ cá nhân hai tab: chấp nhận "ghi sau thắng" cho họ tên/SĐT/địa chỉ (người dùng tự sửa dữ liệu của chính mình, không có tiền/kho); email trùng được chặn bằng chỉ số duy nhất. Đổi mật khẩu song song: ghi sau thắng, cả hai đều cần mật khẩu cũ đúng.
- Cache hiển thị: trang chủ cho khách chưa đăng nhập cache tối đa 45 giây (`HomeCacheSeconds`) nên số "còn hàng"/giá có thể cũ tối đa 45 giây; Catalog/Detail/Checkout đọc CSDL trực tiếp (không cache) và Checkout luôn kiểm tồn/giá thật trong giao dịch. Trang thống kê Admin không có cache.
- Nhân viên bị gỡ quyền trong lúc đang chat: quyền nằm trong cookie đăng nhập nên hiệu lực khi đăng nhập lại; **chưa xử lý** (không thuộc lỗi dữ liệu, ghi nhận giới hạn).
- Dịch vụ nền nhiều instance: tự hủy quá hạn an toàn (khóa đơn ở CSDL); đồng bộ banner/ngày lễ chặn trùng bằng chỉ số duy nhất và bắt lỗi ghi log (không sập host); hàng đợi email là `Channel` trong tiến trình, mỗi email chỉ do instance tạo ra gửi (không gửi trùng); token đặt lại mật khẩu nằm trong `IMemoryCache` nên chỉ đúng khi một instance (giới hạn đã biết).
- Ảnh sản phẩm bị Admin đổi/xóa lúc trang đang hiển thị: 404 ảnh tạm thời, đã có `onerror` thay ảnh mặc định; không sửa thêm.

Tham khảo (chỉ ý tưởng, không sao chép mã): đồ án môn Hệ quản trị CSDL của nhóm (`Database-management-system`, `CSDL/QL_LinhKien_PC.sql`) minh họa 5 lỗi đồng thời cổ điển và giao tác bán hàng có rollback; các test `ClassicConcurrencySqlServerTests` chứng minh tương ứng trên web BaSau.
# G1 — Sổ kho

`DbContext_TuiXach.SaveChanges` ghi `LichSuTonKho` cùng lệnh lưu khi `TuiXach.soLuong` thay đổi. Migration `AddStockLedgerAndReceipts` ghi số dư đầu kỳ cho sản phẩm đang có. Phiếu nhập nhiều dòng dùng khóa ứng dụng theo mã yêu cầu, khóa sản phẩm theo thứ tự mã và chỉ số unique của mã yêu cầu để tránh nhập lặp.

```mermaid
erDiagram
  TuiXach ||--o{ LichSuTonKho : co
  TuiXach ||--o{ DongPhieuNhapKho : duoc_nhap
  PhieuNhapKho ||--|{ DongPhieuNhapKho : gom
  DonHang o|--o{ LichSuTonKho : tham_chieu
```
# G2 — Bảo hành theo serial

Mỗi túi trong đơn nhận một `SerialTui` khi trạng thái chuyển sang `Hoàn tất` (mốc giao xong của hệ thống hiện tại). Chỉ số unique `(MaDH, MaTui, ThuTu)` và khóa đơn hiện có chặn cấp trùng. Mã dùng 128 bit ngẫu nhiên; tra cứu công khai không trả dữ liệu người mua.

```mermaid
erDiagram
  DonHang ||--o{ SerialTui : cap_khi_hoan_tat
  TuiXach ||--o{ SerialTui : duoc_bao_hanh
```
