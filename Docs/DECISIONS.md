# Nhật ký quyết định kỹ thuật

Các mục dưới đây mô tả quyết định có dấu vết trong mã hoặc PR; không đại diện cho biên bản thảo luận của nhóm. Nguồn PR có thể tra bằng số PR trong kho GitHub.

## 1. Bỏ workflow GitHub Actions cho kami review

- **Bối cảnh:** Workflow đã thêm ở PR #52, rồi bổ sung nhánh bỏ qua khi thiếu khóa Anthropic ở PR #53.
- **Quyết định:** Xóa workflow và ghi rằng kami review chuyển sang chạy trên Orca.
- **Lý do:** Mô tả PR #55 cho biết không cần workflow GitHub Actions dùng khóa nữa.
- **Hệ quả:** Không còn workflow kami review trong GitHub Actions; quy trình review trên Orca phụ thuộc vào cấu hình bên ngoài repo, chưa xác minh trạng thái vận hành hiện tại.
- **Nguồn:** PR #52, #53, #55; commit `0dc8c94`.

## 2. Phục vụ WebP theo nội dung yêu cầu

- **Bối cảnh:** URL ảnh `.png` đã xuất hiện trong dữ liệu và view.
- **Quyết định:** `WebpNegotiationMiddleware` phục vụ `.webp` khi trình duyệt chấp nhận, giữ URL và PNG dự phòng.
- **Lý do:** Tránh đổi đường dẫn trong DB, seed và view khi tối ưu ảnh.
- **Hệ quả:** Có hai biến thể tài nguyên, phản hồi cần `Vary: Accept`.
- **Nguồn:** PR #59; `Middleware/WebpNegotiationMiddleware.cs`.

## 3. Bỏ lazy loading ở vùng ảnh tự chuyển

- **Bối cảnh:** PR #59 thêm lazy loading cho nhiều ảnh.
- **Quyết định:** Bỏ `loading="lazy"` ở băng chuyền sản phẩm và hero slider, giữ ở lưới tĩnh.
- **Lý do:** Mô tả PR #60 ghi nhận ảnh ở slide xa có thể hiện trễ hoặc để ô trống.
- **Hệ quả:** Ảnh của hai vùng tự chuyển được nạp sớm hơn.
- **Nguồn:** PR #59, #60.

## 4. Ưu tiên chiến dịch khuyến mãi trước banner ngày lễ

- **Bối cảnh:** Trang chủ có chiến dịch và banner ngày lễ.
- **Quyết định:** Dùng banner chiến dịch khi đang hoạt động hoặc sắp bắt đầu trong 14 ngày; nếu không, chọn banner ngày lễ.
- **Lý do:** Thứ tự ưu tiên được thể hiện trực tiếp trong nhánh chọn banner; chưa có biên bản giải thích thêm.
- **Hệ quả:** Banner ngày lễ có thể không hiển thị khi chiến dịch đủ điều kiện.
- **Nguồn:** `Services/PromotionBannerService.cs`, dòng chọn `campaignBanner` và `SelectHoliday`.

## 5. Giải xung đột khi gộp tra cứu đơn

- **Bối cảnh:** PR #41 gộp phần tra cứu đơn của Quân từ nhánh `feat/mo-rong-moi`.
- **Quyết định:** Ở `Views/Orders/History.cshtml`, giữ các `@using` của main và thêm CSS của nhánh mới; ở `wwwroot/css/site.css`, giữ cả stepper và footer.
- **Lý do:** Hai nhánh cùng sửa các vùng đó và mỗi phần phục vụ chức năng riêng.
- **Hệ quả:** Bảo toàn giao diện tiến trình đơn và footer mới. PR còn sửa fixture của hai bài test tra cứu đơn.
- **Nguồn:** Mô tả PR #41.

## Bài học có chứng cứ

- PR #52–#55 cho thấy workflow phụ thuộc khóa cần xử lý trường hợp thiếu khóa trước khi dựa vào nó; PR #55 chuyển cơ chế review sang Orca. Trạng thái bot hiện tại cần kiểm tra ngoài repo.
- PR #59–#60 cho thấy lazy loading cần kiểm tra theo hành vi từng vùng ảnh, đặc biệt vùng tự chuyển.
- PR #41 cho thấy khi gộp nhánh cần giữ phần có chức năng ở cả hai phía và chạy lại test liên quan.

## Mẫu bổ sung

<!-- TODO: nhóm điền khi có quyết định thật và nguồn kiểm chứng -->

| Bối cảnh | Quyết định | Lý do | Hệ quả | Nguồn PR/commit |
|---|---|---|---|---|
|  |  |  |  |  |
