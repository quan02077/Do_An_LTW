# API và kênh thời gian thực

Mở `/swagger` khi chạy ở Development để xem danh sách API. Dưới đây là các đường dẫn cho chatbot, hỗ trợ khách, banner, bản đồ và thanh toán. Các mục Catalog và giỏ hàng dùng để đối chiếu khi demo luồng trên web.

Catalog MVC hỗ trợ `GET /Catalog?occasion={slug}`; `slug` phải khớp `DipTang.Slug`, giá trị không tồn tại trả danh sách rỗng. `GET /Catalog/Detail/{id}` hiện các dịp gắn với sản phẩm. Đây là endpoint HTML công khai, không thuộc Swagger API.

`GET /Catalog?priceRange=under500k|500k-1m|1m-2m|over2m` lọc theo đơn giá niêm yết, có thể kết hợp `category`, `brand`, `occasion`; các giá trị cũ vẫn được hỗ trợ cho liên kết đã lưu.

`GET /Catalog/Compare?add={id}` thêm sản phẩm hợp lệ vào cookie so sánh tối đa 3 ID; `?remove={id}` bỏ ID. `GET /Catalog/Detail/{id}` cập nhật cookie sản phẩm đã xem gần đây, tối đa 8 ID. Cookie chỉ chứa ID, không chứa dữ liệu cá nhân.


Swagger UI mở tại `/swagger` (hoặc `/swagger/index.html`) trong môi trường Development; tài liệu JSON tại `/swagger/v1/swagger.json`. Có thể bật riêng bằng cấu hình `Swagger:Enabled=true` (ví dụ biến môi trường `Swagger__Enabled=true`); production mặc định tắt. Swagger chỉ liệt kê endpoint `/api/`. Ảnh chụp Swagger UI (chụp từ ứng dụng đang chạy):

![Swagger UI](img/swagger-ui.png)

