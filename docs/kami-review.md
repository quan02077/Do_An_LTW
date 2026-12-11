# Kami review

Workflow `kami-review` chạy khi PR vào `main` được mở, mở lại, chuyển sang sẵn sàng review hoặc có commit mới, kể cả PR thêm hoặc sửa chính workflow này. Workflow lấy diff văn bản bằng `gh pr diff`, bỏ ảnh, file nhị phân và file lock, giới hạn 60.000 ký tự, rồi gửi tới Anthropic. Kết quả ngắn bằng tiếng Việt được cập nhật trong một bình luận có marker `<!-- kami-review -->`. Check thành công khi verdict là `ok`; `needs_changes`, lỗi API, JSON sai hoặc thiếu khóa API đều làm check thất bại. Vì vậy check của PR thêm workflow cũng sẽ thất bại nếu chưa có `ANTHROPIC_API_KEY`. Email gồm trạng thái tiếng Việt, tóm tắt và chi tiết issues nếu có; email được gửi mỗi lần chạy nếu cấu hình SMTP đầy đủ, còn thiếu secret email thì bỏ qua.

## Secrets cần tạo

Trong **Settings → Secrets and variables → Actions**, tạo: `ANTHROPIC_API_KEY`, `SMTP_SERVER`, `SMTP_PORT`, `SMTP_USERNAME`, `SMTP_PASSWORD`, `MAIL_TO`, `MAIL_FROM`. Không ghi giá trị hay địa chỉ email vào repository. PR từ fork không nhận repository secrets theo cơ chế GitHub, nên check sẽ báo chưa cấu hình và thất bại.

## Bảo vệ nhánh

Vào **Settings → Branches → Add branch protection rule** cho `main`; bật **Require status checks to pass before merging** và chọn check `kami-review` sau khi workflow đã chạy ít nhất một lần. Nên bật yêu cầu nhánh cập nhật trước khi merge. Branch protection cần được chủ repo cấu hình trên GitHub; file workflow không tự bật quy tắc này.
