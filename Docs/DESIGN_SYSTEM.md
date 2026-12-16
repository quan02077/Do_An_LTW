# Hệ thống giao diện hiện có

Giao diện BaSau dùng nền sáng, chữ đậm, màu đỏ cho điểm nhấn và nút góc vuông. Trang khách và khu quản trị dùng layout riêng. Bảng dưới ghi màu, kiểu chữ và ảnh thật ở các cỡ màn hình.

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

## Trang lỗi và ảnh trên từng màn hình

Trang 404 tại `Views/Home/NotFound.cshtml` dùng layout khách, nút về trang chủ và danh mục, hiển thị khi điều hướng HTML tới URL không tồn tại. `Error.cshtml` vẫn là view lỗi 500. Các ảnh dưới đây chụp trên Chrome, bản local 64aae8d, với dữ liệu demo.

| Màn hình | Minh chứng |
| --- | --- |
| Danh mục khách | [390 px](minh-chung/catalog-390.png) · [768 px](minh-chung/catalog-768.png) · [1280 px](minh-chung/catalog-1280.png) |
| Form thêm loại túi trong Admin | [768 px](minh-chung/admin-form-768.png) |
| Thông báo lỗi khi bỏ trống form đăng nhập | [Kiểm tra trên trình duyệt](minh-chung/login-client.png) · [Phản hồi máy chủ](minh-chung/login-server.png) |
