> Ghi chú lịch sử: nếu có tham chiếu cũ tới phí vận chuyển theo khu vực, ngưỡng miễn phí ship, trang quản trị cấu hình hay API báo giá vận chuyển, các phần đó thuộc phiên bản trước. Phiên bản hiện tại đọc cấu hình từ `StoreSettings` và miễn phí vận chuyển cho mọi đơn hàng mới (`phiVanChuyen = 0`).

# Kịch bản thuyết trình 10–12 phút

Dùng "Người 1…N" làm nhãn vai; **NHÓM ĐIỀN** tên thật và điều chỉnh số người nói. Mặc định ở đây là 4 người. Lời dẫn mẫu chỉ là gợi ý, hãy nói bằng lời của mình. Số liệu chính lấy từ [DEMO_RUN.md](DEMO_RUN.md) và [PERFORMANCE.md](PERFORMANCE.md); đừng nói điều chưa kiểm chứng như đã làm được.

## Phân bổ thời gian

| Phần | Người nói | Thời lượng | Nội dung |
|---|---|---|---|
| 1. Mở đầu và phạm vi | Người 1 | 1 phút 30 | Bài toán, đối tượng dùng, 3 vai trò, phạm vi và hạn chế |
| 2. Demo khách hàng | Người 2 | 3 phút | Tìm, so sánh, giỏ, mã giảm giá, đặt COD (một đơn xuyên suốt, xem [GRADING_DEMO.md](GRADING_DEMO.md)) |
| 3. Demo quản trị | Người 3 | 3 phút | Duyệt/giao đơn, khách thấy trạng thái, doanh thu, sản phẩm, khuyến mãi, phân quyền |
| 4. Kỹ thuật | Người 4 | 2 phút 30 | Kiến trúc phân lớp/Area, validate, bảo vệ đồng thời, hiệu năng |
| 5. Minh bạch và kết luận | Người 1 | 1 phút | Công cụ AI, việc chưa làm, cảm ơn |
| Hỏi đáp | Cả nhóm | phần còn lại | Xem 10 câu bên dưới |

Tổng 11 phút, chừa 1 phút đệm.

## Lời dẫn mẫu

**Người 1 (mở đầu).** "Nhóm em làm BaSau, website bán túi xách trên ASP.NET Core 8 MVC và SQL Server. Có ba vai trò: khách vãng lai, khách hàng và quản trị/nhân viên. Em xin nói trước phạm vi: chưa có cổng thanh toán thật, chưa deploy lên host, email cần cấu hình SMTP riêng trên môi trường demo và chatbot AI chưa cấu hình khóa, nên phần demo dùng COD và gợi ý dự phòng."

**Người 2 (khách).** "Em tìm túi bằng ô tìm kiếm có gợi ý, lọc theo giá, so sánh ba túi, bỏ vào giỏ. Ở bước thanh toán em nhập thử mã sai để thấy báo lỗi, rồi mã đúng thì tổng được giảm; phí vận chuyển hiển thị Miễn phí cho mọi đơn. Em chọn thanh toán khi nhận hàng và đặt. Đơn ở trạng thái Chờ duyệt." (Chỉ rõ dòng tổng sau giảm trên trang thanh toán.)

**Người 3 (admin).** "Em chuyển sang phiên quản trị riêng. Đơn vừa đặt hiện ở danh sách. Em chuyển Chờ duyệt, Đang giao, Hoàn tất; sau khi hoàn tất đơn COD tự thành Đã thanh toán và bị khóa. Quay lại phiên khách sẽ thấy timeline ba bước xanh. Trên dashboard có doanh thu và xuất CSV. Cuối cùng, tài khoản khách mở `/Admin` sẽ bị chặn." (Nếu còn thời gian: tạo túi mới, giá âm bị báo lỗi.)

**Người 4 (kỹ thuật).** "Yêu cầu đi qua middleware, vào controller MVC hoặc controller trong Area Admin, controller gọi service, service dùng EF Core tới SQL Server. Quy tắc nghiệp vụ nằm ở service nên controller mỏng và test được. Validate hai lớp: trình duyệt cho phản hồi nhanh, server mới là lớp quyết định. Về đồng thời, đơn hàng chạy trong giao dịch Serializable có khóa theo khách và khóa dòng sản phẩm, thua cuộc đua thì nhận thông báo thân thiện; có 17 kịch bản đua và test SQL Server thật chứng minh."

