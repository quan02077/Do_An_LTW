# Minh bạch sử dụng trợ lý AI (AI log)

Tài liệu này ghi lại **việc nhóm dùng công cụ AI** khi làm đồ án, theo những gì có thể thấy trong repo. Mục nào cần con người xác nhận được đánh dấu **NHÓM ĐIỀN**; tài liệu không khẳng định thay nhóm điều chưa biết. Bổ sung cho mục "Công cụ AI hỗ trợ" trong [CREDITS.md](CREDITS.md).

## Công cụ và quy trình

Dự án có dùng trợ lý AI lập trình: **Claude, Codex và Gemini**, chạy qua quy trình "worker" trong môi trường Orca: mỗi việc giao cho một worker làm trên nhánh/worktree riêng, mở pull request. Nhiều PR có bình luận của bot review AI (ví dụ kami, CodeRabbit) và được gộp qua GitHub PR; không phải PR nào cũng có, lịch sử PR trên GitHub là bằng chứng. **NHÓM ĐIỀN:** tỉ lệ PR có review và ai bấm gộp. Dấu vết kiểm tra được: dòng `Co-Authored-By` trong lịch sử commit, mô tả PR có ghi "Generated with Claude Code".

**NHÓM ĐIỀN:** phiên bản/gói thực tế của từng công cụ; ai trong nhóm điều khiển công cụ nào; các PR/commit nào dùng Codex hoặc Gemini (lịch sử Git chỉ ghi rõ dấu vết của Claude, nên mức dùng Codex và Gemini là lời khai của nhóm, chưa tự kiểm chứng được từ repo).

## Phần AI đã hỗ trợ

| Nhóm việc | AI hỗ trợ ở mức nào | Ghi chú |
|---|---|---|
| Mã nguồn (ứng dụng) | Viết và sửa mã theo yêu cầu được giao cho worker | Danh sách PR: [TASKS.md](TASKS.md) |
| Test | Viết test xUnit, kể cả test đua SQL Server thật | Chạy bằng `dotnet test`; ca cần SQL thật bị bỏ qua nếu thiếu `BASAU_TEST_SQLSERVER_MASTER` |
| Tài liệu | Soạn/chỉnh tài liệu trong `Docs/`, gồm tài liệu này | Số liệu lấy từ biên bản chạy thật và số đo, xem [DEMO_RUN.md](DEMO_RUN.md), [PERFORMANCE.md](PERFORMANCE.md) |
| Ảnh chụp tự động | Chụp màn hình ứng dụng chạy thật qua trình duyệt nhúng trong Orca, lưu ở `Docs/minh-chung/` | Là ảnh chụp giao diện ứng dụng đang chạy (không phải ảnh minh họa); không phải ảnh DevTools Network |
| Chạy thử | Chạy ứng dụng, thao tác trình duyệt, ghi biên bản | [DEMO_RUN.md](DEMO_RUN.md) |

Ngoài ra ứng dụng **có tính năng chatbot dùng LLM** (Groq, dự phòng OpenRouter). Đó là tính năng của sản phẩm chứ không phải việc AI viết mã; khi chạy thử chưa cấu hình khóa nên chỉ thấy đường gợi ý dự phòng.

Có tham khảo ý tưởng từ một số repo công khai khác (ghi ở [CREDITS.md](CREDITS.md)); chỉ lấy ý tưởng, mã được viết lại độc lập.

## Cách nhóm kiểm chứng đầu ra của AI

- **Test tự động:** bộ xUnit trong `DoAnLTW/DoAnLTW.Tests`, gồm test đua với SQL Server thật cho các luồng đặt hàng, hủy, đổi quyền...
- **Review PR:** thay đổi đi qua PR; nhiều PR có bình luận của bot review, nhóm xem lại từng PR để biết PR nào có. **NHÓM ĐIỀN:** ghi ai đã đọc/duyệt từng PR.
- **Chạy thật:** biên bản [DEMO_RUN.md](DEMO_RUN.md) ghi PASS/FAIL theo từng bước đã thấy qua giao diện, kể cả lỗi chưa sửa.
- **Quy tắc repo công khai:** không đưa khóa/mật khẩu vào mã hoặc ảnh; file cấu hình chứa giá trị riêng không được commit.

