> Ghi chú lịch sử: các chi tiết bên dưới về phí vận chuyển theo khu vực, ngưỡng miễn phí ship, trang quản trị cấu hình, API báo giá vận chuyển, sổ địa chỉ, thiết kế riêng, thu cũ và tra cứu đơn công khai phản ánh phiên bản ngày 13/12/2026. Phiên bản hiện tại dùng `StoreSettings` trong cấu hình, miễn phí vận chuyển cho mọi đơn hàng mới (`phiVanChuyen = 0`) và xem đơn sau khi đăng nhập tại `/Orders/History`.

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
| 08 | Khách | Đăng ký: nhập sai thấy validate (ảnh 09c thực chất là trang validate, không phải trang lỗi máy chủ); đăng ký tài khoản mới thành công và vào trang chủ đã đăng nhập; chạy lại bằng HTTP không tái hiện lỗi 500 (xem mục Lỗi) | PASS | [09b](minh-chung/demo/09b-dang-ky-loi-validate.png), [09c](minh-chung/demo/09c-dang-ky-loi-may-chu.png), [57](minh-chung/demo/57-dang-ky-moi-thanh-cong.jpg) |
| 09 | Khách | Đăng nhập tài khoản khách thành công; đã mở lại giao diện khách sau đăng xuất | PASS | [14](minh-chung/demo/14-dang-nhap-thanh-cong.png) |
| 10 | Khách | Thêm giỏ, sửa số lượng, xóa một dòng | PASS | [19](minh-chung/demo/19-them-vao-gio.png), [22](minh-chung/demo/22-gio-sua-so-luong.png), [23](minh-chung/demo/23-gio-xoa-dong.png) |
| 11 | Khách | *(Đã gỡ ở `20261216052027_DropAddressBook`)* Sổ địa chỉ nhiều địa chỉ đã bị xóa; hiện Checkout tự điền sẵn tên/SĐT/địa chỉ từ hồ sơ `KhachHang` để sửa trực tiếp trên form. | ĐÃ GỠ | [25](minh-chung/demo/25-dia-chi-loi-validate.png), [26](minh-chung/demo/26-dia-chi-da-luu.png) *(ảnh lịch sử)* |
| 12 | Khách | Nhập mã giảm giá sai và thấy lỗi | PASS | [29](minh-chung/demo/29-ma-giam-gia-sai-bao-loi.png) |
| 13 | Khách | Mã giảm giá đúng `DEMO10` gắn vào đơn quà tặng DH05 | PASS | [28b](minh-chung/demo/28b-qua-tang-form.png), [47](minh-chung/demo/47-admin-don-hoan-tat.jpg) |
| 14 | Khách | Đặt COD tặng quà: người nhận riêng, lời nhắn, gói quà, ẩn giá; DH05 xuất hiện trong quản trị | PASS | [28](minh-chung/demo/28-thanh-toan-dau-trang.png), [30](minh-chung/demo/30-lich-su-don-hang.png), [46](minh-chung/demo/46-admin-don-hang.jpg) |
| 15 | Khách | *(Đã gỡ phần tra cứu đơn công khai `/OrderTracking` ở PR #119)* `GET /OrderTracking` nay chuyển hướng về `/Orders/History` (chỉ xem đơn sau khi đăng nhập); phần lịch sử đơn `/Orders/History` vẫn hoạt động bình thường. | ĐÃ GỠ (phần công khai) | [30](minh-chung/demo/30-lich-su-don-hang.png); [31b](minh-chung/demo/31b-theo-doi-sai-sdt.png), [31c](minh-chung/demo/31c-theo-doi-ket-qua.png) *(ảnh lịch sử)* |
| 16 | Khách | Quiz tìm túi và kết quả | PASS | [32](minh-chung/demo/32-quiz-tim-tui.png), [33](minh-chung/demo/33-quiz-ket-qua.png) |
| 17 | Khách | Chatbot: mở khung, hiển thị gợi ý 2 túi tote kèm giá và nút “Xem chi tiết”; trợ lý AI báo đang bận nên dùng gợi ý nhanh của cửa hàng (chưa cấu hình khóa AI) | PASS | [58](minh-chung/demo/58-chatbot-goi-y.jpg) |
| 18 | Khách | *(Đã gỡ ở `20261216041041_DropCustomDesign`)* Yêu cầu thiết kế riêng đã bị xóa khỏi hệ thống. | ĐÃ GỠ | [62](minh-chung/demo/62-thiet-ke-rieng-da-gui.jpg) *(ảnh lịch sử)* |
| 19 | Khách | Trang 404 thân thiện | PASS | [34](minh-chung/demo/34-loi-404.jpg) |
| 20 | Admin | Tab/profile riêng, đăng nhập và bảng điều khiển | PASS | [40](minh-chung/demo/40-admin-sau-dang-nhap.png), [45](minh-chung/demo/45-admin-dashboard.jpg) |
| 21 | Admin | Thấy DH05; chuyển `Chờ duyệt → Đang giao → Hoàn tất`, UI báo thành công và COD thành đã thanh toán | PASS | [46](minh-chung/demo/46-admin-don-hang.jpg), [47](minh-chung/demo/47-admin-don-hoan-tat.jpg) |
| 22 | Khách | Sau khi admin chuyển DH04 sang Hoàn tất, lịch sử của đúng tài khoản chủ đơn (`kiemthu_20261213b`) hiện timeline 3 bước xanh, “Hoàn tất”, “Đã thanh toán” (ảnh đo ở 390 px) | PASS | [59](minh-chung/demo/59-mobile-dat-cod-thanh-cong.jpg) (trước khi duyệt), [60](minh-chung/demo/60-timeline-khach-hoan-tat.jpg) |
| 23 | Admin | Tạo sản phẩm TX16 với ảnh JPEG nhỏ hợp lệ, chọn loại/thương hiệu và checkbox; sửa giá và tồn kho | PASS | [48](minh-chung/demo/48-admin-san-pham-gia-sai.jpg), [49](minh-chung/demo/49-admin-them-san-pham.jpg) |
| 24 | Admin | Giá âm trên form sản phẩm: server/trình duyệt giữ form và hiện thông báo đỏ “Đơn giá phải từ 1.000đ đến 1.000.000.000đ.” dưới ô giá | PASS | [63](minh-chung/demo/63-admin-gia-am-validate.jpg) |
| 25 | Admin | Trang loại túi / thương hiệu | PASS | [50](minh-chung/demo/50-admin-danh-muc.jpg) |
| 26 | Admin | Thêm loại túi mới (LT08), đổi tên “Túi kiểm thử demo” → “Túi kiểm thử đã sửa”; thêm thương hiệu mới (TH06) và đổi tên thành “Thương hiệu kiểm thử đã sửa”; cả hai hiện trong danh sách | PASS | [66](minh-chung/demo/66-admin-them-sua-loai-thuong-hieu.png) |
| 27 | Admin | Tạo mã giảm giá `DEMO10`; mở form khuyến mãi mới có nhóm, radio, ngày lễ gợi ý | PASS | [44](minh-chung/demo/44-admin-khuyen-mai-da-luu.png), [55](minh-chung/demo/55-admin-khuyen-mai-form-moi.jpg) |
| 28 | Admin | Lập phiếu nhập 5 cái “Túi tote nam nữ Jamlos”: tồn 11 → 16, lịch sử tồn có dòng “Nhập +5” tham chiếu mã phiếu (nhấn Lưu lần đầu chưa gửi; lần hai chỉ tạo đúng 1 phiếu). Cột “Tham chiếu” dài đè lên cột “Lúc” (lỗi giao diện nhẹ) | PASS | [67](minh-chung/demo/67-admin-nhap-kho-lich-su-ton.png) |
| 29 | Admin | Doanh thu và xuất CSV | PASS | [45](minh-chung/demo/45-admin-dashboard.jpg); trình duyệt báo tải `doanh-thu.csv` |
| 30 | Admin | *(Đã gỡ ở PR #108)* Bước trước đây kiểm trang quản trị Cấu hình cửa hàng và Phí vận chuyển theo vùng; hai trang này đã bị gỡ, cấu hình chuyển sang khối `StoreSettings` trong `appsettings.json` và cửa hàng miễn phí vận chuyển cho mọi đơn. | ĐÃ GỠ | — |
| 31 | Phân quyền | Tài khoản khách `minhquan` mở `/Admin` bị chuyển tới `AccessDenied` | PASS | [53](minh-chung/demo/53-khach-bi-chan-admin.jpg) |
| 32 | Phân quyền | Đăng nhập `dk_test1` (không phải chủ đơn) mở đúng route thật `/Orders/PrintSlip/4`, `/Orders/Payment/4`, `/Orders/PaymentStatus/4`, `/Orders/PaymentQr/4` của DH04 → đều trả trang “Không tìm thấy”; đối chứng: cùng tài khoản mở `/Orders/PrintSlip/5` (đơn của chính mình) → “Phiếu giao hàng #DH05”; chưa đăng nhập → chuyển tới trang Đăng nhập | PASS | [61](minh-chung/demo/61-khach-khac-khong-xem-don.jpg) (404 trên route sai, chỉ tham khảo), [64](minh-chung/demo/64-khach-khac-printslip-404.png) |
| 33 | Mobile | Viewport 390 px: trang chủ hiển thị menu hamburger và danh sách sản phẩm | PASS | [54](minh-chung/demo/54-mobile-trang-chu.jpg) |
| 34 | Mobile | Viewport 390×844, tài khoản `dk_test1`: chi tiết túi → thêm giỏ → thanh toán → COD → xác nhận hộp thoại → tạo DH05 “Chờ duyệt”, DB có đơn COD *(ở lượt chạy 13/12/2026 có bước chọn khu vực giao, đã gỡ ở PR #108 do miễn phí vận chuyển mọi đơn)* | PASS | [65](minh-chung/demo/65-mobile-390-cod-dat-thanh-cong.png) |

**Tổng (đối chiếu 34 bước với bản `main` hiện tại): 30 PASS, 0 FAIL, 0 CHƯA, 4 ĐÃ GỠ (#11 sổ địa chỉ, #15 phần tra cứu đơn công khai, #18 thiết kế riêng, #30 cấu hình & phí vận chuyển).** Ghi chú: bước 08 chuyển từ FAIL sang PASS vì lỗi 500 không tái hiện được (xem mục Lỗi), không phải vì đã sửa mã. Toàn bộ ảnh trong `Docs/minh-chung/demo/` là bằng chứng chụp tại thời điểm 13/12/2026; trong đó **10 ảnh lịch sử của 5 tính năng đã gỡ** (`24-so-dia-chi.png`, `25-dia-chi-loi-validate.png`, `26-dia-chi-da-luu.png`, `31-theo-doi-don-cong-khai.png`, `31b-theo-doi-sai-sdt.png`, `31c-theo-doi-ket-qua.png`, `51-admin-cau-hinh.jpg`, `52-admin-phi-van-chuyen.jpg`, `62-thiet-ke-rieng-da-gui.jpg`, `68-thu-cu-da-gui.png`) chỉ giữ để truy vết lịch sử, **không dùng làm ảnh dự phòng khi thuyết trình**. Nhóm nên chạy lại một lượt demo đầy đủ trên bản 26 DbSet hiện tại trước khi nộp.

## Lỗi và bất thường

| Mức | Hiện tượng / cách tái hiện | Bằng chứng |
|---|---|---|
| Đã đóng (không tái hiện) | Lỗi “đăng ký → trang lỗi máy chủ”: ảnh 09c thực chất là trang validate (sai tên đăng nhập/SĐT/mật khẩu), không phải trang 500. Đã thử bằng HTTP thật với DB mới: tài khoản mới; tên và email trùng; SĐT trùng (được phép); email có `+`, dấu nháy; họ tên chứa HTML, Unicode, emoji; `ReturnUrl` lạ (`//evil.com`, `javascript:`, ký tự `%00`); đăng ký hai lần liên tiếp; 4 request song song cùng tên/email (1 thành công, 3 nhận thông báo trùng, log chỉ ghi lỗi khóa duy nhất đã được xử lý); chế độ `Auth:RequireEmailVerification=true` khi chưa cấu hình SMTP (chuyển tới trang nhập mã, không lỗi). Không có exception 500 trong log; ngoại lệ duy nhất là cảnh báo timeout của `StartupWarmup`, không liên quan. Nếu lỗi tái diễn cần log `fail:` kèm thời điểm. | [09c](minh-chung/demo/09c-dang-ky-loi-may-chu.png), [57](minh-chung/demo/57-dang-ky-moi-thanh-cong.jpg) |
| Thấp | Gửi biểu mẫu đăng ký quá 10 lần trong 10 phút từ một IP bị giới hạn tốc độ: server trả 429 với JSON thô, không phải trang thân thiện. Dễ gặp khi trình diễn thử nhiều lần; chưa sửa. | Quan sát khi chạy lại bằng HTTP |
| Đã gỡ (PR #108) | Trước đây có bất đồng bộ giữa ngưỡng miễn phí ship và “Nội dung thông báo” trên trang quản trị cũ; ở PR #108 đã gỡ trang quản trị cấu hình/bảng phí và áp dụng miễn phí vận chuyển cho mọi đơn (không ngưỡng). | — |
| Thấp | Trang Lịch sử tồn kho: mã phiếu dài ở cột “Tham chiếu” đè lên cột “Lúc” ở 1280 px. | [67](minh-chung/demo/67-admin-nhap-kho-lich-su-ton.png) |
| Thấp | Trợ lý AI của chatbot báo “đang bận” vì chưa cấu hình khóa; chỉ còn gợi ý nhanh. | [58](minh-chung/demo/58-chatbot-goi-y.jpg) |
| Thấp | Một số thông báo kỹ thuật trong console là tiếng Anh từ SignalR (`Normalizing`, `WebSocket connected`); không thấy lỗi console trong mẫu đã đọc. | Console tab admin sau bước 30 |
| Chưa xác định | Chưa đo thời gian từng trang bằng cùng phương pháp nên không khẳng định trang nào chậm trên 500 ms; chưa kiểm toán tương phản và kích thước vùng bấm bằng công cụ đo. | — |

## Kịch bản thuyết trình quản trị (3–4 phút)

1. Mở profile admin riêng, giải thích khách và admin có phiên độc lập; cho xem dashboard và biểu đồ doanh thu, xuất `doanh-thu.csv`.
2. Vào Đơn hàng, mở DH05, chỉ ra người nhận quà, lời nhắn, phí gói quà và tổng tiền. Chuyển lần lượt sang Đang giao và Hoàn tất; mở lại lịch sử của đúng khách để đối chiếu timeline khi trình diễn trực tiếp.
3. Vào Sản phẩm, lọc TX16, sửa giá/tồn; trên form thêm chỉ ra ảnh đại diện, loại, thương hiệu, dịp tặng và thông số.
4. Vào Khuyến mãi, chỉ mã toàn đơn `DEMO10`, form mới chia nhóm thông tin, giới hạn, thời gian và sản phẩm áp dụng.
5. Giải thích cửa hàng miễn phí vận chuyển cho mọi đơn hàng (không ngưỡng); cấu hình cửa hàng nằm trong `appsettings.json` (khối `StoreSettings`), không còn trang quản trị Cấu hình cửa hàng hay Phí vận chuyển.
6. Mở `/Admin` trong phiên khách để chứng minh bị chặn.

## 10 câu hỏi giảng viên có thể hỏi

1. Vì sao tách `BaSau_Demo` khỏi DB phát triển? — Để thao tác xóa/sửa đơn mẫu không ảnh hưởng dữ liệu làm việc.
2. Quyền admin được kiểm ở đâu? — Tại các action/attribute ủy quyền phía server; chứng minh bằng trang AccessDenied khi dùng tài khoản khách.
3. Nếu khách sửa URL mã đơn của người khác thì sao? — Các route đơn (`/Orders/PrintSlip|Payment|PaymentStatus|PaymentQr/{id}`) trả trang không tìm thấy cho người không sở hữu, vẫn trả phiếu cho chủ đơn (bước 32).
4. Giảm giá có ảnh hưởng đến tổng thế nào? — DH05 thể hiện giá hàng, phí quà và tổng sau ưu đãi; cần chỉ rõ trên trang checkout khi thuyết trình.
5. Vì sao có trạng thái `Đang giao` trước `Hoàn tất`? — UI giới hạn chuyển trạng thái theo bước và khóa đơn khi hoàn tất.
6. Đơn COD được đánh dấu thanh toán lúc nào? — Khi admin chuyển sang Hoàn tất, trang chi tiết đã báo Đã thanh toán.
7. Ảnh sản phẩm được kiểm tra thế nào? — Form ghi định dạng JPG/JPEG/PNG/WEBP và tối đa 2 MB; lượt này upload JPEG 1,5 KB thành công.
8. Phí vận chuyển và cấu hình cửa hàng hiện được quản lý thế nào? — Cửa hàng miễn phí vận chuyển cho mọi đơn hàng (không ngưỡng, không tính phí theo khu vực); cấu hình cửa hàng đọc từ khối `StoreSettings` trong `appsettings.json` hoặc biến môi trường, không còn trang quản trị.
9. Có ngăn đặt đơn trùng và giá đổi giữa checkout không? — Cần giải thích từ `OrdersController` và kiểm thử riêng; lượt browser này không chứng minh được.
10. Báo cáo doanh thu có xuất dữ liệu được không? — Nút Tải CSV tạo download `doanh-thu.csv`; cần mở file để đối chiếu số khi trình diễn chính thức.

## Rủi ro khi demo và việc còn lại

- Chuẩn bị DB demo mới sẽ mất DH05, TX16 và `DEMO10`; khi trình diễn phải chạy lại trình tự tạo dữ liệu.
- Dữ liệu seed có ngày khuyến mãi cố định; kiểm tra thời hạn trước khi dùng mã. Không chụp trang đăng nhập vì trang đó hiện mật khẩu tài khoản mẫu bằng văn bản.
- Chuẩn bị lại dữ liệu demo nếu DB bị xóa; tài khoản thử `dk_*`, `kiemthu_*` chỉ tồn tại trong DB demo đã dọn.
- Trình duyệt Orca bật hộp thoại xác nhận khi đặt hàng; cần `dialog accept` khi tự động hóa.
- Lưu ý sau PR #108: trang quản trị cấu hình và phí vận chuyển (`StoreSettingsService` cũ) đã được gỡ; cửa hàng miễn phí vận chuyển cho mọi đơn hàng và cấu hình đọc từ `StoreSettings` trong `appsettings.json`.

## Dọn dẹp

Lượt tiếp theo: đã dừng app cổng 5810 và DROP `BaSau_Demo` (xem lệnh kiểm tra cuối). Lượt trước: đã đóng ba tab demo, dừng phiên `dotnet run` trên cổng 5810, xóa ảnh upload tạm khỏi `wwwroot`, đưa `BaSau_Demo` về `SINGLE_USER` rồi `DROP DATABASE`. Truy vấn cuối trả về 0 DB tên `BaSau_%`; các tiến trình `dotnet` còn thấy thuộc worktree khác, không thuộc phiên demo này.