## Điểm nhấn kỹ thuật (nói ngắn, đúng sự thật)

- **Kiến trúc:** Controllers + `Areas/Admin`, `Services`, `DbContext_TuiXach`; SignalR cho chat/thông báo; tác vụ nền (warmup, đồng bộ ngày lễ/banner, hàng đợi email). Sơ đồ: [ARCHITECTURE.md](ARCHITECTURE.md).
- **Bảo vệ đồng thời:** `ConcurrencyGuard` (Serializable + thử lại tối đa 3 lần), `sp_getapplock`, khóa dòng theo thứ tự `maTui`, `rowversion` cho sản phẩm, chỉ số duy nhất và CHECK `soLuong >= 0` làm lưới an toàn. Thông báo/email chỉ gửi sau commit.
- **Giá đổi giữa chừng:** form checkout gửi kèm tổng đã thấy; lệch thì không đặt và hiện lại số mới. Có test, nhưng DEMO_RUN **không** chứng minh qua giao diện.
- **Hiệu năng (nói cả mặt xấu):** đo bản Release trên localhost, 20 lần ấm: trung vị và p95 đều dưới 500 ms. **Ba lần đầu vượt 500 ms**: chi tiết sản phẩm 576 ms, giỏ hàng 714 ms, dashboard Admin 1.122 ms (chi phí khởi tạo route/view, JIT, truy vấn đầu; chưa tách được nguyên nhân). Chưa đo trên host thật, chưa có ảnh DevTools Network.
- **Phân quyền:** vai trò kiểm ở server; đơn của người khác trả 404 chứ không lộ sự tồn tại. Ma trận: [ROLE_MATRIX.md](ROLE_MATRIX.md).

## 10 câu hỏi dự kiến và trả lời ngắn

