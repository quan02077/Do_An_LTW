# Phân quyền tài khoản

| Nhóm người dùng | Dữ liệu xác định | Quyền chính |
| --- | --- | --- |
| Khách hàng thường | `TaiKhoan.vaiTro = Khách hàng`, `KhachHang.isVip = false` | Giỏ hàng, checkout, lịch sử và hủy đơn của mình, chat hỗ trợ |
| Khách VIP | `TaiKhoan.vaiTro = Khách hàng`, `KhachHang.isVip = true` | Quyền khách hàng và giảm thêm 5% lúc checkout |
| Nhân viên bán hàng | `TaiKhoan.vaiTro = Nhân viên bán hàng` | Khu quản trị bán hàng: sản phẩm, danh mục, khuyến mãi, đơn hàng, chat hỗ trợ |
| Quản trị viên | `TaiKhoan.vaiTro = Quản trị viên` | Toàn bộ quyền nhân viên và quản lý quyền nhân viên/VIP tại `/Admin/RoleManagement` |

Tài khoản mới đăng ký luôn là khách thường. Quản trị viên có thể cấp hoặc thu hồi quyền nhân viên cho tài khoản đã đăng ký, cấp hoặc thu hồi VIP cho khách hàng. Khi cấp quyền nhân viên, trạng thái VIP được xóa; khi thu hồi quyền nhân viên, hồ sơ khách và giỏ hàng được giữ hoặc tạo nếu chưa có. Quyền trong cookie được đồng bộ với CSDL ở mỗi request để việc thu hồi có hiệu lực ngay.

Migration `20261130120000_SplitBackOfficeRoles` đổi tài khoản `admin` cũ thành quản trị viên và các tài khoản `Người bán` khác thành nhân viên. Môi trường Development tự chạy migration khi khởi động; môi trường khác cần chạy `dotnet ef database update` khi triển khai.
