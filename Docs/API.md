# API và kênh thời gian thực

Swagger UI mở tại `/swagger` (hoặc `/swagger/index.html`) trong môi trường Development; tài liệu JSON tại `/swagger/v1/swagger.json`. Có thể bật riêng bằng cấu hình `Swagger:Enabled=true` (ví dụ biến môi trường `Swagger__Enabled=true`); production mặc định tắt. Swagger chỉ liệt kê endpoint `/api/`. Khi nộp đồ án, nhóm chụp ảnh UI thật vào `docs/img/swagger-ui.png`.

| Method | Đường dẫn | Quyền | Tham số và phản hồi |
| --- | --- | --- | --- |
| POST | `/api/chat` | Đăng nhập, anti-forgery, rate limit | JSON `message`, `history`; phản hồi gồm `reply`, `source`, `products`, `offerStaff`, `intent`, `links`, `suggestions` |
| POST | `/api/chat/handoff` | Đăng nhập, anti-forgery, rate limit 3 lần/10 phút | JSON `history:[{role,content}]`; lưu một tin mở đầu trong chat nhân viên và đẩy SignalR; `{"ok":true}`, lặp trong 60 giây `{"ok":true,"duplicate":true}`; history rỗng hoặc thiếu hồ sơ: 400; chưa đăng nhập: 401; quá hạn mức: 429 |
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

`BackOffice` là tập vai trò khai báo trong `Models/Roles.cs`. Cookie authentication trong `Program.cs` trả HTTP 401/403 cho đường dẫn `/api` và `/hubs`, thay vì chuyển hướng HTML.

## SignalR

| Hub | Quyền | Phương thức client gọi |
| --- | --- | --- |
| `/hubs/support-chat` | Đăng nhập | `SendToStaff(text)`, `MarkReadByCustomer()`; BackOffice: `SendToCustomer(maKh,text)`, `MarkReadByStaff(maKh)` |
| `/hubs/notifications` | Đăng nhập | Hub dùng để đăng ký nhóm thông báo theo vai trò/tài khoản khi kết nối; xem `NotificationHub.cs` |

Các API quản trị dạng MVC trong `Areas/Admin/Controllers/` và các action HTML trong `Controllers/` dùng route MVC; không được mô tả như JSON API ở bảng trên.

## Đánh giá và yêu thích

- `POST /Wishlist/ReviewUpsert`: khách đăng nhập gửi hoặc sửa đánh giá (`maTui`, `soSao` 1–5, `noiDung` tối đa 1000 ký tự, anti-forgery). Chỉ đơn Hoàn tất chứa sản phẩm mới đủ điều kiện.
- `POST /Wishlist/ReviewDelete`: khách xóa đánh giá của mình (`maDG`, `maTui`, anti-forgery).
- `GET /Wishlist`: danh sách yêu thích, yêu cầu đăng nhập.
- `POST /Wishlist/Toggle`: thay đổi yêu thích (`maTui`, anti-forgery), trả JSON `{ok, isFavorite, count}`.
- `GET /Admin/Review`, `POST /Admin/Review/Delete`: nhân viên xem phân trang và xóa đánh giá.
