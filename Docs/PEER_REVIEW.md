# Tự đánh giá và đánh giá đồng đội

Mỗi người tự chấm rồi nhận xét một việc cụ thể mà đồng đội đã làm. Có thể dẫn PR, phần chức năng, lỗi đã sửa hoặc việc hỗ trợ khi gộp nhánh.

Thang điểm từ 1 đến 5. Mức 1 là cần cải thiện nhiều, 2 là cần cải thiện, 3 là đạt yêu cầu, 4 là tốt và 5 là rất tốt. Bảng Git ở cuối giúp tìm dẫn chứng cho nhận xét.

| Thành viên / tài khoản Git | Điểm tự đánh giá (1–5) | Dẫn chứng tự đánh giá | Điểm đồng đội (1–5) | Nhận xét cụ thể |
|---|---|---|---|---|
| Trịnh Hữu Kiến Quốc / `quoczai22` |4  | Ban đầu commit đẩy thẳng nhánh vào main không tạo feature riêng để thử nghiệm chạy test sau đó pull request | Quân - 4 | Quân: Vẫn bị lỗi giống tui commit trực tiếp lên main. Còn lại rất tốt đảm nhiệm các chức năng khó và quan trọng như chatbot, websocket,... Có tinh than trắc nhiệm cao luôn chủ động thúc giục mọi người và đưa ra nhiều sáng kiến. |
| Nguyễn Nhật Minh Quân / `quan02077` | 4 | Ban đầu vẫn commit trực tiếp lên nhánh main. Cho đến khi có tiêu chí mở rộng mới bắt đầu chia nhánh. | Quốc - 4 | Do ban đầu không biết đến tiêu chí phụ nên không thể tạo rule cấm push vào main. Có tinh thần trắc nhiệm cao, luôn nghe đóng góp và đưa ra phần phản biện cho những ý tưởng không phù hợp với đồ án nhóm. |
| Ngụy Hạo Nhiên / `nguyhaonhien123-lab` | 3 | Hoàn thành đúng các công việc được giao và có tuân thủ việc tạo nhánh, mở PR khi tích hợp code. Tuy nhiên tần suất commit/PR còn ít, thường gom code làm một lần thay vì chia nhỏ đều đặn, và đôi lúc phản hồi nhóm hơi chậm để đồng đội phải nhắc | Quân - 3<br>Văn Quan - 3 | Quân: Đã hoàn thành đúng và khá tốt các công việc được giao. Nhưng vẫn hay phản hồi chậm đợi nhắc khá nhiều. Liên kết với các đồng đội tốt.<br>Quan: Hoàn thành các phần việc trọng tâm được giao như tách partial view, xây dựng CatalogService, CRUD khuyến mãi Admin , review , sửa UI badge đơn hàng và hỗ trợ phần lịch sử đơn/gửi mail xác nhận. Tần suất commit còn thưa, vẫn có commit đẩy thẳng lên main. |
| Lương Văn Quan / `Quandztv` | 3 | Đóng góp các phần nền tảng giai đoạn đầu như giao diện ban đầu, hiển thị sản phẩm gợi ý, đăng ký, hồ sơ khách hàng và quên mật khẩu .Có commit đẩy thẳng lên main (0 PR). | Quân - 3 | Quân: Đảm nhiệm đạt yêu cầu và tương đối tốt các công việc. Phối hợp với các đồng đội còn lại tốt để hoàn thành công việc đúng hạn. Đôi lúc cần nhóm nhắc cập nhật tiến độ. |

## Số liệu Git để tham khảo

Đối chiếu 2026-12-15 (UTC). Nguồn: `git fetch origin`; `git log origin/main --no-merges --format=%an | Group-Object`; `gh pr list --repo quan02077/Do_An_LTW --state all --limit 300 --json number,title,author,mergedAt,mergedBy,headRefName`; `gh api graphql` với `repository.pullRequests(first:100, after:...) { nodes { state author { login } reviews { totalCount } } }`. “PR có review” nghĩa là có ít nhất một GitHub review, không tính comment thường. Alias Git dưới đây gộp theo tên công khai đã liên hệ trong repo; cần nhóm xác nhận danh tính. Không suy mức đóng góp từ số đếm.

| Tài khoản GitHub / tên Git | Commit không merge trên `origin/main` | PR đang mở | PR đã merge | PR có review |
|---|---:|---:|---:|---:|
| `quoczai22` / Trịnh Hữu Kiến Quốc | 140 (90 + 50) | 0 | 85 | 6 |
| `quan02077` / Quan Nguyen / quan | 40 (15 + 23 + 2) | 0 | 9 | 1 |
| `nguyhaonhien123-lab` / Kai | 4 (3 + 1) | 0 | 1 | 1 |
| `Quandztv` | 4 | 0 | 0 | 0 |

Tổng 8 PR có review: #1, #2, #3, #4, #5, #7, #11, #16. Trong đó #3–#5 không merge; bảng theo tài khoản đứng PR. Số commit/PR và review không đồng nghĩa mức đóng góp hay chất lượng. Một số PR đứng tên `quoczai22` có hỗ trợ AI/worker; xem [CREDITS.md](CREDITS.md#nhóm-dùng-ai-vào-việc-gì).
