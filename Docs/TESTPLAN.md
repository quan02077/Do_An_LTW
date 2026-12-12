# Kế hoạch kiểm thử

## Kết quả thực thi

Chạy từ gốc repo: `dotnet test DoAnLTW/DoAnLTW.sln --nologo`. Ứng dụng đích `net8.0`, test đích `net10.0` (cần SDK .NET 10). Lần chạy tại worktree này: **345 passed, 0 failed, 0 skipped, tổng 345**. Restore có cảnh báo NU1902/NU1903 cho một số gói phụ thuộc. Không cần SQL Server thật để chạy bộ này.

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
| Điện thoại qua LAN, WebP, mô hình GLB | | | | |
| SQL Server: migration và ràng buộc dữ liệu | | | | |

## Test case Fail / chưa chạy và người chịu trách nhiệm

Lần chạy CLI trên không có Fail. Các kịch bản thủ công chưa có kết quả được ghi nhận.

<!-- TODO: nhóm điền khi có ca Fail hoặc chưa chạy cụ thể. -->

| Mã ca | Trạng thái | Nguyên nhân | Người chịu trách nhiệm | Xử lý |
| --- | --- | --- | --- | --- |
| | | | | |
# Kiểm tra thống kê và phân trang

- `AdminStatsServiceTests`: dữ liệu rỗng, điều kiện doanh thu, biên 00:00, top bán chạy, ngưỡng tồn kho, CSV injection.
- `CatalogPagingTests`: 30 sản phẩm đồng giá, ba trang không trùng hoặc mất bản ghi, clamp trang âm và quá lớn, giữ bộ lọc.
- Kiểm tra thủ công: Admin xem 7/30/90 ngày và tải CSV; Catalog trang 2/999/abc và lọc thương hiệu; khách chưa đăng nhập vào Admin chuyển đến Login.

## Tồn kho và giao dịch đồng thời

`CartOrderServiceTests` bổ sung ba ca rõ ràng: lượng trong giỏ vượt tồn hiện tại bị từ chối, đặt thành công trừ đúng số lượng, hủy đơn hoàn đúng số lượng. `ConcurrentCheckoutSqlServerTests` tạo một database tạm duy nhất, hai DbContext đặt 4/5 sản phẩm đồng thời, rồi xác nhận chỉ một đơn thành công và kho còn 1; database tạm được xóa sau test. Chạy ca này với `BASAU_TEST_SQLSERVER_MASTER` chứa connection string tới SQL Server có quyền tạo database; nếu không đặt biến, ca được đánh dấu **skipped** và không kiểm chứng tính đồng thời. EF Core InMemory không có khóa giao dịch Serializable nên không dùng làm bằng chứng chống bán lố. Ca SQL Server đã chạy trên LocalDB ngày 12/12/2026 và pass.
