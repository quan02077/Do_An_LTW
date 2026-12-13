# Biên bản chạy thử BaSau trên trình duyệt Orca

- Thời điểm: 13/12/2026, khoảng 19:00–20:00 (Asia/Saigon).
- Mã nguồn: nhánh `quoczai22/demo-run`, nền `origin/main` tại `1e59ca33ad52dc995fe20d6dc49eca2413d137fa`.
- Môi trường: ASP.NET Core 8 MVC, Development, `http://localhost:5810`, LocalDB `BaSau_Demo` riêng. Không thay đổi `appsettings.json` hoặc DB `QL_TuiXach`.
- Thao tác bằng tab trình duyệt nhúng Orca; tab quản trị có profile riêng `demo-admin`. Ảnh nằm trong [minh-chung/demo](minh-chung/demo/). Không lưu mật khẩu trong báo cáo.
- Quy ước: **PASS** = đã thấy kết quả qua UI; **FAIL** = lỗi quan sát được; **CHƯA** = chưa hoàn tất hoặc ảnh cũ chỉ xác nhận một phần, không suy đoán kết quả.

## Kết quả từng bước

| # | Vai | Bước / kết quả quan sát | Trạng thái | Ảnh |
|---|---|---|---|---|
| 01 | Khách | Trang chủ có banner, điều hướng, sản phẩm nổi bật | PASS | [01](minh-chung/demo/01-trang-chu-dau.png), [02](minh-chung/demo/02-trang-chu-y1600.png) |
| 02 | Khách | Menu loại túi hai cấp | PASS | [03](minh-chung/demo/03-menu-2-cap-loai-tui.png) |
| 03 | Khách | Danh mục, lọc giá và sắp xếp | PASS | [04](minh-chung/demo/04-danh-muc-tat-ca.png), [05](minh-chung/demo/05b-loc-gia-ket-qua.png) |
| 04 | Khách | Ô tìm kiếm hiện gợi ý | PASS | [06](minh-chung/demo/06-tim-kiem-goi-y.png) |
| 05 | Khách | Chi tiết túi, ảnh, thông số, đánh giá, sản phẩm liên quan và trả góp với túi 3,5 triệu | PASS | [07](minh-chung/demo/07-chi-tiet-tui-tra-gop.png), [07b](minh-chung/demo/07-chi-tiet-y1400.png), [07c](minh-chung/demo/07-chi-tiet-y2100.png) |
| 06 | Khách | So sánh 3 túi, có ảnh và thông số ở bản hiện tại | PASS | [18](minh-chung/demo/18-so-sanh.png), [56](minh-chung/demo/56-so-sanh-co-anh.jpg) |
| 07 | Khách | Thêm yêu thích và xem danh sách | PASS | [16](minh-chung/demo/16-yeu-thich-chi-tiet.png), [17](minh-chung/demo/17-trang-yeu-thich.png) |
| 08 | Khách | Đăng ký: nhập sai và thấy validate; có ảnh lỗi máy chủ ở một lần thử, sau đó ảnh về trang chủ sau đăng ký | FAIL | [09b](minh-chung/demo/09b-dang-ky-loi-validate.png), [09c](minh-chung/demo/09c-dang-ky-loi-may-chu.png), [11](minh-chung/demo/11-sau-dang-ky-trang-chu.png) |
| 09 | Khách | Đăng nhập tài khoản khách thành công; đã mở lại giao diện khách sau đăng xuất | PASS | [14](minh-chung/demo/14-dang-nhap-thanh-cong.png) |
| 10 | Khách | Thêm giỏ, sửa số lượng, xóa một dòng | PASS | [19](minh-chung/demo/19-them-vao-gio.png), [22](minh-chung/demo/22-gio-sua-so-luong.png), [23](minh-chung/demo/23-gio-xoa-dong.png) |
| 11 | Khách | Thêm địa chỉ, gồm lần nhập lỗi và sau khi lưu | PASS | [25](minh-chung/demo/25-dia-chi-loi-validate.png), [26](minh-chung/demo/26-dia-chi-da-luu.png) |
| 12 | Khách | Nhập mã giảm giá sai và thấy lỗi | PASS | [29](minh-chung/demo/29-ma-giam-gia-sai-bao-loi.png) |
| 13 | Khách | Mã giảm giá đúng `DEMO10` gắn vào đơn quà tặng DH05 | PASS | [28b](minh-chung/demo/28b-qua-tang-form.png), [47](minh-chung/demo/47-admin-don-hoan-tat.jpg) |
| 14 | Khách | Đặt COD tặng quà: người nhận riêng, lời nhắn, gói quà, ẩn giá; DH05 xuất hiện trong quản trị | PASS | [28](minh-chung/demo/28-thanh-toan-dau-trang.png), [30](minh-chung/demo/30-lich-su-don-hang.png), [46](minh-chung/demo/46-admin-don-hang.jpg) |
| 15 | Khách | Lịch sử và tra cứu đơn công khai, có thử sai SĐT | PASS | [30](minh-chung/demo/30-lich-su-don-hang.png), [31b](minh-chung/demo/31b-theo-doi-sai-sdt.png), [31c](minh-chung/demo/31c-theo-doi-ket-qua.png) |
| 16 | Khách | Quiz tìm túi và kết quả | PASS | [32](minh-chung/demo/32-quiz-tim-tui.png), [33](minh-chung/demo/33-quiz-ket-qua.png) |
| 17 | Khách | Chatbot hỏi thử | CHƯA | Chưa có ảnh cuộc hội thoại hoặc phản hồi được xác nhận |
| 18 | Khách | Yêu cầu thu cũ / thiết kế riêng | CHƯA | Có liên kết trên trang chủ; chưa gửi form qua UI |
| 19 | Khách | Trang 404 thân thiện | PASS | [34](minh-chung/demo/34-loi-404.jpg) |
| 20 | Admin | Tab/profile riêng, đăng nhập và bảng điều khiển | PASS | [40](minh-chung/demo/40-admin-sau-dang-nhap.png), [45](minh-chung/demo/45-admin-dashboard.jpg) |
| 21 | Admin | Thấy DH05; chuyển `Chờ duyệt → Đang giao → Hoàn tất`, UI báo thành công và COD thành đã thanh toán | PASS | [46](minh-chung/demo/46-admin-don-hang.jpg), [47](minh-chung/demo/47-admin-don-hoan-tat.jpg) |
| 22 | Khách | Timeline sau khi admin hoàn tất | CHƯA | Chưa chụp lại trang lịch sử của đúng tài khoản sau lần chuyển trạng thái |
| 23 | Admin | Tạo sản phẩm TX16 với ảnh JPEG nhỏ hợp lệ, chọn loại/thương hiệu và checkbox; sửa giá và tồn kho | PASS | [48](minh-chung/demo/48-admin-san-pham-gia-sai.jpg), [49](minh-chung/demo/49-admin-them-san-pham.jpg) |
| 24 | Admin | Thử giá âm trên form sản phẩm | CHƯA | Trình duyệt giữ form, chưa xác nhận thông báo validate hiển thị rõ trong ảnh |
| 25 | Admin | Trang loại túi / thương hiệu | PASS | [50](minh-chung/demo/50-admin-danh-muc.jpg) |
| 26 | Admin | Thêm/sửa loại và thương hiệu | CHƯA | Mới kiểm tra trang danh sách |
| 27 | Admin | Tạo mã giảm giá `DEMO10`; mở form khuyến mãi mới có nhóm, radio, ngày lễ gợi ý | PASS | [44](minh-chung/demo/44-admin-khuyen-mai-da-luu.png), [55](minh-chung/demo/55-admin-khuyen-mai-form-moi.jpg) |
| 28 | Admin | Nhập kho / lịch sử tồn kho | CHƯA | Dashboard có liên kết; chưa thao tác |
| 29 | Admin | Doanh thu và xuất CSV | PASS | [45](minh-chung/demo/45-admin-dashboard.jpg); trình duyệt báo tải `doanh-thu.csv` |
| 30 | Admin | Đổi ngưỡng miễn phí ship 500.000 → 600.000, thấy báo lưu và nhật ký; mở bảng phí theo vùng | PASS | [51](minh-chung/demo/51-admin-cau-hinh.jpg), [52](minh-chung/demo/52-admin-phi-van-chuyen.jpg) |
| 31 | Phân quyền | Tài khoản khách `minhquan` mở `/Admin` bị chuyển tới `AccessDenied` | PASS | [53](minh-chung/demo/53-khach-bi-chan-admin.jpg) |
| 32 | Phân quyền | Khách khác xem đơn không thuộc mình | CHƯA | Chưa xác minh qua đúng endpoint đơn; `/Orders/Detail/5` là route không tồn tại nên không tính là kiểm thử quyền |
| 33 | Mobile | Viewport 390 px: trang chủ hiển thị menu hamburger và danh sách sản phẩm | PASS | [54](minh-chung/demo/54-mobile-trang-chu.jpg) |
| 34 | Mobile | Lặp lại toàn bộ mua hàng COD trên 390 px | CHƯA | Chưa hoàn tất đặt đơn thứ hai trên mobile |

