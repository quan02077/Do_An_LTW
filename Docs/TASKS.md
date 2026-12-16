# Phân công và tiến độ

<<<<<<< HEAD
Bảng đầu cho biết ai đứng tên từng PR và phần việc đã gộp. Bảng cuối ghi tiến độ theo sprint. Ngày gộp trong bảng đầu dùng UTC. Nhóm xác nhận lại người thực hiện nếu phần việc do nhiều người cùng làm hoặc có AI hỗ trợ. [Nguồn và công cụ](CREDITS.md)
=======
Đối chiếu 2026-12-15. Nguồn: `git fetch origin`, `git log origin/main --oneline`, `gh pr list --repo quan02077/Do_An_LTW --state all --limit 300 --json number,title,author,mergedAt,mergedBy,headRefName` và nội dung PR. Bảng ghi phần việc có bằng chứng từ PR đã gộp, không phải toàn bộ đóng góp. Ngày là ngày merge theo UTC. Tên hiển thị GitHub cần thành viên xác nhận danh tính. Cột "Người đứng PR" là người mở PR, không nhất thiết là người viết mã (một số PR do công cụ AI hỗ trợ, xem [CREDITS.md](CREDITS.md)).
>>>>>>> c11141e2052227d650714fe0d5d6521c7edba6f7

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

<<<<<<< HEAD
### Ghi chép từ nhánh tích hợp trước khi gộp

Bảng này ghi trạng thái lúc nhóm rà nhánh tích hợp. Các mốc gộp sau đó có trong cột minh chứng của bảng sprint.

| Module / chức năng | Trạng thái | Ngày commit | Nguồn (commit) |
|---|---|---|---|
| Chatbot nghiệp vụ, chuyển nhân viên có ngữ cảnh, chặn lạc đề, ràng buộc dữ liệu gửi LLM | Chưa gộp | 2026-12-12 đến 2026-12-13 | `07ee104`, `0a42417`, `554134f`, `8469f9b`, `8ca20cb`, `bc993d1` |
| Lịch sử chat theo tài khoản (giao diện) | Chưa gộp | 2026-12-12 | `34079c8` |
| Đánh giá sản phẩm, yêu thích, dữ liệu demo | Chưa gộp | 2026-12-12 | `cafbba5`, `3b4c000` |
| Thống kê doanh thu Admin, phân trang | Chưa gộp | 2026-12-12 | `2412ad4` |
| Kiểm thử đồng thời tồn kho, bố cục di động | Chưa gộp | 2026-12-12 | `a992930` |
| Header bảo mật, giờ VN, CSV guard, sửa lỗi rà soát | Chưa gộp | 2026-12-13 | `7bceaeb`, `39ea81c` |
| Đồng bộ tài liệu và dọn repo | Chưa gộp | 2026-12-13 | commit `docs(...)`/`chore:` trên nhánh `quoczai22/docs-final` |
=======
Các mục từng ghi “chưa gộp” ngày 2026-12-13 đã vào `origin/main` qua PR #68–#104 (`git log origin/main --oneline`). Phần lớn PR gần đây đứng tên `quoczai22`, gồm cả việc có hỗ trợ từ công cụ AI/worker được công khai trong [AI_USAGE.md](AI_USAGE.md); tài khoản đứng PR và tác giả Git không chứng minh ai trực tiếp viết từng phần.
>>>>>>> c11141e2052227d650714fe0d5d6521c7edba6f7

## Kế hoạch sprint để nhóm cập nhật

Mốc bắt đầu và hoàn thành lấy từ commit và PR đến #85. Các hạn dùng để minh họa so sánh tiến độ. Khi có hạn nhóm đã chốt, dùng hạn đó để xác nhận kết quả sớm hay trễ.

