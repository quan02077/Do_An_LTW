# Kế hoạch kiểm thử BaSau Bags

Bản local `64aae8d` chạy với SQL Server có **1.213 ca đạt, 0 lỗi, 0 bỏ qua**. Trên Chrome đã thử đăng nhập, chặn khách vào Admin, đặt COD và thêm loại túi. Bảng bên dưới cho biết phần nào đã thử và phần nào cần chạy lại trên bản nộp. [Ảnh kết quả test](minh-chung/dotnet-test-1213.png)

## Chạy test tự động

Mở terminal tại thư mục gốc của repo. Dùng .NET SDK 10 để chạy project test. Ứng dụng web dùng .NET 8.

```powershell
dotnet test DoAnLTW/DoAnLTW.sln --nologo
```

| Bản được kiểm tra | Chạy mặc định | Chạy thêm các ca với SQL Server |
| --- | --- | --- |
| `dfda367` (PR #75, ngày 13/12/2026) | 1.154 đạt, 0 lỗi, 59 bỏ qua | 1.213 đạt, 0 lỗi, 0 bỏ qua |
| `1ac2a4e` (PR #85, ngày 13/12/2026) | 1.213 đạt, 0 lỗi, 59 bỏ qua | 1.272 đạt, 0 lỗi, 0 bỏ qua |

Khi chạy mặc định, 59 ca cần SQL Server thật được bỏ qua. Ví dụ, một ca kiểm tra hai khách đặt món cuối cùng lúc. Đặt `BASAU_TEST_SQLSERVER_MASTER` trỏ tới database `master` trên SQL Server dùng để test. Bộ test tạo database tạm rồi dọn sau khi chạy. Khi chốt bản nộp, ghi commit và lưu ảnh kết quả mới. [Kết quả chi tiết ở PR #75](https://github.com/quan02077/Do_An_LTW/blob/dfda367/Docs/TESTPLAN.md) · [Kết quả và số đo ở PR #85](https://github.com/quan02077/Do_An_LTW/blob/1ac2a4e/Docs/TESTPLAN.md)

Chrome và SQL Server demo riêng được dùng cho các ca ghi “Đạt phần đã chạy” dưới đây. Codex thực hiện ngày 13/12/2026, đối chiếu trên cùng commit.

## Bộ test tự động kiểm tra gì?

| Nhóm | Ví dụ |
| --- | --- |
| Đơn hàng và tồn kho | Tính tổng tiền, hủy đơn và hoàn kho, hai khách tranh món cuối. [Test đơn hàng](../DoAnLTW/DoAnLTW.Tests/Services/OrderTests.cs) · [Test đặt hàng cùng lúc](../DoAnLTW/DoAnLTW.Tests/Services/OrderRaceSqlServerTests.cs) |
| Tài khoản và phân quyền | Từ chối dữ liệu nhập sai, kiểm tra quyền nhân viên và quản trị viên. [Test form](../DoAnLTW/DoAnLTW.Tests/Controllers/AccountControllerValidationTests.cs) · [Test vai trò](../DoAnLTW/DoAnLTW.Tests/Admin/RoleManagementTests.cs) |
| Trang lỗi và tài nguyên | Kiểm tra trang 404, phản hồi API và cách chọn ảnh WebP. [Test HTTP](../DoAnLTW/DoAnLTW.Tests/Controllers/HttpPagesTests.cs) · [Test WebP](../DoAnLTW/DoAnLTW.Tests/Middleware/WebpNegotiationMiddlewareTests.cs) |

## Kiểm thử trên web

Dùng dữ liệu demo. Nếu cần hai tài khoản cùng lúc, mở hai hồ sơ Chrome hoặc một cửa sổ ẩn danh. Khi thử xong, ghi kết quả, ngày, người chạy và link ảnh. Những dòng **Chờ chạy lại** còn cần kiểm tra trên bản nộp.

| Mã | Thao tác | Kết quả mong đợi | Kết quả hoặc minh chứng |
| --- | --- | --- | --- |
| WEB-01 | Gửi form đăng nhập trống, rồi đăng nhập bằng tài khoản demo. | Hai ô trống hiện lỗi. Thông tin đúng cho phép đăng nhập. | Đã thử: Đăng nhập khách thành công và cùng form trống bị từ chối ở cả hai lớp. [Lỗi ở trình duyệt](minh-chung/login-client.png) · [Lỗi từ máy chủ](minh-chung/login-server.png) |
| WEB-02 | Thử đăng ký, đăng xuất, đổi mật khẩu và gửi yêu cầu đặt lại mật khẩu. Nếu bật OTP, nhập mã đúng và mã sai. | Form báo lỗi tiếng Việt khi nhập sai. Mật khẩu mới hoạt động. Token đặt lại và OTP hợp lệ chỉ dùng được theo quy tắc của từng luồng. | Chờ chạy lại. Luồng nhận thư thật cần cấu hình SMTP. |
| WEB-03 | Lọc danh mục, sang trang 2, thử mở chi tiết túi và so sánh hai mẫu. | Bộ lọc được giữ khi phân trang. Trang so sánh hiện ảnh và thông số đúng. | Đã thử: Mở được danh mục và chi tiết túi. Ghi nhận kiểm tra trang so sánh từ bản #83. [Ảnh danh mục](minh-chung/catalog-1280.png) · [So sánh ở PR #83](https://github.com/quan02077/Do_An_LTW/blob/1ac2a4e/Docs/minh-chung/so-sanh-1280.png) |
| WEB-04 | Chọn một phần giỏ, đặt COD, xem lịch sử và hủy khi đơn còn chờ duyệt. Thử thêm một đơn có gói quà. | Đơn đúng món, giá và phí. Món chưa mua vẫn trong giỏ. Hủy đơn hoàn tồn kho. Đơn quà lưu đúng tùy chọn. | Đã thử: Thêm túi vào giỏ, đặt COD và thấy đơn xuất hiện trong lịch sử. Chờ thử hủy và gói quà trên bản nộp. [Ảnh checkout](minh-chung/checkout-demo.png) |
| WEB-05 | Tạo đơn VietQR, mở mã và báo đã chuyển. Đối soát trên Admin hoặc dùng dữ liệu webhook thử. | Mở QR giữ nguyên trạng thái thanh toán. Khách báo chuyển thì chờ đối soát. Giao dịch hợp lệ xác nhận đúng một lần. | Đã ghi nhận kiểm tra webhook giả lập ở PR #74. Chờ chạy lại trên bản nộp. |
| WEB-06 | Dùng khách, nhân viên và quản trị viên truy cập khu Admin và trang quản lý quyền. Sau đó thử sửa sản phẩm, danh mục, khuyến mãi và banner. | Trang mở theo đúng vai trò. Chỉ quản trị viên vào được trang quản lý quyền. Chỉnh sửa hiện đúng ở màn hình liên quan. | Đã thử: Khách bị từ chối vào Admin. Admin thêm loại túi và thấy mục mới trong danh sách. Chờ thử quyền nhân viên và các màn quản trị còn lại. [Ảnh từ chối](minh-chung/khach-bi-tu-choi-admin.png) |
| WEB-07 | Hỏi chatbot về túi, đơn của mình và một câu ngoài phạm vi. Thử chuyển qua nhân viên bằng hai trình duyệt. | Bot gợi ý theo dữ liệu cửa hàng, trả đúng thông tin theo tài khoản và chuyển chat khi cần. | Có kết quả thử API. Chờ chạy lại chat trực tiếp bằng hai trình duyệt và phần trả lời qua nhà cung cấp AI khi có khóa API. |
| WEB-08 | Bật/tắt yêu thích. Thử đánh giá bằng khách có đơn hoàn tất và khách chưa mua. | Yêu thích theo từng tài khoản. Quyền đánh giá đúng theo điều kiện mua hàng. | Chờ chạy lại. |
| WEB-09 | Xem dashboard Admin ở mốc 7, 30 và 90 ngày rồi xuất CSV. | Số liệu đổi theo khoảng ngày. CSV mở được và hiển thị đúng dấu tiếng Việt. | Chờ chạy lại. |
| WEB-10 | Dùng mã giảm giá có giới hạn. Thử dùng lần hai bằng cùng tài khoản hoặc dùng mã khi đã hết lượt tổng. | Lượt hợp lệ được chấp nhận. Lượt vượt giới hạn báo lỗi và giữ giỏ. | Đã có ghi nhận chạy trên web và test với SQL Server. [Kịch bản đã chạy](https://github.com/quan02077/Do_An_LTW/blob/1ac2a4e/Docs/TESTPLAN.md#ki%E1%BB%83m-tra-cu%E1%BB%91i-m%C3%A3-gi%E1%BA%A3m-gi%C3%A1-c%C3%B3-gi%E1%BB%9Bi-h%E1%BA%A1n-13122026) |
| WEB-11 | Mở đơn hoàn tất để xem bảo hành. Thử sổ địa chỉ, gửi yêu cầu thu cũ hoặc thiết kế, và xem trả góp ở túi đủ giá. | Bảo hành có serial khi đủ điều kiện. Địa chỉ mặc định điền vào checkout. Yêu cầu có trạng thái. Trả góp hiển thị số tiền tham khảo. | Đã ghi nhận kiểm tra yêu cầu thiết kế và widget trả góp. Chờ chạy lại toàn bộ luồng. |
| WEB-12 | Thử trang ở 390, 768 và 1280 px. Dùng Tab qua form, kiểm tra nút bấm và cuộn ngang. | Nút và trường nhập dễ dùng. Có dấu hiệu tại vị trí bàn phím đang chọn. Bảng rộng chỉ cuộn trong vùng bảng. | Đã chụp danh mục ở 390, 768, 1280 px và form Admin 768 px. Chờ kiểm lại toàn bộ thao tác bàn phím trên bản nộp. [Ảnh theo kích thước](DESIGN_SYSTEM.md) |
| WEB-13 | Thử nhập giá, số lượng hoặc ngày sai. Mở đường dẫn không tồn tại. Kiểm tra ảnh WebP và mô hình GLB khi demo qua LAN. | Form báo lỗi dễ hiểu. Trang lỗi hiện nội dung phù hợp. Ảnh và mô hình tải được trên thiết bị dùng để demo. | Đã có kết quả rà soát HTTP từ PR #82. Chờ chạy lại trên trình duyệt và điện thoại. |
| DB-01 | Áp dụng migration vào bản sao CSDL demo rồi thử thêm dữ liệu hợp lệ và dữ liệu vi phạm ràng buộc. | CSDL cập nhật được. Dữ liệu hợp lệ lưu thành công và dữ liệu sai bị chặn. | Đã có ghi nhận kiểm tra migration ở PR #74. Chờ kiểm tra lại trên bản nộp. |