| Method | Đường dẫn | Quyền | Tham số và phản hồi |
| --- | --- | --- | --- |
| POST | `/api/chat` | Đăng nhập, anti-forgery, rate limit | JSON `message` (không rỗng, tối đa `MaxMessageChars`), `history` (chỉ nhận vai `user`/`assistant`; không được gửi cho LLM). Phản hồi 200: `reply`, `source` (`llm` \| `fallback` \| `guard` \| `business`), `products` (thẻ sản phẩm), `offerStaff` (gợi ý chuyển nhân viên), `intent` (ý định nghiệp vụ như `my_orders`, `order_detail`, `discount_code`, `cart`, `staff`; `null` khi tư vấn túi hoặc guard), `links` (`[{label,url}]`, chỉ đường dẫn nội bộ), `suggestions` (chuỗi gợi ý). Lỗi: 400 `{error}`, 401 chưa đăng nhập, 429 quá hạn mức, 500 `{error}` |
| POST | `/api/chat/handoff` | Đăng nhập, anti-forgery, rate limit 3 lần/10 phút | JSON `history:[{role,content}]`; lưu một tin mở đầu trong chat nhân viên và đẩy SignalR; `{"ok":true}`, lặp trong 60 giây `{"ok":true,"duplicate":true}`; history thiếu, quá 20 lượt, không còn lượt hợp lệ hoặc tài khoản chưa có hồ sơ khách: 400 `{error}`; dịch vụ handoff chưa cấu hình: 503; chưa đăng nhập: 401; quá hạn mức: 429 |
| GET | `/api/support-chat/me` | Khách đăng nhập | Trả `history`, `unread`, `staffOnline`; không có hồ sơ trả 404 |
| GET | `/api/support-chat/unread` | Đăng nhập | `{"unread":0}` khi khách không có hồ sơ; nhân viên nhận tổng chưa đọc |
| GET | `/api/support-chat/conversations` | BackOffice | Danh sách cuộc trò chuyện từ `SupportChatService` |
| GET | `/api/support-chat/conversations/{maKh}` | BackOffice | Lịch sử tối đa 60 tin; 404 nếu không có khách |
| GET | `/api/promotions/banner` | Công khai | Đối tượng `PromotionBanner`; NoStore |
| GET | `/api/promotions/sale-cards` | Công khai | Mảng `SaleCalendarCard`; NoStore |
| GET | `/api/banner-images` | Công khai | Mảng bản ghi gồm `Khoa`, `NguonAnh`, `CapNhatLuc` |
| GET | `/api/banner-images/{khoa}` | Công khai | Trả bytes ảnh với Content-Type, ETag; 304 nếu If-None-Match khớp, 404 nếu thiếu |
| POST | `/api/banner-images/{khoa}` | Admin, anti-forgery | Multipart `file` JPEG tối đa 6 MB, khóa slug chữ thường; thành công 204, sai đầu vào 400 |
| DELETE | `/api/banner-images/{khoa}` | Admin, anti-forgery | Trả JSON `message` khi xóa; 404 nếu thiếu. Ảnh seed có thể nạp lại khi khởi động |
| GET | `/api/geo/reverse?lat=&lon=` | Đăng nhập (`[Authorize]`), rate limit `geo-reverse` (20 lần/phút/người dùng) | Proxy Nominatim làm tròn tọa độ 4 chữ số thập phân, chỉ nhận tọa độ trong biên Việt Nam (`lat` 8–23,5; `lon` 102–110), cổng toàn cục ≤ 1 req/giây, lưu bộ nhớ 30 ngày và giữ stale thêm 7 ngày. Trả 200 `{display_name, cached, stale}` kèm `X-Cache` (`MISS`/`HIT`/`STALE`); tham số sai/ngoài biên: 400; chưa đăng nhập: 401; quá hạn mức: 429; lỗi mạng và chưa có cache: 503 `{error}` |
| GET | `/api/geo/tile/{z}/{x}/{y}.png` | Công khai, rate limit `geo-tile` (120 lần/phút) | Proxy tải lười ô bản đồ OSM (`z` nguyên trong `5..18`, `0 <= x,y < 2^z`), lưu bộ nhớ 14 ngày (quota nguồn 64 MB). Trả 200 `image/png` kèm `Cache-Control: public, max-age=86400`, `ETag`, `X-Cache`; `If-None-Match` khớp trả 304; tham số xấu trả 400; lỗi mạng/chưa có cache trả 204 |
| POST | `/api/payments/webhook` | Máy chủ–máy chủ, ký HMAC-SHA256 (`X-Webhook-Timestamp`, `X-Webhook-Signature`), miễn CSRF, tối đa 64 KB | Đối soát chuyển khoản VietQR theo `Payments__WebhookSecret`. Trả `{outcome, message, matchedOrderId}`; thiếu khóa cấu hình trả 503 (`unconfigured`), sai chữ ký hoặc lệch thời gian > ±5 phút trả 401, quá 64 KB trả 413 (`payload_too_large`), dữ liệu/số tiền sai biên trả 400 (`invalid_payload`). Không tích hợp ngân hàng/cổng thật; thử bằng `scripts/simulate-webhook.ps1` |
| GET | `/api/search/suggest?q=` | Công khai, rate limit `search-suggest` (60 lượt/phút) | Gợi ý tên túi khi gõ tìm kiếm (yêu cầu ≥ 2 ký tự, tối đa 8 kết quả, cache bộ nhớ 30 giây, `Cache-Control: private, max-age=15`) |

`BackOffice` là tập vai trò khai báo trong `Models/Roles.cs`. Cookie authentication trong `Program.cs` trả HTTP 401/403 cho đường dẫn `/api` và `/hubs`, thay vì chuyển hướng HTML.

## SignalR

| Hub | Quyền | Phương thức client gọi |
| --- | --- | --- |
| `/hubs/support-chat` | Đăng nhập | `SendToStaff(text)`, `MarkReadByCustomer()`; BackOffice: `SendToCustomer(maKh,text)`, `MarkReadByStaff(maKh)` |
| `/hubs/notifications` | Đăng nhập | Hub dùng để đăng ký nhóm thông báo theo vai trò/tài khoản khi kết nối; xem `NotificationHub.cs` |

Các API quản trị dạng MVC trong `Areas/Admin/Controllers/` và các action HTML trong `Controllers/` dùng route MVC; không được mô tả như JSON API ở bảng trên.

## Đánh giá và yêu thích (route MVC, không thuộc Swagger)

