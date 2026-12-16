# Phân quyền tài khoản

Khách xem và xử lý đơn của mình. Nhân viên vận hành cửa hàng. Quản trị viên có thêm quyền cấp vai trò/VIP và các thao tác tài chính nhạy cảm. Hệ thống chỉ có **3 vai trò đăng nhập** trong `Models/Roles.cs` (`Quản trị viên`, `Nhân viên bán hàng`, `Khách hàng`) kèm cờ VIP (`KhachHang.isVip`); **không có** vai trò `Quản lý` (`Manager`). Nếu cần kiểm tra một đường dẫn cụ thể, xem bảng bên dưới.

| Nhóm người dùng | Dữ liệu xác định | Quyền chính |
| --- | --- | --- |
| Khách hàng thường | `TaiKhoan.vaiTro = Khách hàng`, `KhachHang.isVip = false` | Giỏ hàng, checkout, lịch sử và hủy đơn của mình, chat hỗ trợ |
| Khách VIP | `TaiKhoan.vaiTro = Khách hàng`, `KhachHang.isVip = true` | Quyền khách hàng và giảm thêm 5% lúc checkout |
| Nhân viên bán hàng | `TaiKhoan.vaiTro = Nhân viên bán hàng` | Khu quản trị bán hàng (`Roles.BackOffice`): sản phẩm, danh mục, khuyến mãi, đơn hàng (trừ xác nhận nhận tiền chuyển khoản `ConfirmPayment`), tồn kho, đánh giá, nhật ký email, quét mã đơn, chat hỗ trợ |
| Quản trị viên | `TaiKhoan.vaiTro = Quản trị viên` | Toàn bộ quyền nhân viên và các chức năng chỉ dành cho Admin (`Roles.Admin`): quản lý quyền nhân viên/VIP (`/Admin/RoleManagement`), xác nhận đã nhận tiền chuyển khoản (`POST /Admin/AdminOrder/ConfirmPayment`), đối soát giao dịch ngân hàng (`/Admin/BankTransactions`), cấu hình gói trả góp (`/Admin/Installment`) và tải/xóa ảnh banner (`POST/DELETE /api/banner-images/{khoa}`) |

## Quyền theo tính năng

| Đường dẫn | Khách vãng lai | Khách hàng | Nhân viên | Quản trị viên |
| --- | --- | --- | --- | --- |
| `GET /Catalog?occasion=...` | Xem và lọc | Xem và lọc | Xem và lọc | Xem và lọc |
| `POST /Admin/Product/Edit` (gắn dịp) | Không | Không | Có | Có |
| `GET /Catalog/Compare` và sản phẩm đã xem | Có, cookie riêng trình duyệt | Có | Có | Có |

| Đường dẫn | Khách vãng lai | Khách hàng / VIP | Nhân viên | Quản trị viên |
| --- | --- | --- | --- | --- |
| `GET /Wishlist`, `POST /Wishlist/Toggle` (yêu thích) | Chuyển tới đăng nhập | Có, chỉ dữ liệu của mình | Không (bị `KhachHangOnly` chặn) | Không (như nhân viên) |
| `POST /Wishlist/ReviewUpsert` (gửi/sửa đánh giá) | Chuyển tới đăng nhập | Có, chỉ khi đã có đơn **Hoàn tất** chứa sản phẩm đó | Không | Không |
| `POST /Wishlist/ReviewDelete` | Chuyển tới đăng nhập | Chỉ xóa đánh giá của chính mình | Không | Không |
| `GET /Admin/Review`, `POST /Admin/Review/Delete` | Chuyển tới đăng nhập | Bị từ chối | Xem và xóa mọi đánh giá | Xem và xóa mọi đánh giá |
| `GET /Admin/Home` (thống kê 7/30/90 ngày), `GET /Admin/Home/RevenueCsv` (tải CSV doanh thu) | Chuyển tới đăng nhập | Bị từ chối | Có | Có |
| `GET/POST /Admin/AdminOrder` (xem, đổi trạng thái, xuất CSV) | Chuyển tới đăng nhập | Bị từ chối | Có | Có |
| `POST /Admin/AdminOrder/ConfirmPayment` (xác nhận đã nhận tiền chuyển khoản) | Chuyển tới đăng nhập | Bị từ chối | **Không** (`403` / AccessDenied) | **Có** (`[Authorize(Roles = Roles.Admin)]`) |
| `/Admin/BankTransactions` (đối soát giao dịch ngân hàng, giả lập webhook Dev) | Chuyển tới đăng nhập | Bị từ chối | **Không** (`403` / AccessDenied) | **Có** (`[Authorize(Roles = Roles.Admin)]`) |
| `/Admin/RoleManagement` (cấp/gỡ quyền nhân viên, cấp/gỡ VIP) | Chuyển tới đăng nhập | Bị từ chối | **Không** (`403` / AccessDenied) | **Có** (`[Authorize(Roles = Roles.Admin)]`) |
| `/Admin/Installment` (xem và sửa gói trả góp tham khảo) | Chuyển tới đăng nhập | Bị từ chối | **Không** (`403` / AccessDenied) | **Có** (`[Authorize(Roles = Roles.Admin)]`) |
| `POST/DELETE /api/banner-images/{khoa}` (tải lên/xóa ảnh banner) | 401 | 403 | **403** | **Có** (`[Authorize(Roles = Roles.Admin)]`) |
| `/Admin/Product`, `/Admin/Category`, `/Admin/Promotion`, `/Admin/Inventory`, `/Admin/SupportChat`, `/Admin/ScanOrder`, `/Admin/EmailLog` | Chuyển tới đăng nhập | Bị từ chối | Có (`Roles.BackOffice`) | Có (`Roles.BackOffice`) |
| `POST /api/chat`, `POST /api/chat/handoff` | 401 | Có (đăng nhập, anti-forgery, rate limit) | Có (đăng nhập) | Có (đăng nhập) |
| `GET /demo`, `POST /demo/login` | Chỉ khi cấu hình bật; POST cần antiforgery và tên trong allowlist | `minhquan` mặc định | Chỉ hiện nếu thêm tên tường minh vào allowlist | Chỉ hiện nếu thêm tên tường minh vào allowlist; không cấu hình trên site công khai |
| `POST /Account/GoogleLogin`, `GET /Account/GoogleCallback` | Công khai khi có cấu hình Google; POST cần antiforgery và giới hạn tốc độ | Có | Có, giữ nguyên vai trò | Có, giữ nguyên vai trò |

