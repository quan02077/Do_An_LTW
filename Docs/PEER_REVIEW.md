# Tự đánh giá và đánh giá đồng đội

Mỗi người tự chấm rồi nhận xét một việc cụ thể mà đồng đội đã làm. Có thể dẫn PR, phần chức năng, lỗi đã sửa hoặc việc hỗ trợ khi gộp nhánh.

Thang điểm từ 1 đến 5. Mức 1 là cần cải thiện nhiều, 2 là cần cải thiện, 3 là đạt yêu cầu, 4 là tốt và 5 là rất tốt. Bảng Git ở cuối giúp tìm dẫn chứng cho nhận xét.

| Thành viên / tài khoản Git | Điểm tự đánh giá (1–5) | Dẫn chứng tự đánh giá | Điểm đồng đội (1–5) | Nhận xét cụ thể |
|---|---|---|---|---|
| Trịnh Hữu Kiến Quốc / `quoczai22` |4  | Ban đầu commit đẩy thẳng nhánh vào main không tạo feature riêng để thử nghiệm chạy test sau đó pull request | Quân - 4 | Quân: Vẫn bị lỗi giống tui commit trực tiếp lên main. Còn lại rất tốt đảm nhiệm các chức năng khó và quan trọng như chatbot, websocket,... Có tinh than trắc nhiệm cao luôn chủ động thúc giục mọi người và đưa ra nhiều sáng kiến. |
| Nguyễn Nhật Minh Quân / `quan02077` | 4 | Ban đầu vẫn commit trực tiếp lên nhánh main. Cho đến khi có tiêu chí mở rộng mới bắt đầu chia nhánh. | Quốc - 4 | Do ban đầu không biết đến tiêu chí phụ nên không thể tạo rule cấm push vào main. Có tinh thần trắc nhiệm cao, luôn nghe đóng góp và đưa ra phần phản biện cho những ý tưởng không phù hợp với đồ án nhóm. |
| Ngụy Hạo Nhiên / `nguyhaonhien123-lab` | 3 | Hoàn thành đúng các công việc được giao và có tuân thủ việc tạo nhánh, mở PR khi tích hợp code. Tuy nhiên tần suất commit/PR còn ít, thường gom code làm một lần thay vì chia nhỏ đều đặn, và đôi lúc phản hồi nhóm hơi chậm để đồng đội phải nhắc | Quân - 3<br>Văn Quan - 3 | Quân: Đã hoàn thành đúng và khá tốt các công việc được giao. Nhưng vẫn hay phản hồi chậm đợi nhắc khá nhiều. Liên kết với các đồng đội tốt.<br>Quan: Hoàn thành các phần việc trọng tâm được giao như tách partial view, xây dựng CatalogService, CRUD khuyến mãi Admin , review , sửa UI badge đơn hàng và hỗ trợ phần lịch sử đơn/gửi mail xác nhận. Tần suất commit còn thưa, vẫn có commit đẩy thẳng lên main. |
| Lương Văn Quan / `Quandztv` | 3 | Đóng góp các phần nền tảng giai đoạn đầu như giao diện ban đầu, hiển thị sản phẩm gợi ý, đăng ký, hồ sơ khách hàng và quên mật khẩu .Có commit đẩy thẳng lên main (0 PR). | Quân - 3 | Quân: Đảm nhiệm đạt yêu cầu và tương đối tốt các công việc. Phối hợp với các đồng đội còn lại tốt để hoàn thành công việc đúng hạn. Thi thoảng hay mất tích phải nhắc nhở. |

## Số liệu Git để tham khảo

Nguồn: `git log --all --format="%ae" --no-merges | Group-Object`. Đếm commit không gộp theo email trên tất cả refs tại thời điểm lập tài liệu; gồm cả nhánh chưa gộp và có thể có commit trùng/được viết lại. Tên và email gộp theo giả định, cần thành viên xác nhận. Orca checkpoint tự động (8 commit) không gán cho thành viên. Số PR chỉ đếm PR do tài khoản GitHub mở, từ `gh pr list --state all --limit 200`; PR mở chưa gộp cũng được tính.

| Tài khoản / email Git | Commit không merge | PR mở | Ghi chú |
|---|---:|---:|---|
| `quoczai22` | 123 | 55 | Có commit merge dưới email khác, nên tổng commit theo người sẽ khác |
| `quan02077` | 39 | 9 |  |
| `nguyhaonhien123-lab` | 4 | 1 |  |
| `Quandztv` | 4 | 0 | Cần xác nhận danh tính |

Không tính dòng thêm/xóa vì chưa đối chiếu được tác động của merge, file sinh và nội dung nhị phân. Số lượng commit/PR không đồng nghĩa mức đóng góp hay chất lượng công việc.

Đối chiếu ngày 2026-12-13 trên nhánh tích hợp (`git log --no-merges --format=%an`, chỉ lịch sử của nhánh hiện tại, không gồm nhánh khác): `quoczai22` 103 + `Trịnh Hữu Kiến Quốc` 13, `quan02077` 14 + `Quan Nguyen` 23 + `quan` 2, `Quandztv` 4, `nguyhaonhien123-lab` 3 + `Kai` 1. Tên tác giả Git chưa được thành viên xác nhận là cùng một người; một phần commit của `quoczai22` có công cụ AI hỗ trợ (xem [CREDITS.md](CREDITS.md)).
