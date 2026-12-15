"""Data-only demo storyboard. Never put credentials in this file."""
from dataclasses import dataclass


@dataclass(frozen=True)
class Scene:
    key: str
    title: str
    narration: str
    role: str
    actions: tuple[tuple[str, str], ...]


SCENES = (
    Scene("shop", "Khách mua hàng", "Khách xem danh mục túi xách, mở sản phẩm và kiểm tra giỏ hàng.", "customer", (("goto", "/Catalog"), ("click", "a[href*='/Catalog/Detail']"), ("goto", "/Cart"))),
    Scene("admin", "Quản trị đơn hàng và báo cáo", "Nhân viên xem danh sách đơn hàng và bảng tổng hợp kinh doanh.", "admin", (("goto", "/Admin/AdminOrder"), ("goto", "/Admin/Home"))),
    Scene("access", "Kiểm tra phân quyền và biểu mẫu", "Trang quản trị yêu cầu quyền phù hợp. Biểu mẫu đăng ký kiểm tra dữ liệu trước khi gửi.", "anonymous", (("goto", "/Admin/Home"), ("goto", "/Account/Register"), ("click", "button[type=submit]"))),
)
