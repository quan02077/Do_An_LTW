# Kami review

Workflow `kami-review` chạy khi PR vào `main` được mở, mở lại, chuyển sang sẵn sàng review hoặc có commit mới, kể cả PR thêm hoặc sửa chính workflow này. Job `kami-gate` kiểm tra secret trước: nếu thiếu `ANTHROPIC_API_KEY`, job `kami-review` bị bỏ qua (skipped), check không thất bại và không chặn merge. Khi có khóa, workflow lấy diff văn bản bằng `gh pr diff`, bỏ ảnh, file nhị phân và file lock, giới hạn 60.000 ký tự, rồi gửi tới Anthropic. Kết quả ngắn bằng tiếng Việt được cập nhật trong một bình luận có marker `<!-- kami-review -->`. Check thành công khi verdict là `ok`; `needs_changes`, lỗi API hoặc JSON sai vẫn làm check thất bại. Email gồm trạng thái tiếng Việt, tóm tắt và chi tiết issues nếu có; email được gửi mỗi lần review chạy nếu cấu hình SMTP đầy đủ, còn thiếu secret email thì bỏ qua.

## Secrets cần tạo

Trong **Settings → Secrets and variables → Actions**, tạo: `ANTHROPIC_API_KEY`, `SMTP_SERVER`, `SMTP_PORT`, `SMTP_USERNAME`, `SMTP_PASSWORD`, `MAIL_TO`, `MAIL_FROM`. Không ghi giá trị hay địa chỉ email vào repository. PR từ fork không nhận repository secrets theo cơ chế GitHub, nên job review bị bỏ qua và không chặn merge.

## Bảo vệ nhánh

Nếu muốn ép review trước khi merge, tạo `ANTHROPIC_API_KEY`, rồi vào **Settings → Branches → Add branch protection rule** cho `main`; bật **Require status checks to pass before merging** và chọn check `kami-review` sau khi workflow đã chạy ít nhất một lần. Khi có khóa, verdict `ok` mới cho check thành công; verdict `needs_changes` hoặc lỗi review làm check thất bại. Required check bị skipped vẫn được coi là đạt, nên cần duy trì khóa nếu muốn bắt buộc review trên PR đủ điều kiện nhận secret. Nên bật yêu cầu nhánh cập nhật trước khi merge. Branch protection cần được chủ repo cấu hình trên GitHub; file workflow không tự bật quy tắc này.

## Kiểm thử

Đã kiểm tra luồng review tự động bằng một PR nhỏ sau khi tạo secret `ANTHROPIC_API_KEY`: job `kami-gate` cho phép chạy, `kami-review` đăng bình luận tiếng Việt và đặt kết quả check theo verdict.
