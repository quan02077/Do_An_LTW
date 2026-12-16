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

## Form quản trị (`.bs-form`)

Form Admin mới dùng `.bs-form` thay cho `form-style-1` (lớp cũ ép ô đầu tiên của mỗi hàng thành cột 300px nên nhãn bị bóp xuống dòng từng chữ). Quy ước trong `wwwroot/css/admin.css`:

- Chia khối bằng `<fieldset class="bs-section">` + `<legend class="bs-section-title">` + `.bs-section-desc`; lưới `.bs-grid.cols-2` / `.cols-3` (desktop), 1 cột dưới 768px.
- Mỗi ô là `.bs-field`: `label.bs-label` (nhãn trên) → ô nhập → `.bs-hint` (gợi ý xám `#52525b`) → `span.bs-error` (lỗi đỏ `#b91c1c`, ẩn khi rỗng). Cả hai tương phản AA trên nền trắng.
- Ô nhập có `aria-describedby="<Tên>-hint <Tên>-err"`; span validation đặt `id="<Tên>-err"`. Focus dùng viền `outline` 2px đen.
- Đang áp dụng cho Khuyến mãi (Thêm/Sửa + `_ProductPicker`). Các form Sản phẩm, Danh mục còn `form-style-1` (nhãn trái, chưa bị bóp chữ); form Trả góp có bố cục riêng, chưa gặp lỗi tương tự (form Phí vận chuyển và Cấu hình đã gỡ ở PR #108).

## Thông báo validate tiếng Việt

`wwwroot/js/validation-vi.js` ghi đè `$.validator.messages` (required, min, max, range, minlength, maxlength, email, number, digits, date, url, equalTo, remote, pattern...). File được nạp ngay sau `jquery.validate` trong `Views/Shared/_ValidationScriptsPartial.cshtml` nên áp dụng cho cả khách và Admin. Thông báo server gắn qua `data-val-*` vẫn được ưu tiên.

## Trang lỗi và ảnh trên từng màn hình

Trang 404 tại `Views/Home/NotFound.cshtml` dùng layout khách, nút về trang chủ và danh mục, hiển thị khi điều hướng HTML tới URL không tồn tại. `Error.cshtml` vẫn là view lỗi 500. Các ảnh dưới đây chụp trên Chrome, bản local 64aae8d, với dữ liệu demo.

| Màn hình | Minh chứng |
| --- | --- |
| Danh mục khách | [390 px](minh-chung/catalog-390.png) · [768 px](minh-chung/catalog-768.png) · [1280 px](minh-chung/catalog-1280.png) |
| Form thêm loại túi trong Admin | [768 px](minh-chung/admin-form-768.png) |
| Thông báo lỗi khi bỏ trống form đăng nhập | [Kiểm tra trên trình duyệt](minh-chung/login-client.png) · [Phản hồi máy chủ](minh-chung/login-server.png) |

## Nút bấm toàn site

`wwwroot/css/buttons.css` được nạp cuối ở layout khách và Admin. Cả ba cỡ có góc vuông (`--btn-radius: 0`), viền 1px, icon và chữ căn giữa. SM cao 32px, MD cao 44px, LG cao 52px. Màu chính đen, danger đỏ, outline trắng có viền, ghost trong suốt. MD/LG đáp ứng vùng chạm tối thiểu 44px trên điện thoại.

| Nút / trang | Trước | Sau |
| --- | --- | --- |
| Thêm giỏ / Chi tiết, thanh toán / Giỏ và Checkout, gửi form chính | Bootstrap/utility và CSS riêng, cao không đồng nhất | LG 52px, đầy chiều ngang khối |
| Yêu thích, so sánh / Chi tiết | Nút đỏ nhỏ lệch trái, nút so sánh khác cao | MD 44px, lưới hai cột đều nhau |
| Giảm/tăng và ô số lượng / Chi tiết, Giỏ | Nút nhỏ và ô nhập khác chiều cao | MD 44px, nút icon vuông 44px |
| Tìm kiếm, đăng nhập, đăng ký, khôi phục tài khoản, lưu hồ sơ / khách | Padding và font riêng từng form | MD 44px hoặc LG 52px với hành động chính |
| Thao tác trong thẻ sản phẩm, flash sale, bảng Admin, so sánh | Nhiều kích thước tùy vùng | SM 32px; nhóm cùng hàng dùng cùng cỡ |
| Thanh tiện ích header, phân trang, menu, thông báo, chat, modal | Link/button tự đặt tên có chiều cao và góc khác nhau | SM 32px cho tiện ích/chip, MD 44px cho phân trang/menu, LG 52px cho chat FAB |
| Huy hiệu xoay 360° / Trang chủ | Cao khoảng 31,8px | SM 32px |

Giữ nguyên `id`, `name`, `asp-*` và selector JS khi thay class. Thanh tiện ích trên điện thoại cuộn ngang, không ngắt chữ từng ký tự.

## Chuẩn kích thước khu Admin

Khối "CHUẨN KÍCH THƯỚC KHU QUẢN TRỊ" cuối `wwwroot/css/admin.css` đặt biến dùng chung: `--adm-control-h` (= nút MD, 44px), `--adm-control-h-sm` (= nút SM, 32px), `--adm-badge-h` 26px, `--adm-thumb` 56px. Khu Admin có `zoom: 90%` (custom.css) nên đo trên trình duyệt ra 39,6px và 28,8px.

| Thành phần | Trước | Sau |
| --- | --- | --- |
| Ô nhập một dòng (input) | Cao 50px (padding 14px của template) | 44px, bằng nút MD |
| Select | 44px, riêng select lọc đơn hàng chỉ 25px do cỡ chữ 10px | 44px, chữ 14px |
| Thanh lọc (ô tìm + nút Tìm/Lọc) | Ô nhập 50px cạnh nút 44px, lệch hàng | Cùng 44px |
| Nhãn trạng thái (badge) | 18 đến 22px tùy trang | Tối thiểu 26px, nhãn dài tự xuống dòng |
| Nhóm radio (Nhãn nổi bật ở form sản phẩm) | Select | Ô radio cao 44px (`.adm-radio`), xếp dọc dưới 576px |
| Ảnh nhỏ sản phẩm | 56px (bảng) và 70px (danh sách) | Khung vuông 56px |
| Bảng | `custom.css` ép `.table-striped` rộng 1200px, `.table-all-user` 1260px, cột 2 rộng 250px: cắt cột cuối ở 1280px; `.table-bordered` line-height 32px làm dòng đơn hàng cao 112px | Sàn 640px (cuộn ngang trong `.table-responsive` khi màn hẹp), line-height 1.5 |
| Thẻ thống kê trang tổng quan | Cao bằng nhau nhờ `h-100` | Giữ, thêm `display: flex` ở cột để chắc chắn cao đều trong mọi hàng |