1. **Tại sao dùng CSDL riêng cho demo?** Để thao tác xóa/sửa khi trình diễn không làm hỏng dữ liệu làm việc; hết buổi chỉ cần xóa DB đó.
2. **Quyền admin kiểm ở đâu?** Ở server, bằng thuộc tính phân quyền trên controller/action; ẩn nút trên giao diện không phải là bảo vệ. Khách mở `/Admin` bị chuyển tới trang từ chối.
3. **Khách đổi mã đơn trên URL để xem đơn người khác thì sao?** Truy vấn lọc theo chủ đơn lấy từ phiên đăng nhập; không phải chủ thì nhận trang "Không tìm thấy". Đã thử qua giao diện với phiếu giao, thanh toán, trạng thái thanh toán và mã QR của một đơn [DEMO #32].
4. **Hai người mua món cuối cùng cùng lúc?** Giao dịch Serializable với khóa khách và khóa dòng sản phẩm: một người thành công, người kia nhận thông báo hết hàng, tồn kho không âm (có CHECK ở DB). Bằng chứng là test SQL Server thật, không phải demo bằng tay.
5. **Giá thay đổi giữa lúc xem trang thanh toán và bấm đặt?** Form mang theo tổng đã thấy; nếu lệch, hệ thống không đặt mà hiện lại số mới để khách xác nhận (có test, chưa chạy qua giao diện).
6. **COD tính là đã thanh toán lúc nào?** Khi admin chuyển Hoàn tất; trước đó đơn là chưa thanh toán.
7. **Upload ảnh sản phẩm được kiểm tra thế nào?** Định dạng JPG/PNG/WEBP, tối đa 2 MB (form ghi rõ), kiểm đuôi/MIME/chữ ký ở service, lưu bằng tên GUID. Đã thử file giả, svg, php, 6 MB trong bảng [VALIDATION_MATRIX.md](VALIDATION_MATRIX.md).
8. **Vì sao validate cả client lẫn server?** Client để phản hồi nhanh; client có thể bị bỏ qua nên server phải kiểm lại toàn bộ.
9. **Chatbot có dùng AI không?** Có tích hợp LLM nhưng chưa cấu hình khóa nên khi chạy chỉ có gợi ý dự phòng từ CSDL; chất lượng câu trả lời LLM chưa kiểm chứng. Các câu về đơn, mã giảm giá, phí ship do mã trả mẫu cố định (README mô tả bot chỉ đọc; nhóm tự kiểm lại trước khi khẳng định).
10. **Nhóm có dùng AI để viết không?** Có, và ghi rõ ở [CREDITS.md](CREDITS.md#nhóm-dùng-ai-vào-việc-gì): nhóm dùng trợ lý lập trình AI, kiểm chứng bằng test và review PR, và phần người chịu trách nhiệm do nhóm tự khai.

Câu có thể bị hỏi thêm: "Đã deploy chưa?" Trả lời thẳng: chưa; có hướng dẫn trong [DEPLOY.md](DEPLOY.md) nhưng viết từ mã, chưa chạy thử trên host.

## Checklist 10 phút trước giờ

- [ ] CSDL sạch: tạo mới, để `DbInitializer` seed; **không** dùng DB đã có đơn thử. Kiểm tra khuyến mãi seed còn hạn hôm nay.
- [ ] Chạy ứng dụng ở chế độ Release hoặc đã làm nóng: mở trước trang chủ, `/Catalog`, một trang chi tiết, `/Cart`, `/Admin` để tránh các lần đầu >500 ms trước mặt hội đồng.
- [ ] Hai cửa sổ trình duyệt độc lập (khách / admin), đã đăng nhập, phóng to đúng; một cửa sổ khác ở 390 px để show mobile.
- [ ] Tạo sẵn mã `DEMO10` ở `/Admin/Promotion`; kiểm tra thử mã đó một lần.
- [ ] Tắt thông báo hệ thống; kiểm tra không còn dữ liệu/ảnh cá nhân trên màn hình; không mở trang đăng nhập khi chiếu (trang hiện mật khẩu mẫu).
- [ ] Nói thật về: SMTP trên host demo cần cấu hình và thử lại (Gmail đã gửi thư thử thành công ngày 17/12/2026), khóa LLM chưa có (chatbot chỉ gợi ý dự phòng), chưa deploy, rate limit đăng ký 10 lần/10 phút nếu thử lặp lại.
- [ ] Phương án dự phòng: dùng các ảnh còn hiệu lực trong `Docs/minh-chung/demo/` nếu mạng/DB lỗi — **tránh chiếu 10 ảnh lịch sử của 5 tính năng đã gỡ** (`24/25/26-dia-chi*`, `31*-theo-doi-don-cong-khai*`, `51-admin-cau-hinh`, `52-admin-phi-van-chuyen`, `62-thiet-ke-rieng`, `68-thu-cu`, xem ghi chú trong [DEMO_RUN.md](DEMO_RUN.md)).
- [ ] Đã phân công ai trả lời nhóm câu hỏi nào; thống nhất tín hiệu chuyển lời.

Cập nhật bảo hành (16/12/2026): tra cứu bảo hành công khai tại `/Warranty` dùng mã đơn và SĐT (có chuẩn hóa `+84`/`84`, khoảng trắng và dấu chấm/gạch); hạn bảo hành tính từ ngày đặt hàng cộng số tháng trong `StoreSettings.WarrantyMonths` và hiển thị thời gian còn lại/đã hết hạn cho đơn Hoàn tất. Bảng lưu số serial đã được gỡ.

Vận chuyển bàn giao cho đơn vị bên thứ ba (ví dụ VNPost, Viettel Post); hệ thống chỉ ghi nhận trạng thái đơn, KHÔNG tích hợp API của hãng vận chuyển. Trang theo dõi đơn công khai (`/OrderTracking`) đã gỡ và chuyển hướng GET về `/Orders/History` để khách xem lại đơn sau khi đăng nhập. Tra cứu bảo hành công khai tại `/Warranty` giữ nguyên bằng mã đơn + SĐT vì chỉ hiện tên túi, số lượng, hạn và thời gian còn lại.

## Xác nhận thông tin nhận hàng

Demo: đặt một đơn COD, hệ thống chuyển tới trang Xác nhận thông tin nhận hàng; mở admin thấy badge Chờ khách xác nhận thông tin nhận hàng và lựa chọn Đang giao bị khóa; quay lại khách, sửa địa chỉ rồi bấm Xác nhận thông tin nhận hàng; admin giờ duyệt được. Có thể hủy đơn bất cứ lúc nào. Nếu được hỏi vì sao không tự xác nhận theo thời gian: nếu khách không xác nhận thì đơn đứng yên ở Chờ duyệt; nhân viên liên hệ khách hoặc hủy đơn và hoàn tiền thủ công. Hệ thống không có hẹn giờ hay tự xác nhận, đây là lựa chọn có chủ đích.