Giới hạn trung thực: test và review bot (khi có) là dấu vết kiểm tra được, **không đủ để kết luận mọi dòng mã đã được một người đọc kỹ**.

## Giới hạn và phạm vi của chatbot

- **Mô hình bên ngoài:** chatbot gọi dịch vụ AI bên ngoài: Groq (`openai/gpt-oss-20b`) trước, nếu lỗi/hết hạn mức thì chuyển sang Gemma qua OpenRouter làm dự phòng (xem `Services/Chatbot/ChatModelChain.cs`). Hết mô hình thì trả gợi ý lấy từ CSDL.
- **Khóa API:** chỉ đặt qua biến môi trường (`Chatbot__Groq__ApiKey`, `Chatbot__OpenRouter__ApiKey`) hoặc user-secrets, không nằm trong `appsettings.json` hay mã nguồn.
- **Bộ lọc phạm vi (`ChatScopeGuard`):** lọc bằng từ khóa trước khi gọi mô hình: câu ngoài phạm vi cửa hàng (viết mã, dịch, làm văn...), prompt injection, và khiếu nại/chính sách thì chuyển cho nhân viên.
- **Dữ liệu thật từ CSDL:** giá, tồn kho và đơn hàng lấy từ CSDL rồi đưa vào ngữ cảnh, không để mô hình tự bịa.
- **Giới hạn đầu vào và hạn mức** (mặc định trong `Services/Chatbot/ChatbotOptions.cs`): tối đa 500 ký tự mỗi tin; server chỉ nhận 6 tin lịch sử; tối đa 5 sản phẩm và 2000 ký tự ngữ cảnh; câu trả lời tối đa 1200 ký tự; 6 lượt/phút mỗi người dùng hoặc IP; 4 lượt gọi mô hình/phút toàn hệ thống; ngân sách 800 lượt/ngày (dưới mức 1.000 yêu cầu/ngày của gói miễn phí); mỗi lần gọi chờ tối đa 20 giây, thử lại 2 lần (Groq) hoặc 1 lần (OpenRouter).
- **Nhược điểm:** lọc từ khóa có thể sót hoặc chặn nhầm; phụ thuộc hạn mức gói miễn phí và dịch vụ bên thứ ba; chưa đo chất lượng câu trả lời bằng bộ câu hỏi chuẩn.

## Phần người thật chịu trách nhiệm (NHÓM ĐIỀN)

Nhóm tự điền; để trống nếu chưa làm, không điền thay.

| Hạng mục | Người chịu trách nhiệm | Đã tự đọc lại và hiểu? | Ghi chú |
|---|---|---|---|
| Thiết kế CSDL / ERD | **Nguyễn Nhật Minh Quân** | **Trịnh Hữu Kiến Quốc** | |
| Xử lý đồng thời (`ConcurrencyGuard`) | **NHÓM ĐIỀN** | **NHÓM ĐIỀN** | |
| Phân quyền và validate | **NHÓM ĐIỀN** | **NHÓM ĐIỀN** | |
| Giao diện và responsive | **NHÓM ĐIỀN** | **NHÓM ĐIỀN** | |
| Test | **NHÓM ĐIỀN** | **NHÓM ĐIỀN** | |
| Tài liệu và số đo | **NHÓM ĐIỀN** | **NHÓM ĐIỀN** | |

**NHÓM ĐIỀN:** tuyên bố cuối của nhóm (ví dụ: "chúng em chịu trách nhiệm về toàn bộ nội dung nộp") và ngày xác nhận.
