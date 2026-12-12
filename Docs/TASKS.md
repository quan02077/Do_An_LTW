# Phân công và tiến độ

Nguồn: `gh pr list --state all --limit 200 --json number,title,author,mergedAt,headRefName` và nội dung PR. Bảng ghi phần việc có bằng chứng từ PR đã gộp, không phải toàn bộ đóng góp. Ngày là ngày merge theo UTC. Tên hiển thị GitHub cần thành viên xác nhận danh tính. Cột "Người đứng PR" là người mở PR, không nhất thiết là người viết mã (một số PR do công cụ AI hỗ trợ, xem [CREDITS.md](CREDITS.md)).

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

### Phần đã commit nhưng chưa gộp vào `main` (nhánh tích hợp, tính đến 2026-12-13)

Nguồn: `git log main..HEAD --no-merges` (19 commit, tất cả có tác giả Git `quoczai22`; cột tác giả chỉ là tên commit, không nói ai viết phần nào). Chưa có số PR vì chưa gộp.

| Module / chức năng | Trạng thái | Ngày commit | Nguồn (commit) |
|---|---|---|---|
| Chatbot nghiệp vụ, chuyển nhân viên có ngữ cảnh, chặn lạc đề, ràng buộc dữ liệu gửi LLM | Chưa gộp | 2026-12-12 đến 2026-12-13 | `07ee104`, `0a42417`, `554134f`, `8469f9b`, `8ca20cb`, `bc993d1` |
| Lịch sử chat theo tài khoản (giao diện) | Chưa gộp | 2026-12-12 | `34079c8` |
| Đánh giá sản phẩm, yêu thích, dữ liệu demo | Chưa gộp | 2026-12-12 | `cafbba5`, `3b4c000` |
| Thống kê doanh thu Admin, phân trang | Chưa gộp | 2026-12-12 | `2412ad4` |
| Kiểm thử đồng thời tồn kho, bố cục di động | Chưa gộp | 2026-12-12 | `a992930` |
| Header bảo mật, giờ VN, CSV guard, sửa lỗi rà soát | Chưa gộp | 2026-12-13 | `7bceaeb`, `39ea81c` |
| Đồng bộ tài liệu và dọn repo | Chưa gộp | 2026-12-13 | commit `docs(...)`/`chore:` trên nhánh `quoczai22/docs-final` |

## Kế hoạch sprint để nhóm cập nhật

**NHÓM ĐIỀN:** từng dòng sprint dưới đây (mục tiêu, người phụ trách thật, ngày bắt đầu/hạn, minh chứng). Không có dữ liệu sprint trong repo nên khung được giữ trống; bảng module phía trên là phần duy nhất suy từ Git/PR.

| Sprint / giai đoạn | Mục tiêu | Người phụ trách | Bắt đầu | Hạn hoàn thành | Trạng thái | Minh chứng |
|---|---|---|---|---|---|---|
|  |  |  |  |  |  |  |