| Sprint / giai đoạn | Mục tiêu | Người phụ trách | Bắt đầu | Hạn hoàn thành | Trạng thái | Minh chứng |
|---|---|---|---|---|---|---|
<<<<<<< HEAD
| 1. Khởi tạo | Tạo repo, chuẩn bị giao diện HTML và tạo project web. | `quan02077`, `Quandztv` | 10/09/2026 | 03/10/2026 | Đã hoàn thành 02/10/2026 (sớm 1 ngày) | [Commit đầu](https://github.com/quan02077/Do_An_LTW/commit/27b436c) · [Giao diện](https://github.com/quan02077/Do_An_LTW/commit/8fef493) · [Tạo project](https://github.com/quan02077/Do_An_LTW/commit/24a75c7) |
| 2. Nền tảng MVC | Kết nối EF Core, tạo CSDL Code First, dựng trang chủ, bổ sung giỏ và đơn cơ bản, tách partial. | `quan02077`, `quoczai22`, `Kai` | 04/10/2026 | 11/10/2026 | Đã hoàn thành 11/10/2026 (đúng ngày) | [Code First](https://github.com/quan02077/Do_An_LTW/commit/c9bccfa) · [Giỏ và đơn](https://github.com/quan02077/Do_An_LTW/commit/c802a8d) · [Tách partial](https://github.com/quan02077/Do_An_LTW/commit/c72276f) |
| 3. Tài khoản và quản trị | Đăng ký, hồ sơ, quên mật khẩu, dữ liệu mẫu, layout Admin, CRUD loại túi, thương hiệu và sản phẩm. | `Quandztv`, `quan02077` | 16/10/2026 | 01/11/2026 | Đã hoàn thành 30/10/2026 (sớm 2 ngày) | [Đăng ký](https://github.com/quan02077/Do_An_LTW/commit/523da4f) · [Hồ sơ](https://github.com/quan02077/Do_An_LTW/commit/475830a) · [CRUD sản phẩm](https://github.com/quan02077/Do_An_LTW/commit/99e9c2d) |
| 4. Giỏ, đặt hàng và bảo vệ khu quản trị | Tích hợp quản lý đơn, CRUD khuyến mãi, kiểm tra số lượng giỏ, chọn món để mua và phân quyền Admin. | `quan02077`, `nguyhaonhien123-lab`, `quoczai22` | 08/11/2026 | 19/11/2026 | Đã hoàn thành 20/11/2026 (trễ 1 ngày) | [Đơn hàng và khuyến mãi](https://github.com/quan02077/Do_An_LTW/compare/99e9c2d...b8a4c50) · [Checkout](https://github.com/quan02077/Do_An_LTW/pull/5) · [Phân quyền Admin](https://github.com/quan02077/Do_An_LTW/pull/7) |
| 5. Hỗ trợ khách và hoàn thiện luồng đơn | Thêm email, chat nhân viên, chatbot tư vấn, tra cứu đơn, phân quyền nhân viên/VIP, giao diện và kiểm thử nghiệp vụ. | `quan02077`, `quoczai22`, `nguyhaonhien123-lab` | 24/11/2026 | 30/11/2026 | Đã hoàn thành 30/11/2026 (đúng ngày) | [Email và tiến trình đơn](https://github.com/quan02077/Do_An_LTW/commit/ad11efc) · [Chat nhân viên](https://github.com/quan02077/Do_An_LTW/pull/20) · [Tra cứu đơn](https://github.com/quan02077/Do_An_LTW/pull/41) · [Vai trò](https://github.com/quan02077/Do_An_LTW/commit/0a6455f) |
| 6. Lịch sale, hiệu năng và VietQR | Làm lịch sale và ảnh banner, tối ưu ảnh và mô hình 3D, lưu đệm trang chủ, thêm VietQR, sửa biểu mẫu, viết tài liệu và thêm Swagger. | `quan02077`, `quoczai22` | 02/12/2026 | 13/12/2026 | Đã hoàn thành 12/12/2026 (sớm 1 ngày) | [Lịch sale và banner](https://github.com/quan02077/Do_An_LTW/pull/48) · [Cache trang chủ](https://github.com/quan02077/Do_An_LTW/pull/51) · [VietQR](https://github.com/quan02077/Do_An_LTW/pull/61) · [Tài liệu và Swagger](https://github.com/quan02077/Do_An_LTW/compare/f5aff6c...fd6d0a1) |
| 7. Mở rộng và rà soát cuối | Thêm đánh giá, yêu thích, dashboard và chatbot nghiệp vụ. Hoàn thiện quà tặng, phí giao hàng, webhook, sổ kho, bảo hành, thu cũ, trả góp, sổ địa chỉ, OTP và giới hạn mã. Cuối đợt sửa validation, trang so sánh và nút bấm mobile. | `quoczai22`, `quan02077` | 08/12/2026 | 13/12/2026 | Đã hoàn thành 13/12/2026 (đúng ngày) | [Thay đổi #68–#85](https://github.com/quan02077/Do_An_LTW/compare/fd6d0a1...1ac2a4e) |
=======
|  |  |  |  |  |  |  |

2026-12-16: removed `SerialTui` and switched warranty to order code + phone; inventory ledger and receiving remain.
>>>>>>> c11141e2052227d650714fe0d5d6521c7edba6f7