**Tổng: 25 PASS, 1 FAIL, 8 CHƯA.** Ảnh là bằng chứng giao diện tại thời điểm chạy; các bước từ lượt chạy trước được giữ nguyên, lượt tiếp quản đã xác minh lại những điểm có thể qua tab Orca và DB demo còn tồn tại.

## Lỗi và bất thường

| Mức | Hiện tượng / cách tái hiện | Bằng chứng |
|---|---|---|
| Cao | Một lần thử đăng ký sau khi nhập form dẫn đến trang lỗi máy chủ. Cần chạy lại với dữ liệu mới và xem log để xác định điều kiện gây lỗi; lượt sau đã có ảnh về trang chủ. | [09c](minh-chung/demo/09c-dang-ky-loi-may-chu.png) |
| Thấp | Đổi ngưỡng miễn phí ship trong cấu hình thành 600.000 nhưng trường “Nội dung thông báo” vẫn ghi 500.000. Hai trường chỉnh riêng nên người trình diễn cần cập nhật đồng thời. | [51](minh-chung/demo/51-admin-cau-hinh.jpg) |
| Thấp | Một số thông báo kỹ thuật trong console là tiếng Anh từ SignalR (`Normalizing`, `WebSocket connected`); không thấy lỗi console trong mẫu đã đọc. | Console tab admin sau bước 30 |
| Chưa xác định | Chưa đo thời gian từng trang bằng cùng phương pháp nên không khẳng định trang nào chậm trên 500 ms; chưa kiểm toán tương phản và kích thước vùng bấm bằng công cụ đo. | — |

