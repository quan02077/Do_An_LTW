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

Đối chiếu 2026-12-15 (UTC). Nguồn: `git fetch origin`; `git log origin/main --no-merges --format=%an | Group-Object`; `gh pr list --repo quan02077/Do_An_LTW --state all --limit 300 --json number,title,author,mergedAt,mergedBy,headRefName`; `gh api graphql` với `repository.pullRequests(first:100, after:...) { nodes { state author { login } reviews { totalCount } } }`. “PR có review” nghĩa là có ít nhất một GitHub review, không tính comment thường. Alias Git dưới đây gộp theo tên công khai đã liên hệ trong repo; cần nhóm xác nhận danh tính. Không suy mức đóng góp từ số đếm.

| Tài khoản GitHub / tên Git | Commit không merge trên `origin/main` | PR đang mở | PR đã merge | PR có review |
|---|---:|---:|---:|---:|
| `quoczai22` / Trịnh Hữu Kiến Quốc | 140 (90 + 50) | 0 | 85 | 6 |
| `quan02077` / Quan Nguyen / quan | 40 (15 + 23 + 2) | 0 | 9 | 1 |
| `nguyhaonhien123-lab` / Kai | 4 (3 + 1) | 0 | 1 | 1 |
| `Quandztv` | 4 | 0 | 0 | 0 |

Tổng 8 PR có review: #1, #2, #3, #4, #5, #7, #11, #16. Trong đó #3–#5 không merge; bảng theo tài khoản đứng PR. Số commit/PR và review không đồng nghĩa mức đóng góp hay chất lượng. Một số PR đứng tên `quoczai22` có hỗ trợ AI/worker; xem [AI_USAGE.md](AI_USAGE.md).
