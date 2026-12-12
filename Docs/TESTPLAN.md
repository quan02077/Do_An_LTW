# Kế hoạch kiểm thử

## Kết quả thực thi

Chạy từ gốc repo: `dotnet test DoAnLTW/DoAnLTW.sln --nologo`. Ứng dụng đích `net8.0`, test đích `net10.0` (cần SDK .NET 10). Lần chạy tại worktree này: **540 passed, 0 failed, 0 skipped, tổng 540 (195 ca mới)**. Restore có cảnh báo NU1902/NU1903 cho một số gói phụ thuộc. Không cần SQL Server thật để chạy bộ này.

## Chiến lược

xUnit dùng EF Core InMemory và mock để kiểm tra service, controller, middleware, ViewComponent, validation và hồi quy. Số `[Fact]`/`[Theory]` không bằng số ca thực thi vì theory có nhiều bộ dữ liệu. Kết quả CLI là số ca thực thi. Chưa thay thế kiểm thử tích hợp với SQL Server, SMTP, SignalR và trình duyệt.

| Thư mục test | Phạm vi |
| --- | --- |
| `Admin/` | CRUD danh mục, sản phẩm, đơn và vai trò |
| `Controllers/` | Validation tài khoản, thanh toán, trang 404 HTML/API/tệp tĩnh, giữ mã 400 antiforgery và tài liệu Swagger |
| `Middleware/` | Đàm phán WebP |
| `Services/` | Tài khoản, giỏ, đơn, banner, ngày lễ, cache, giá, chatbot |
| `ViewComponents/` | Thành phần giao diện |
| `ViewModels/` | Ràng buộc dữ liệu |
| `TestHelpers/` | Hỗ trợ dữ liệu test, không phải nhóm kịch bản độc lập |

## Kiểm thử thủ công

<!-- TODO: nhóm điền môi trường, người thực hiện và kết quả; ô trống không có nghĩa Pass. -->

| Kịch bản | Môi trường | Pass/Fail | Người thực hiện | Bằng chứng |
| --- | --- | --- | --- | --- |
| Đăng ký, đăng nhập, đăng xuất, đổi mật khẩu | | | | |
| Đặt hàng COD, theo dõi, hủy khi chờ duyệt | | | | |
| VietQR: khách báo đã chuyển và admin xác nhận | | | | |
| Admin chỉnh sản phẩm, khuyến mãi, ảnh banner | | | | |
| Chat hỗ trợ giữa hai trình duyệt và kiểm tra quyền | | | | |
| Chatbot khi thiếu khóa AI hoặc nhà cung cấp lỗi | | | | |
| Bot: xem đơn của mình, mã đơn khác tài khoản, hủy đơn theo trạng thái | | | | |
| Bot: khuyến mãi, mã giảm giá, VIP, thanh toán, bảo hành, phí ship | | | | |
| Bot: chuyển nhân viên có ngữ cảnh, kiểm tra tin ở cả hai tab | | | | |
| Ngoài phạm vi / chống lạm dụng: hỏi code web, prompt injection, lịch sử giả, đầu ra AI chứa code | | | | |
| Điện thoại qua LAN, WebP, mô hình GLB | | | | |
| SQL Server: migration và ràng buộc dữ liệu | | | | |

## Test case Fail / chưa chạy và người chịu trách nhiệm

Lần chạy CLI trên không có Fail. Các kịch bản thủ công chưa có kết quả được ghi nhận.

<!-- TODO: nhóm điền khi có ca Fail hoặc chưa chạy cụ thể. -->

| Mã ca | Trạng thái | Nguyên nhân | Người chịu trách nhiệm | Xử lý |
| --- | --- | --- | --- | --- |
| | | | | |
