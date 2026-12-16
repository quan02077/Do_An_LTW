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
| `/CustomDesign/*` (yêu cầu của tôi) | Đăng nhập | Chỉ yêu cầu/ảnh của mình | Bị chặn | Bị chặn |
| `/Admin/CustomDesign/*` | Đăng nhập | Bị chặn | Xem, báo giá, hoàn tất | Xem, báo giá, hoàn tất |

| Đường dẫn | Khách vãng lai | Khách hàng / VIP | Nhân viên | Quản trị viên |
| --- | --- | --- | --- | --- |
| `GET /Wishlist`, `POST /Wishlist/Toggle` (yêu thích) | Chuyển tới đăng nhập | Có, chỉ dữ liệu của mình | Không (bị `KhachHangOnly` chặn) | Không (như nhân viên) |
| `POST /Wishlist/ReviewUpsert` (gửi/sửa đánh giá) | Chuyển tới đăng nhập | Có, chỉ khi đã có đơn **Hoàn tất** chứa sản phẩm đó | Không | Không |
| `POST /Wishlist/ReviewDelete` | Chuyển tới đăng nhập | Chỉ xóa đánh giá của chính mình | Không | Không |
| `GET /Admin/Review`, `POST /Admin/Review/Delete` | Chuyển tới đăng nhập | Bị từ chối | Xem và xóa mọi đánh giá | Xem và xóa mọi đánh giá |
| `GET /Admin/Home` (thống kê 7/30/90 ngày), `GET /Admin/Home/RevenueCsv` (tải CSV doanh thu) | Chuyển tới đăng nhập | Bị từ chối | Có | Có |
| `POST /api/chat`, `POST /api/chat/handoff` | 401 | Có (đăng nhập, anti-forgery, rate limit) | Có (đăng nhập) | Có (đăng nhập) |

Mọi controller trong Area Admin kế thừa `AdminBaseController` với `[Authorize(Roles = Roles.BackOffice)]`, nên Nhân viên và Quản trị viên có cùng quyền với `/Admin/Review` và `/Admin/Home`; riêng `/Admin/RoleManagement` dành cho Quản trị viên. Cột "Bị từ chối" suy từ thuộc tính `[Authorize]` trong mã; nhóm chưa ghi kết quả kiểm thử thủ công cho từng ô.

Tài khoản mới đăng ký luôn là khách thường. Quản trị viên có thể cấp hoặc thu hồi quyền nhân viên cho tài khoản đã đăng ký, cấp hoặc thu hồi VIP cho khách hàng. Khi cấp quyền nhân viên, trạng thái VIP được xóa; khi thu hồi quyền nhân viên, hồ sơ khách và giỏ hàng được giữ hoặc tạo nếu chưa có.

**Khi đổi vai trò hoặc mật khẩu:** Hệ thống tăng `PhienQuyen`. Yêu cầu HTTP tiếp theo kiểm tra lại cookie và từ chối phiên cũ. Thao tác gửi chat của nhân viên kiểm tra lại quyền. Việc kết nối SignalR đã mở còn nhận dữ liệu sau khi bị gỡ quyền cần thử riêng. [Kiến trúc](ARCHITECTURE.md)

Migration `20261130120000_SplitBackOfficeRoles` đổi tài khoản `admin` cũ thành quản trị viên và các tài khoản `Người bán` khác thành nhân viên. Môi trường Development tự chạy migration khi khởi động; môi trường khác cần chạy `dotnet ef database update` khi triển khai.
## Kho

Quản trị viên và nhân viên được xem lịch sử tồn, xuất CSV và lập phiếu nhập tại `/Admin/Inventory`. Chỉ quản trị viên sửa ngưỡng cảnh báo tồn thấp trong cấu hình cửa hàng.
## Bảo hành

Khách vãng lai tra cứu tình trạng bằng serial; khách đăng nhập xem toàn bộ serial của đơn mình; nhân viên và quản trị viên cấp serial gián tiếp khi hoàn tất đơn. Chỉ quản trị viên sửa số tháng bảo hành ở cấu hình cửa hàng.
