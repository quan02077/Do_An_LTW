# Hướng dẫn đóng góp

Tài liệu này mô tả cách làm phù hợp với dấu vết Git/PR hiện có. Người đóng góp cần xác nhận quy trình review thực tế với nhóm trước khi gộp.

1. Tạo nhánh riêng từ `main`. Lịch sử có nhánh `feature/*`, `fix/*`, `feat/*`, `chore/*` và `<user>/<topic>`; dùng tên ngắn mô tả công việc.
2. Commit thay đổi theo phần việc. Các tiền tố đã xuất hiện gồm `feat`, `fix`, `perf`, `docs`, `ci`, `test`, `chore`. Viết thông điệp rõ chức năng hoặc lỗi.
3. Chạy `dotnet test DoAnLTW/DoAnLTW.sln` trước khi mở PR. Nếu cần LocalDB hay cấu hình riêng và chưa chạy được, ghi nguyên nhân trong PR thay vì công bố test đã qua.
4. Mở PR vào `main`, mô tả thay đổi, cách kiểm tra và phần chưa kiểm tra. PR #41 là ví dụ ghi cách giải xung đột và sửa test; PR #59, #60 ghi kiểm tra liên quan ảnh.
5. Đề nghị thành viên xem PR. PR #52–#55 ghi việc thử workflow kami review rồi chuyển sang bot trên Orca; cần kiểm tra trạng thái bot hiện tại ngoài repo. Dữ liệu `reviews` của một số PR không có review GitHub, vì vậy không coi review GitHub là điều kiện đã được xác minh cho mọi lần gộp.
6. Gộp qua PR sau khi giải quyết xung đột và kiểm tra. Lịch sử có cả merge commit lẫn commit dạng squash; chọn cách gộp theo người phụ trách repo thay vì giả định chỉ dùng một kiểu.

Không đưa `appsettings.json` chứa chuỗi kết nối cá nhân, mật khẩu, token hoặc khóa API vào commit. Dùng user secrets hoặc biến môi trường cho khóa chatbot theo `Services/Chatbot/ChatbotOptions.cs`; không ghi giá trị bí mật vào PR hay tài liệu. Kiểm tra `git status` và `git diff` trước khi commit.

Nguồn đối chiếu: `git log --all`, `git branch -r`, danh sách PR từ `gh pr list --state all`, PR #41, #52–#55, #59–#60 và mã cấu hình chatbot.