- `POST /Wishlist/ReviewUpsert`: khách đăng nhập gửi hoặc sửa đánh giá (`maTui`, `soSao` 1–5, `noiDung` tối đa 1000 ký tự, anti-forgery). Chỉ đơn Hoàn tất chứa sản phẩm mới đủ điều kiện. Kết quả là redirect về `/Catalog/Detail/{maTui}` kèm thông báo TempData, không phải JSON.
- `POST /Wishlist/ReviewDelete`: khách xóa đánh giá của mình (`maDG`, `maTui`, anti-forgery); redirect về trang chi tiết.
- `GET /Wishlist`: trang HTML danh sách yêu thích, yêu cầu đăng nhập; tài khoản Admin/Staff không dùng được (`KhachHangOnly`).
- `POST /Wishlist/Toggle`: thay đổi yêu thích (`maTui`, anti-forgery), trả JSON `{ok, isFavorite, count}`; lỗi nghiệp vụ 400 `{ok:false, error}`.
- `GET /Admin/Review?page=`, `POST /Admin/Review/Delete` (`id`, anti-forgery): Admin/Staff xem (20 dòng/trang) và xóa đánh giá.
- `GET /Admin/Home?days=` (thống kê) và `GET /Admin/Home/RevenueCsv?from=&to=` (tải `doanh-thu.csv`, khoảng tối đa 366 ngày, sai khoảng: 400): Admin/Staff.
- `GET /Orders/PaymentQr/{maDH}`: khách đăng nhập (`[Authorize]`, `[KhachHangOnly]`), chỉ chủ đơn chuyển khoản đang `Chờ duyệt` và `Chưa thanh toán` mới nhận được ảnh PNG mã VietQR chuẩn EMVCo NAPAS 247 do server tự sinh và lưu trong bộ nhớ, kèm `Cache-Control: private, max-age=300`. Đơn của khách khác (IDOR), đơn COD hoặc đơn đã hủy/đã xác nhận đều trả `404`.

## Quản lý kho

Các route MVC thuộc khu vực Admin: `GET /Admin/Inventory` (lọc `productId`, `type`, `from`, `to`, `page`), `GET /Admin/Inventory/Export` (CSV tối đa 10.000 dòng), `GET /Admin/AdminOrder/Export` (CSV đơn hàng tối đa 10.000 dòng, lọc `keyword` và `trangThai`), `GET /Admin/Inventory/Receive`, `POST /Admin/Inventory/Receive` (CSRF, `RequestKey` chống lặp, `Lines[i].ProductId` và `Lines[i].Quantity`).

## Tra cứu bảo hành

`GET /Warranty` nhận `maDon` để điền sẵn; `POST /Warranty` nhận mã đơn và SĐT, có CSRF và giới hạn tốc độ theo IP. Kết quả chỉ gồm sản phẩm, số lượng, ngày đặt, hạn bảo hành và thời gian còn lại (đơn Hoàn tất). `GET /Warranty/MyOrder/{id}` chỉ khách sở hữu đơn được xem.

## Các tính năng khác dành cho khách

| Đường dẫn | Mô tả |
|---|---|
| `GET /Warranty` | Điền sẵn mã đơn; `POST /Warranty` tra cứu bằng mã đơn và SĐT; `GET /Warranty/MyOrder` của chủ đơn |
| `GET /api/search/suggest?q=` | Gợi ý tìm kiếm (≥2 ký tự, 60 lượt/phút) |
| `/Catalog/Quiz` | Tìm túi hợp bạn (chấm điểm bằng quy tắc) |
| `/Account/VerifyEmail`, `POST /Account/ResendVerification` | Xác minh email OTP (khi bật cờ) |
| `/Admin/Installment`, `/Admin/EmailLog` | Gói trả góp tham khảo (chỉ Quản trị viên), nhật ký email (BackOffice) |

## REST chỉ đọc v1

Các endpoint sau chỉ hỗ trợ `GET`, trả JSON và giới hạn 120 lượt/phút theo tài khoản hoặc IP. Đơn hàng dùng cookie đăng nhập; khách chưa đăng nhập nhận 401. Đơn không thuộc khách nhận 404. Tham số phân trang sai nhận ProblemDetails 400 tiếng Việt. `pageSize` tối đa 50, `page` từ 1 đến 100000 (vượt giới hạn trả 400).

