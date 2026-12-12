# Kiến trúc hệ thống

Sơ đồ Mermaid render trên GitHub; nếu cần ảnh để nộp báo cáo thì xuất bằng mermaid.live.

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
  TaiKhoan { int maTK PK }
  KhachHang { int maKH PK int maTK FK }
  GioHang { int maGioHang PK int maKH FK }
  ChiTietGioHang { int maGioHang PK int maTui PK }
  DonHang { int maDH PK int maKH FK }
  ChiTietDonHang { int maDH PK int maTui PK }
  TuiXach { int maTui PK }
  ThuongHieu { int maThuongHieu PK }
  LoaiTui { int maLoai PK }
  KhuyenMai { int maKM PK }
  HinhAnhTui { int maHinhAnh PK int maTui FK }
  CuocTroChuyen { int maCTC PK int maKH FK }
  TinNhan { int maTN PK int maCTC FK int maTKNhanVien FK }
  DanhGia { int maDG PK int maTui FK int maKH FK int soSao string noiDung datetime ngayTao }
  YeuThich { int maKH PK int maTui PK datetime ngayThem }
  NgayLeCache { int Id PK int Nam }
  BannerAnhCache { string Hash PK string Khoa }
  ApiCache { int Id PK string Khoa UK string Nguon datetime TaoLuc datetime HetHanLuc int KichThuoc }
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
| **Tallyfy** (Lịch ngày lễ VN) | Bảng `NgayLeCache` + `IMemoryCache` mỏng (`NgayLeSyncService`, đồng bộ 2026–2030) | Đồng bộ nền hằng ngày (năm hiện tại + kế tiếp); unique `(Ngay, Ten)` | Giữ nguyên dữ liệu trong `NgayLeCache` + `CommercialHolidays` tính tại chỗ; không gọi mạng khi mở trang |
| **Pixabay** (Ảnh banner lễ) | Bảng `BannerAnhCache` (29 ảnh seed sẵn `Khoa` + cache theo `Hash`) + đĩa cục bộ | Vĩnh viễn trong DB; chỉ gọi Pixabay khi thiếu và có API key; `BannerImagesController` trả kèm ETag | Phục vụ ảnh seed/đã lưu từ DB; nếu thiếu dùng ảnh `mac-dinh` hoặc `/images/holiday-banner-fallback.png` |
| **VietQR** (QR chuyển khoản) | Tự sinh EMVCo NAPAS 247 (CRC16-CCITT) ở server bằng `QRCoder`, lưu PNG vào bảng `ApiCache` (`Nguon = vietqr`) | TTL 7 ngày, khóa gồm `maDH` + hash(BIN, STK, số tiền, nội dung), quota nguồn 16 MB; `Cache-Control: private` | **Hoàn toàn offline** (không gọi `img.vietqr.io`); lỗi render thì hiện fallback hướng dẫn chuyển khoản thủ công |
| **OpenStreetMap Tile** (Ảnh nền bản đồ) | Proxy tải theo nhu cầu `/api/geo/tile/{z}/{x}/{y}.png` → bảng `ApiCache` (`Nguon = osm-tile`) | TTL 14 ngày, mỗi mục ≤ 512 KB, tổng nguồn ≤ 64 MB (dọn hết hạn/LRU), rate limit 120 req/phút, `Cache-Control: public, max-age=86400` + ETag | Phục vụ tile đã lưu (kể cả bản stale); tile chưa lưu trả `204 No Content`, giao diện thông báo nhẹ và vẫn cho nhập địa chỉ tay |
| **Nominatim Reverse** (Tọa độ → địa chỉ) | Proxy `/api/geo/reverse` (`[Authorize]`, làm tròn 4 chữ số thập phân) → bảng `ApiCache` (`Nguon = nominatim`) | TTL 30 ngày, tổng nguồn ≤ 16 MB, cổng toàn cục ≤ 1 req/giây (`NominatimRateGate`), rate limit 20 req/phút/người dùng | Trả bản đã lưu (kể cả stale) nếu có; chưa có trả `503` kèm thông báo thân thiện để nhập địa chỉ tay, không chặn đặt hàng |
| **LLM (Groq / OpenRouter)** (Tư vấn túi) | Lưu câu tư vấn đã làm sạch & kiểm bám dữ liệu vào `ApiCache` (`Nguon = llm`) theo hash(tiêu chí cấu trúc + `MaTui`/giá/tồn kho) | TTL 20 phút, tổng nguồn ≤ 8 MB; tự vô hiệu khi giá/tồn kho/danh sách sản phẩm thay đổi; **không lưu văn bản tự do hay PII** | Trả bản đã lưu nếu trùng tiêu chí + trạng thái sản phẩm; nếu không tự chuyển `Fallback` gợi ý trực tiếp từ CSDL |
| **Thư viện & phông CDN** (Bootstrap 5.3.3, Icons 1.11.3, SweetAlert2 11.14.5, model-viewer 3.5.0, Leaflet, SignalR, Josefin Sans, Oswald, Inter) | Tệp tĩnh cục bộ trong `wwwroot/lib/` và `wwwroot/font/` (có `asp-append-version="true"`) | Cache trình duyệt 1 năm khi có `?v=`, 30 ngày cho `/lib` | **Hoàn toàn offline**, 0 request ra ngoài origin |
| **SMTP Email** (Xác nhận đơn / đặt lại mật khẩu) | Không lưu cache (là tác vụ gửi đi); xếp hàng bất đồng bộ qua `OrderEmailQueue` (`System.Threading.Channels`) | Gửi nền không chặn thao tác đặt hàng | Lỗi mạng được ghi log trong `OrderEmailQueue`, không làm lỗi luồng đặt hàng |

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
