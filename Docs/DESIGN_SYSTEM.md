# Hệ thống giao diện hiện có

Đây là bảng rút từ CSS và layout đang dùng, không phải bộ token thiết kế hoàn chỉnh.

| Phạm vi | Màu / biến trong mã |
| --- | --- |
| Nền trang khách `stylesMain.css` | `--bg-page: #fafafa`, `--bg-surface: #ffffff` |
| Chữ và viền khách | `--color-text: #18181b`, `--color-muted: #71717a`, `--color-border: #e4e4e7` |
| Sale và nền tối | `--color-sale: #b91c1c`, `--color-dark: #121214` |
| CSS gốc `style.css` | `--Main: #2275fc`, `--Style: #FF5200`, `--Body-Text: #575864` |
| Admin `admin.css` | `--Main: #18181b`, `--Body-Text: #52525b`, `--Input: #f4f4f5`, `--Stroke: #e4e4e7` |

`stylesMain.css` và `admin.css` dùng Oswald cho heading, Josefin Sans cho body; `style.css` có các vùng dùng Inter. Layout khách `Views/Shared/_Layout_user.cshtml` và admin `Areas/Admin/Views/Shared/_Layout_admin.cshtml` tải các stylesheet riêng, cùng dựa trên lớp Bootstrap và CSS tùy biến. `admin.css` ghi đè các biến `--bs-primary`, `--bs-link-color` bằng tông đen. Các nút, card, form, bảng và ô số lượng nhận quy tắc từ Bootstrap và các selector tùy biến trong `style.css`, `stylesMain.css`, `site.css`, `admin.css`.

## Responsive và chuyển động

Breakpoint có thật: `site.css` tại min-width 768px và max-width 767.98px; `stylesMain.css` tại max-width 575.98px, 576px và min-width 1200px; `style.css` tại max-width 991px, min-width 992px, max-width 1700px. `stylesMain.css` còn xử lý `prefers-reduced-motion: reduce` và `pointer: coarse`.

## Trạng thái và thành phần dùng lại

`Views/Shared/Error.cshtml` là view lỗi chung. `Views/Shared/_ValidationScriptsPartial.cshtml` hỗ trợ validation phía client; các view biểu mẫu dùng validation của MVC. `Views/Shared/_OrderCard.cshtml` và `_ProductTags.cshtml` là partial tái sử dụng; `CartSummary`, `VipBadge`, `Menu`, `FlashSaleBanner` là ViewComponent. Các màn hình giỏ hàng, danh mục, đơn hàng và chat có CSS riêng trong `wwwroot/css/`; cần kiểm tra trực quan các trạng thái loading/empty/success trên từng màn hình trước khi gọi đây là quy chuẩn chung.

## Khoảng trống đã biết

Trang 404 tại `Views/Home/NotFound.cshtml` dùng layout khách, nút về trang chủ và danh mục, hiển thị khi điều hướng HTML tới URL không tồn tại. `Error.cshtml` vẫn là view lỗi 500. Chưa có tài liệu token thiết kế độc lập hoặc ảnh chụp màn hình đã được nhóm xác minh.

<!-- TODO: nhóm bổ sung ảnh chụp thật vào docs/img/design-*.png và ghi chú thiết bị, kích thước màn hình. -->