| Endpoint | Tham số | Phản hồi |
| --- | --- | --- |
| `GET /api/v1/products` | `page`, `pageSize`, `categoryId`, `brandId`, `q` (tên), `sort` (`newest`, `price-asc`, `price-desc`, `stock-desc`) | `PageDto<ProductDto>` |
| `GET /api/v1/products/{id}` | ID sản phẩm | `ProductDto` hoặc 404 |
| `GET /api/v1/categories` | Không | Mảng `{id,name}` |
| `GET /api/v1/brands` | Không | Mảng `{id,name}` |
| `GET /api/v1/orders/mine` | `page`, `pageSize` | `PageDto<OrderDto>` của khách hiện tại |
| `GET /api/v1/orders/mine/{id}` | ID đơn hàng | `OrderDto` của khách hiện tại hoặc 404 |

Ví dụ: `GET /api/v1/products?page=1&pageSize=2&categoryId=1&sort=price-asc` trả `{"items":[{"id":1,"name":"Túi mẫu","categoryId":1,"brandId":2,"listPrice":350000,"effectivePrice":280000,"stock":3}],"page":1,"pageSize":2,"total":1}`. `GET /api/v1/orders/mine/5` trả `{"id":5,"placedAt":"2026-01-01T10:00:00","total":350000,"status":"Chờ duyệt","paymentStatus":"ChuaThanhToan"}` khi đúng chủ đơn (`paymentStatus` trả trực tiếp mã trạng thái không dấu trong CSDL: `ChuaThanhToan`, `ChoXacNhan`, hoặc `DaThanhToan`). `listPrice` là giá niêm yết; `effectivePrice` là giá sau khuyến mãi đang hiệu lực, được tính bởi `ProductPricingService` dùng chung với catalog và giỏ hàng (chưa gồm giảm giá theo mã đơn hàng). DTO không chứa thông tin người nhận, email, giá vốn hoặc RowVersion.

Các endpoint cũ `GET /api/shipping/quote` và `GET /api/shipping/zones` đã bị gỡ; cửa hàng miễn phí vận chuyển cho mọi đơn hàng mới (`phiVanChuyen = 0`).

Cập nhật bảo hành (16/12/2026): `POST /Warranty` nhận mã đơn và số điện thoại (chuẩn hóa `+84`/`84`, khoảng trắng và dấu phân tách), có CSRF và giới hạn 10 lượt/10 phút theo IP; mọi cặp không khớp dùng chung một thông báo. Phản hồi chỉ hiển thị tên sản phẩm, số lượng, ngày đặt, hạn bảo hành và thời gian còn lại (cho đơn Hoàn tất). `GET /Warranty/MyOrder/{id}` chỉ cho phép chủ sở hữu đơn hàng.
## QR mã đơn

- `GET /Orders/OrderQr/{id}`: cần đăng nhập; chủ đơn hoặc BackOffice nhận PNG QR chứa URL tuyệt đối `/Warranty?maDon=DH…`. Đơn khác trả 404; cache `private, no-store`.
- `GET /Admin/ScanOrder`: trang quét dành cho BackOffice.
- `POST /Admin/ScanOrder/Resolve`: cần BackOffice và antiforgery; nhận `raw` là mã hoặc URL bảo hành, trả JSON `{found,url}` hoặc `{found:false,message:"Không tìm thấy đơn"}`.

## Theo dõi đơn và vận chuyển

Vận chuyển bàn giao cho đơn vị bên thứ ba (ví dụ VNPost, Viettel Post); hệ thống chỉ ghi nhận trạng thái đơn, KHÔNG tích hợp API của hãng vận chuyển. Trang theo dõi đơn công khai và `POST /OrderTracking` đã gỡ; `GET /OrderTracking` (và `/OrderTracking/Index`) chuyển hướng tới `/Orders/History` để khách xem lại đơn sau khi đăng nhập. Tra cứu bảo hành công khai tại `/Warranty` giữ nguyên bằng mã đơn + SĐT vì chỉ hiện tên túi, số lượng, hạn và thời gian còn lại.