## Kịch bản thuyết trình quản trị (3–4 phút)

1. Mở profile admin riêng, giải thích khách và admin có phiên độc lập; cho xem dashboard và biểu đồ doanh thu, xuất `doanh-thu.csv`.
2. Vào Đơn hàng, mở DH05, chỉ ra người nhận quà, lời nhắn, phí gói quà và tổng tiền. Chuyển lần lượt sang Đang giao và Hoàn tất; mở lại lịch sử của đúng khách để đối chiếu timeline khi trình diễn trực tiếp.
3. Vào Sản phẩm, lọc TX16, sửa giá/tồn; trên form thêm chỉ ra ảnh đại diện, loại, thương hiệu, dịp tặng và thông số.
4. Vào Khuyến mãi, chỉ mã toàn đơn `DEMO10`, form mới chia nhóm thông tin, giới hạn, thời gian và sản phẩm áp dụng.
5. Vào Cấu hình cửa hàng và Phí vận chuyển, giải thích ngưỡng miễn phí chung và phí riêng từng khu vực; nếu đổi ngưỡng phải sửa cả câu thông báo.
6. Mở `/Admin` trong phiên khách để chứng minh bị chặn.

## 10 câu hỏi giảng viên có thể hỏi

1. Vì sao tách `BaSau_Demo` khỏi DB phát triển? — Để thao tác xóa/sửa đơn mẫu không ảnh hưởng dữ liệu làm việc.
2. Quyền admin được kiểm ở đâu? — Tại các action/attribute ủy quyền phía server; chứng minh bằng trang AccessDenied khi dùng tài khoản khách.
3. Nếu khách sửa URL mã đơn của người khác thì sao? — Cần kiểm tra quyền sở hữu trên endpoint thực; lượt này chưa xác minh hoàn chỉnh.
4. Giảm giá có ảnh hưởng đến tổng thế nào? — DH05 thể hiện giá hàng, phí quà và tổng sau ưu đãi; cần chỉ rõ trên trang checkout khi thuyết trình.
5. Vì sao có trạng thái `Đang giao` trước `Hoàn tất`? — UI giới hạn chuyển trạng thái theo bước và khóa đơn khi hoàn tất.
6. Đơn COD được đánh dấu thanh toán lúc nào? — Khi admin chuyển sang Hoàn tất, trang chi tiết đã báo Đã thanh toán.
7. Ảnh sản phẩm được kiểm tra thế nào? — Form ghi định dạng JPG/JPEG/PNG/WEBP và tối đa 2 MB; lượt này upload JPEG 1,5 KB thành công.
8. Ngưỡng miễn phí ship toàn cục và từng vùng khác nhau thế nào? — Vùng để trống ngưỡng sẽ dùng ngưỡng chung, đúng mô tả trên trang quản trị.
9. Có ngăn đặt đơn trùng và giá đổi giữa checkout không? — Cần giải thích từ `OrdersController` và kiểm thử riêng; lượt browser này không chứng minh được.
10. Báo cáo doanh thu có xuất dữ liệu được không? — Nút Tải CSV tạo download `doanh-thu.csv`; cần mở file để đối chiếu số khi trình diễn chính thức.

## Rủi ro khi demo và việc còn lại

- Chuẩn bị DB demo mới sẽ mất DH05, TX16 và `DEMO10`; khi trình diễn phải chạy lại trình tự tạo dữ liệu.
- Dữ liệu seed có ngày khuyến mãi cố định; kiểm tra thời hạn trước khi dùng mã. Không chụp trang đăng nhập vì trang đó hiện mật khẩu tài khoản mẫu bằng văn bản.
- Cần hoàn tất chatbot, yêu cầu thu cũ/thiết kế, nhập kho, quyền sở hữu đơn, mobile checkout, và xác minh timeline khách trước khi gọi là demo end-to-end đầy đủ.
- Thử giá âm mới chứng minh form giữ giá âm, chưa kết luận validate server. Kiểm tra lại với thao tác submit và ảnh rõ thông báo.
- Không có sửa mã nguồn ứng dụng trong nhiệm vụ này.

## Dọn dẹp

Đã đóng ba tab demo, dừng phiên `dotnet run` trên cổng 5810, xóa ảnh upload tạm khỏi `wwwroot`, đưa `BaSau_Demo` về `SINGLE_USER` rồi `DROP DATABASE`. Truy vấn cuối trả về 0 DB tên `BaSau_%`; các tiến trình `dotnet` còn thấy thuộc worktree khác, không thuộc phiên demo này.
