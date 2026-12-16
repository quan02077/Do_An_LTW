# Làm việc chung trên GitHub

Mỗi người làm trên nhánh riêng, chạy test rồi mở PR vào `main` để nhóm xem trước khi gộp.

1. Tạo nhánh từ `main` và đặt tên theo việc đang làm, chẳng hạn `feature/thanh-toan-qr` hoặc `fix/sua-loi-form`.
2. Kiểm tra `git status` và `git diff`. Chia commit theo đầu việc và ghi rõ đã sửa gì.
3. Chạy `dotnet test DoAnLTW/DoAnLTW.sln`. Ghi phần đã kiểm tra và phần còn cần chạy trong PR.
4. Nhờ một thành viên xem PR. Nếu có xung đột, ghi quyết định và chạy lại test liên quan rồi mới gộp. [Ví dụ gộp phần tra cứu đơn](https://github.com/quan02077/Do_An_LTW/pull/41)
5. Đặt mật khẩu, chuỗi kết nối cá nhân và khóa API trong user secrets hoặc biến môi trường riêng của máy.

## Minh chứng nhánh và pull request

Danh sách nhánh chụp từ lệnh Git, gồm main, feature, feat và nhánh sửa biểu mẫu. PR #64 ghi nhận thay đổi kiểm tra biểu mẫu và tách banner. Khi chọn PR làm minh chứng review, mở mục Reviews hoặc Conversation và lưu phản hồi review có người thực hiện. [Ảnh danh sách nhánh](Docs/minh-chung/git-branches.png) · [PR #64](https://github.com/quan02077/Do_An_LTW/pull/64)
