# Tự đánh giá và đánh giá đồng đội

Thang 1–5: 1 = cần cải thiện nhiều, 2 = cần cải thiện, 3 = đạt yêu cầu, 4 = tốt, 5 = rất tốt. Mỗi người tự chấm và người đánh giá ghi nhận xét dựa trên việc cụ thể, ví dụ PR số, module, lỗi đã xử lý, kiểm thử hoặc hỗ trợ gộp nhánh. Không suy điểm từ số commit. Danh sách dưới đây suy từ Git và GitHub; **cần thành viên xác nhận danh tính và danh sách chính thức**.

**NHÓM ĐIỀN:** mọi cột điểm và nhận xét dưới đây do từng thành viên tự điền và đánh giá lẫn nhau; không ghi thay. Cột đầu chỉ là danh tính suy đoán từ Git, thành viên cần xác nhận hoặc sửa tên và vai trò chính thức.

| Thành viên / tài khoản suy đoán | Điểm tự đánh giá (1–5) | Dẫn chứng tự đánh giá | Điểm đồng đội (1–5) | Người đánh giá | Nhận xét cụ thể |
|---|---|---|---|---|---|
| Trịnh Hữu Kiến Quốc / `quoczai22` |  |  |  |  |  |
| Quan Nguyen / `quan02077` / `quan` |  |  |  |  |  |
| Kai / `nguyhaonhien123-lab` |  |  |  |  |  |
| `Quandztv` |  |  |  |  |  |

## Số liệu Git để tham khảo

Nguồn: `git log --all --format="%ae" --no-merges | Group-Object`. Đếm commit không gộp theo email trên tất cả refs tại thời điểm lập tài liệu; gồm cả nhánh chưa gộp và có thể có commit trùng/được viết lại. Tên và email gộp theo giả định, cần thành viên xác nhận. Orca checkpoint tự động (8 commit) không gán cho thành viên. Số PR chỉ đếm PR do tài khoản GitHub mở, từ `gh pr list --state all --limit 200`; PR mở chưa gộp cũng được tính.

| Tài khoản / email Git | Commit không merge | PR mở | Ghi chú |
|---|---:|---:|---|
| `quoczai22` / `kienquoctrinhfacebook@gmail.com` | 123 | 55 | Có commit merge với email trường, nên tổng commit theo người sẽ khác |
| `quan02077` / `quan02077@gmail.com` | 39 | 9 |  |
| `nguyhaonhien123-lab` / `nguyhaonhien123@gmail.com` | 4 | 1 |  |
| `Quandztv` / `quam100506@gmail.co` | 4 | 0 | Email có đuôi `.co` như trong lịch sử Git; cần xác nhận |

Không tính dòng thêm/xóa vì chưa đối chiếu được tác động của merge, file sinh và nội dung nhị phân. Số lượng commit/PR không đồng nghĩa mức đóng góp hay chất lượng công việc.

Đối chiếu ngày 2026-12-13 trên nhánh tích hợp (`git log --no-merges --format=%an`, chỉ lịch sử của nhánh hiện tại, không gồm nhánh khác): `quoczai22` 103 + `Trịnh Hữu Kiến Quốc` 13, `quan02077` 14 + `Quan Nguyen` 23 + `quan` 2, `Quandztv` 4, `nguyhaonhien123-lab` 3 + `Kai` 1. Tên tác giả Git chưa được thành viên xác nhận là cùng một người; một phần commit của `quoczai22` có công cụ AI hỗ trợ (xem [CREDITS.md](CREDITS.md)).
