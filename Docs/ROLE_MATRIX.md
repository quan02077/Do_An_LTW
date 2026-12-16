# Phân quyền tài khoản

Khách xem và xử lý đơn của mình. Nhân viên vận hành cửa hàng. Quản trị viên có thêm quyền cấp vai trò và VIP. Nếu cần kiểm tra một đường dẫn cụ thể, xem bảng bên dưới.

| Nhóm người dùng | Dữ liệu xác định | Quyền chính |
| --- | --- | --- |
| Khách hàng thường | `TaiKhoan.vaiTro = Khách hàng`, `KhachHang.isVip = false` | Giỏ hàng, checkout, lịch sử và hủy đơn của mình, chat hỗ trợ |
| Khách VIP | `TaiKhoan.vaiTro = Khách hàng`, `KhachHang.isVip = true` | Quyền khách hàng và giảm thêm 5% lúc checkout |
| Nhân viên bán hàng | `TaiKhoan.vaiTro = Nhân viên bán hàng` | Khu quản trị bán hàng: sản phẩm, danh mục, khuyến mãi, đơn hàng, chat hỗ trợ |
| Quản trị viên | `TaiKhoan.vaiTro = Quản trị viên` | Toàn bộ quyền nhân viên và quản lý quyền nhân viên/VIP tại `/Admin/RoleManagement` |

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
| `POST /api/chat`, `POST /api/chat/handoff` | 401 | Có (đăng nhập, anti-forgery, rate limit) | Có (đăng nhập) | Có (đăng nhập) |
| `GET /demo`, `POST /demo/login` | Chỉ khi cấu hình bật; POST cần antiforgery và tên trong allowlist | `minhquan` mặc định | Chỉ hiện nếu thêm tên tường minh vào allowlist | Chỉ hiện nếu thêm tên tường minh vào allowlist; không cấu hình trên site công khai |

Mọi controller trong Area Admin kế thừa `AdminBaseController` với `[Authorize(Roles = Roles.BackOffice)]`, nên Nhân viên và Quản trị viên có cùng quyền với `/Admin/Review` và `/Admin/Home`; riêng `/Admin/RoleManagement` dành cho Quản trị viên. Cột "Bị từ chối" suy từ thuộc tính `[Authorize]` trong mã; nhóm chưa ghi kết quả kiểm thử thủ công cho từng ô.

Tài khoản mới đăng ký luôn là khách thường. Quản trị viên có thể cấp hoặc thu hồi quyền nhân viên cho tài khoản đã đăng ký, cấp hoặc thu hồi VIP cho khách hàng. Khi cấp quyền nhân viên, trạng thái VIP được xóa; khi thu hồi quyền nhân viên, hồ sơ khách và giỏ hàng được giữ hoặc tạo nếu chưa có.

**Khi đổi vai trò hoặc mật khẩu:** Hệ thống tăng `PhienQuyen`. Yêu cầu HTTP tiếp theo kiểm tra lại cookie và từ chối phiên cũ. Thao tác gửi chat của nhân viên kiểm tra lại quyền. Việc kết nối SignalR đã mở còn nhận dữ liệu sau khi bị gỡ quyền cần thử riêng. [Kiến trúc](ARCHITECTURE.md)

Migration `20261130120000_SplitBackOfficeRoles` đổi tài khoản `admin` cũ thành quản trị viên và các tài khoản `Người bán` khác thành nhân viên. Môi trường Development tự chạy migration khi khởi động; môi trường khác cần chạy `dotnet ef database update` khi triển khai.
## Kho

<<<<<<< HEAD
Quản trị viên và nhân viên được xem lịch sử tồn, xuất CSV và lập phiếu nhập tại `/Admin/Inventory`. Chỉ quản trị viên sửa ngưỡng cảnh báo tồn thấp trong cấu hình cửa hàng.
## Bảo hành
=======
Quản trị viên và nhân viên được xem lịch sử tồn, xuất CSV và lập phiếu nhập tại `/Admin/Inventory`. Ngưỡng cảnh báo tồn thấp đọc từ `StoreSettings:LowStockThreshold` trong `appsettings.json` hoặc biến môi trường (trang quản trị cấu hình đã gỡ ở PR #108).
# G2 — Bảo hành
>>>>>>> c11141e2052227d650714fe0d5d6521c7edba6f7

Khách vãng lai tra cứu bảo hành bằng mã đơn và SĐT; khách đăng nhập xem bảo hành của đơn mình. Số tháng bảo hành đọc từ `StoreSettings:WarrantyMonths` trong `appsettings.json` hoặc biến môi trường (trang quản trị cấu hình đã gỡ ở PR #108).

G2 update (2026-12-16): guests use order code + phone; signed-in customers view only their own orders. Staff do not issue serials. The earlier serial description is historical.
Quét mã đơn tại `/Admin/ScanOrder`: quản trị viên và nhân viên bán hàng được xem và đối chiếu mã; khách hàng không được truy cập. PNG `/Orders/OrderQr/{id}` chỉ chủ đơn hoặc BackOffice được tải; người khác nhận 404.

## Theo dõi đơn và bảo hành (2026-12-16)

Vận chuyển bàn giao cho đơn vị bên thứ ba (ví dụ VNPost, Viettel Post); hệ thống chỉ ghi nhận trạng thái đơn, KHÔNG tích hợp API của hãng vận chuyển. Trang theo dõi đơn công khai đã gỡ: `GET /OrderTracking` chuyển hướng tới `/Orders/History` (khách vãng lai bị chuyển sang `/Account/Login` rồi quay lại lịch sử đơn; chỉ khách hàng đã đăng nhập mới xem được đơn của mình). Tra cứu bảo hành công khai tại `/Warranty` giữ nguyên bằng mã đơn + SĐT vì chỉ hiện tên túi, số lượng, hạn và thời gian còn lại. Chatbot (`ChatApiController`) yêu cầu `[Authorize]` ở cấp controller và chỉ đọc đơn của đúng chủ đơn đang đăng nhập.
