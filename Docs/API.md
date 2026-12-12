# API và kênh thời gian thực

Dự án hiện chưa cấu hình Swagger/OpenAPI trong `Program.cs`; trang này ghi lại endpoint từ controller và hub. Việc cần làm nếu muốn tài liệu tương tác: thêm Swagger/OpenAPI và kiểm tra lại chính sách xuất bản trên môi trường triển khai.

| Method | Đường dẫn | Quyền | Tham số và phản hồi |
| --- | --- | --- | --- |
| POST | `/api/chat` | Đăng nhập, anti-forgery, rate limit | JSON `message`, `history`; thành công trả đối tượng từ `ChatbotService.AskAsync`; lỗi đầu vào `{"error":"Vui lòng nhập câu hỏi."}` |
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
