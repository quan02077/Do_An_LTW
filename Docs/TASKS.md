# Phân công và tiến độ

Đối chiếu 2026-12-15. Nguồn: `git fetch origin`, `git log origin/main --oneline`, `gh pr list --repo quan02077/Do_An_LTW --state all --limit 300 --json number,title,author,mergedAt,mergedBy,headRefName` và nội dung PR. Bảng ghi phần việc có bằng chứng từ PR đã gộp, không phải toàn bộ đóng góp. Ngày là ngày merge theo UTC. Tên hiển thị GitHub cần thành viên xác nhận danh tính. Cột "Người đứng PR" là người mở PR, không nhất thiết là người viết mã (một số PR do công cụ AI hỗ trợ, xem [CREDITS.md](CREDITS.md)).

| Module / chức năng | Người đứng PR | Trạng thái | Ngày merge (UTC) | Nguồn |
|---|---|---|---|---|
| Quản lý đơn hàng | Quan Nguyen (`quan02077`) | Đã gộp | 2026-11-18 | PR #1 |
| CRUD khuyến mãi Admin | `nguyhaonhien123-lab` | Đã gộp | 2026-11-18 | PR #2 |
| Bảo mật tài khoản Admin, giỏ hàng | Trịnh Hữu Kiến Quốc (`quoczai22`) | Đã gộp | 2026-11-20 | PR #7, #11 |
| Khuyến mãi, menu, dashboard, SignalR, chatbot | Trịnh Hữu Kiến Quốc (`quoczai22`) | Đã gộp | 2026-11-20 | PR #16 |
| Tiến trình đơn, email, đặt lại mật khẩu, VIP và bảo hành | Quan Nguyen (`quan02077`) | Đã gộp | 2026-11-25 đến 2026-11-30 | PR #18, #22, #26 |
| Chat nhân viên và trạng thái trực tuyến | Trịnh Hữu Kiến Quốc (`quoczai22`) | Đã gộp | 2026-11-25 | PR #20, #21 |
| Tra cứu đơn hàng và thẻ đơn dùng chung | Trịnh Hữu Kiến Quốc gộp phần của Quân | Đã gộp | 2026-11-30 | PR #41 |
| Lịch ngày lễ, banner, cache CSDL | Trịnh Hữu Kiến Quốc (`quoczai22`) | Đã gộp | 2026-12-02 đến 2026-12-12 | PR #46, #48, #50, #62, #65 |
| Tối ưu GLB, ảnh, cache và tải trang | Trịnh Hữu Kiến Quốc (`quoczai22`) | Đã gộp | 2026-12-08 đến 2026-12-12 | PR #49, #51, #56, #58, #59, #60 |
| Thanh toán VietQR | Quan Nguyen (`quan02077`) | Đã gộp | 2026-12-12 | PR #61 |
| Refactor catalog, checkout và sửa biểu mẫu | Quan Nguyen (`quan02077`) | Đã gộp | 2026-12-12 | PR #63, #64 |
| Sửa lỗi múi giờ, banner, HTML-encode email | Quan Nguyen (`quan02077`) | Đã gộp | 2026-12-11 | PR #57 |
| Tài liệu kiến trúc/API/hiệu năng; trang 404, Swagger cho `/api/` | Trịnh Hữu Kiến Quốc (`quoczai22`) | Đã gộp | 2026-12-12 | PR #66, #67 |
| Chatbot, đánh giá, thống kê Admin, xử lý đua dữ liệu và cache API ngoài | `quoczai22` | Đã gộp | 2026-12-12 | PR #68–#72 |
| QA, tính năng mở rộng F/G, dữ liệu demo | `quoczai22` | Đã gộp | 2026-12-13 | PR #73–#77 |
| Validation, migration, UX Admin/mobile | `quoczai22` | Đã gộp | 2026-12-13 | PR #78–#89 |
| README/deploy, REST API v1, sửa API sau review, đo hiệu năng | `quoczai22` | Đã gộp | 2026-12-13 | PR #90–#93 |
| Tài liệu demo/AI, cấu hình giả, CI build/test và E2E; công cụ video thêm rồi gỡ | `quoczai22` | Đã gộp | 2026-12-15 | PR #94–#101 |
| Demo quick-login, tài liệu Azure, xuất CSV đơn hàng Admin | `quoczai22` | Đã gộp | 2026-12-15 | PR #102–#104 |

Các mục từng ghi “chưa gộp” ngày 2026-12-13 đã vào `origin/main` qua PR #68–#104 (`git log origin/main --oneline`). Phần lớn PR gần đây đứng tên `quoczai22`, gồm cả việc có hỗ trợ từ công cụ AI/worker được công khai trong [AI_USAGE.md](AI_USAGE.md); tài khoản đứng PR và tác giả Git không chứng minh ai trực tiếp viết từng phần.

## Kế hoạch sprint để nhóm cập nhật

**NHÓM ĐIỀN:** từng dòng sprint dưới đây (mục tiêu, người phụ trách thật, ngày bắt đầu/hạn, minh chứng). Không có dữ liệu sprint trong repo nên khung được giữ trống; bảng module phía trên là phần duy nhất suy từ Git/PR.

| Sprint / giai đoạn | Mục tiêu | Người phụ trách | Bắt đầu | Hạn hoàn thành | Trạng thái | Minh chứng |
|---|---|---|---|---|---|---|
|  |  |  |  |  |  |  |

2026-12-16: removed `SerialTui` and switched warranty to order code + phone; inventory ledger and receiving remain.