Mọi controller trong Area Admin kế thừa `AdminBaseController` với `[Authorize(Roles = Roles.BackOffice)]`; riêng `/Admin/RoleManagement`, `POST /Admin/AdminOrder/ConfirmPayment`, `/Admin/BankTransactions`, `/Admin/Installment` và `POST/DELETE /api/banner-images/{khoa}` gắn `[Authorize(Roles = Roles.Admin)]` nên chỉ dành cho **Quản trị viên**. Cột "Bị từ chối" suy từ thuộc tính `[Authorize]` trong mã; nhóm chưa ghi kết quả kiểm thử thủ công cho từng ô.

Tài khoản mới đăng ký luôn là khách thường. Quản trị viên có thể cấp hoặc thu hồi quyền nhân viên cho tài khoản đã đăng ký, cấp hoặc thu hồi VIP cho khách hàng. Khi cấp quyền nhân viên, trạng thái VIP được xóa; khi thu hồi quyền nhân viên, hồ sơ khách và giỏ hàng được giữ hoặc tạo nếu chưa có.

**Khi đổi vai trò hoặc mật khẩu:** Hệ thống tăng `PhienQuyen`. Yêu cầu HTTP tiếp theo kiểm tra lại cookie và từ chối phiên cũ. Thao tác gửi chat của nhân viên kiểm tra lại quyền. Việc kết nối SignalR đã mở còn nhận dữ liệu sau khi bị gỡ quyền cần thử riêng. [Kiến trúc](ARCHITECTURE.md)

Migration `20261130120000_SplitBackOfficeRoles` đổi tài khoản `admin` cũ thành quản trị viên và các tài khoản `Người bán` khác thành nhân viên. Môi trường Development tự chạy migration khi khởi động; môi trường khác cần chạy `dotnet ef database update` khi triển khai.
## Kho

Quản trị viên và nhân viên được xem lịch sử tồn, xuất CSV và lập phiếu nhập tại `/Admin/Inventory`. Ngưỡng cảnh báo tồn thấp đọc từ `StoreSettings:LowStockThreshold` trong `appsettings.json` hoặc biến môi trường (trang quản trị cấu hình đã gỡ ở PR #108).

## Bảo hành

Khách vãng lai tra cứu bảo hành bằng mã đơn và SĐT; khách đăng nhập xem bảo hành của đơn mình. Số tháng bảo hành đọc từ `StoreSettings:WarrantyMonths` trong `appsettings.json` hoặc biến môi trường (trang quản trị cấu hình đã gỡ ở PR #108).

Cập nhật bảo hành (16/12/2026): khách vãng lai tra cứu bằng mã đơn và SĐT (có chuẩn hóa `+84`/`84`, khoảng trắng và dấu phân tách); khách đăng nhập chỉ xem được đơn của chính mình tại `/Warranty/MyOrder/{id}`. Nhân viên không cấp số serial bảo hành.
Quét mã đơn tại `/Admin/ScanOrder`: quản trị viên và nhân viên bán hàng được xem và đối chiếu mã; khách hàng không được truy cập. Header `Permissions-Policy` cho phép `camera=(self)` trên route này và chặn camera trên các route khác (`camera=()`). PNG `/Orders/OrderQr/{id}` chỉ chủ đơn hoặc BackOffice được tải; người khác nhận 404.

## Theo dõi đơn và bảo hành (2026-12-16)

Vận chuyển bàn giao cho đơn vị bên thứ ba (ví dụ VNPost, Viettel Post); hệ thống chỉ ghi nhận trạng thái đơn, KHÔNG tích hợp API của hãng vận chuyển. Trang theo dõi đơn công khai đã gỡ: `GET /OrderTracking` chuyển hướng tới `/Orders/History` (khách vãng lai bị chuyển sang `/Account/Login` rồi quay lại lịch sử đơn; chỉ khách hàng đã đăng nhập mới xem được đơn của mình). Tra cứu bảo hành công khai tại `/Warranty` giữ nguyên bằng mã đơn + SĐT vì chỉ hiện tên túi, số lượng, hạn và thời gian còn lại. Chatbot (`ChatApiController`) yêu cầu `[Authorize]` ở cấp controller và chỉ đọc đơn của đúng chủ đơn đang đăng nhập.

## Xác nhận thông tin nhận hàng

Khách chỉ xem và xác nhận thông tin nhận hàng của đơn mình (đơn của người khác trả 404). Nhân viên bán hàng và Quản trị viên chịu cùng một quy tắc: không chuyển đơn sang Đang giao hoặc Hoàn tất khi khách chưa xác nhận thông tin nhận hàng, không có ngoại lệ theo vai trò; riêng hủy đơn luôn được phép. Hạn chế đã biết: nếu khách không xác nhận thì đơn đứng yên ở Chờ duyệt; nhân viên liên hệ khách hoặc hủy đơn và hoàn tiền thủ công. Hệ thống không có hẹn giờ hay tự xác nhận, đây là lựa chọn có chủ đích.
