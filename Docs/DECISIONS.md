# Nhật ký quyết định kỹ thuật

Các mục dưới đây mô tả quyết định có dấu vết trong mã hoặc PR; không đại diện cho biên bản thảo luận của nhóm. Nguồn PR có thể tra bằng số PR trong kho GitHub.

## 1. Bỏ workflow GitHub Actions cho kami review

- **Bối cảnh:** Workflow đã thêm ở PR #52, rồi bổ sung nhánh bỏ qua khi thiếu khóa Anthropic ở PR #53.
- **Quyết định:** Xóa workflow và ghi rằng kami review chuyển sang chạy trên Orca.
- **Lý do:** Mô tả PR #55 cho biết không cần workflow GitHub Actions dùng khóa nữa.
- **Hệ quả:** Không còn workflow kami review trong GitHub Actions; quy trình review trên Orca phụ thuộc vào cấu hình bên ngoài repo, chưa xác minh trạng thái vận hành hiện tại.
- **Nguồn:** PR #52, #53, #55; commit `0dc8c94`.

## 2. Phục vụ WebP theo nội dung yêu cầu

- **Bối cảnh:** URL ảnh `.png` đã xuất hiện trong dữ liệu và view.
- **Quyết định:** `WebpNegotiationMiddleware` phục vụ `.webp` khi trình duyệt chấp nhận, giữ URL và PNG dự phòng.
- **Lý do:** Tránh đổi đường dẫn trong DB, seed và view khi tối ưu ảnh.
- **Hệ quả:** Có hai biến thể tài nguyên, phản hồi cần `Vary: Accept`.
- **Nguồn:** PR #59; `Middleware/WebpNegotiationMiddleware.cs`.

## 3. Bỏ lazy loading ở vùng ảnh tự chuyển

- **Bối cảnh:** PR #59 thêm lazy loading cho nhiều ảnh.
- **Quyết định:** Bỏ `loading="lazy"` ở băng chuyền sản phẩm và hero slider, giữ ở lưới tĩnh.
- **Lý do:** Mô tả PR #60 ghi nhận ảnh ở slide xa có thể hiện trễ hoặc để ô trống.
- **Hệ quả:** Ảnh của hai vùng tự chuyển được nạp sớm hơn.
- **Nguồn:** PR #59, #60.

## 4. Ưu tiên chiến dịch khuyến mãi trước banner ngày lễ

- **Bối cảnh:** Trang chủ có chiến dịch và banner ngày lễ.
- **Quyết định:** Dùng banner chiến dịch khi đang hoạt động hoặc sắp bắt đầu trong 14 ngày; nếu không, chọn banner ngày lễ.
- **Lý do:** Thứ tự ưu tiên được thể hiện trực tiếp trong nhánh chọn banner; chưa có biên bản giải thích thêm.
- **Hệ quả:** Banner ngày lễ có thể không hiển thị khi chiến dịch đủ điều kiện.
- **Nguồn:** `Services/PromotionBannerService.cs`, dòng chọn `campaignBanner` và `SelectHoliday`.

## 5. Giải xung đột khi gộp tra cứu đơn

- **Bối cảnh:** PR #41 gộp phần tra cứu đơn của Quân từ nhánh `feat/mo-rong-moi`.
- **Quyết định:** Ở `Views/Orders/History.cshtml`, giữ các `@using` của main và thêm CSS của nhánh mới; ở `wwwroot/css/site.css`, giữ cả stepper và footer.
- **Lý do:** Hai nhánh cùng sửa các vùng đó và mỗi phần phục vụ chức năng riêng.
- **Hệ quả:** Bảo toàn giao diện tiến trình đơn và footer mới. PR còn sửa fixture của hai bài test tra cứu đơn.
- **Nguồn:** Mô tả PR #41.

## 6. Thiết lập HTTP security headers và chưa áp dụng CSP cứng

- **Bối cảnh:** Rà soát bảo mật ghi nhận ứng dụng thiếu các HTTP response header cơ bản (`X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy`, `Permissions-Policy`).
- **Quyết định:** Thêm middleware đầu pipeline trong `Program.cs` dùng `Response.OnStarting` + `TryAdd` để gắn `X-Content-Type-Options: nosniff`, `X-Frame-Options: SAMEORIGIN`, `Referrer-Policy: strict-origin-when-cross-origin`, `Permissions-Policy: camera=(), microphone=(), geolocation=(self)`. Chưa đặt `Content-Security-Policy` cứng (và chưa bật Report-Only gây cảnh báo console).
- **Lý do:** Trang Checkout và Hồ sơ (`wwwroot/js/map.js`) dùng `navigator.geolocation.getCurrentPosition` kèm bản đồ Leaflet/OSM nên cần `geolocation=(self)`. Giao diện hiện có nhiều inline script/style (Razor views, Swagger UI), tài nguyên CDN (`cdn.jsdelivr.net`), SignalR WebSocket (`/hubs/*`), tile/API OpenStreetMap & Nominatim và ảnh VietQR; áp CSP cứng lúc này sẽ làm hỏng các tính năng trên.
- **Hệ quả:** Mọi phản hồi (trang HTML, chuyển hướng 302, file tĩnh, API) đều có lớp phòng vệ clickjacking/MIME-sniffing/referrer leak mà không làm hỏng SignalR, Checkout hay Swagger; muốn áp CSP sau này cần loại bỏ inline script hoặc gắn nonce.
- **Nguồn:** `DoAnLTW/DoAnLTW/Program.cs`, `DoAnLTW/DoAnLTW.Tests/Controllers/HttpPagesTests.cs`.

## 7. Chiến lược xử lý đồng thời (tháng 12/2026)

- **Không giữ hàng trong giỏ.** Giỏ chỉ cảnh báo tồn tại thời điểm xem; tồn kho chỉ trừ khi đặt hàng. Giữ hàng trong giỏ cần hạn, nhả hàng và tự dọn, trong khi phần lớn giỏ bị bỏ quên; người thua nhận thông báo rõ và giỏ vẫn còn.
- **Giữ hàng 30 phút cho đơn chuyển khoản chưa báo.** Đơn chuyển khoản trừ kho ngay nhưng không có hạn nên một đơn bỏ dở giữ món cuối vô thời hạn. Cấu hình `Orders:BankTransferHoldMinutes` (mặc định 30, 0 = tắt, đọc qua `IConfiguration`, không sửa `appsettings.json`); hạn = `ngayDat + hold`, không thêm cột. `PendingPaymentExpiryService` quét mỗi phút, hủy đơn `ChuyenKhoan` + `Chờ duyệt` + `ChuaThanhToan` quá hạn, hoàn kho, nối ghi chú hệ thống (không ghi đè ghi chú của khách) và thông báo khách. Đơn đã `ChoXacNhan`/`DaThanhToan` không bị hủy. Admin **không** xác nhận tiền cho đơn đã tự hủy (kho đã hoàn và có thể đã bán): hiện thông báo để hoàn tiền hoặc nhờ khách đặt lại; khách báo chuyển khoản vào đơn đã hủy được hướng dẫn liên hệ shop. Nếu báo chuyển khoản rơi đúng lúc quá hạn nhưng trước khi quét thì được chấp nhận (khóa đơn quyết định bên thắng).
- **Khóa ghi trước, Serializable, thử lại; không dùng trừ kho nguyên tử một câu lệnh.** Đã cân nhắc `UPDATE ... SET soLuong = soLuong - @n WHERE soLuong >= @n`, nhưng đơn hàng còn phải kiểm mã dùng một lần, tính giá theo khuyến mãi và tạo đơn trong cùng giao dịch Serializable, nên vẫn cần đọc sản phẩm. Giải pháp đơn giản nhất mà đúng: khóa khách (`sp_getapplock`) + khóa ghi các dòng sản phẩm theo thứ tự mã ngay đầu giao dịch, rồi đọc/ghi bình thường bằng EF; mọi lỗi thua cuộc đua còn lại (1205/1222/3960/concurrency) rollback và thử lại tối đa 3 lần, sau cùng báo thân thiện. `CHECK soLuong >= 0` là lưới cuối.
- **`rowversion` cho `TuiXach`.** Form sửa sản phẩm của Admin mang `RowVersion` (base64); lệch thì từ chối với thông báo tải lại trang, thay vì ghi đè số trừ kho. Chọn từ chối cả khi chỉ sửa tên (đơn giản, an toàn) thay vì trộn từng trường. Các luồng khác ghi `soLuong` qua đối tượng đã được khóa ghi nên không xung đột; `DbUpdateConcurrencyException` được thử lại ở `ConcurrencyGuard`. Migration `AddRaceSafetyConstraints` gộp rowversion, chỉ số duy nhất (tên đăng nhập, email, tên loại/thương hiệu, khóa đặt hàng) và đổi khóa ngoại xóa dây chuyền sang `Restrict`; migration dừng với thông báo rõ nếu dữ liệu hiện có đã trùng (không tự xóa dữ liệu).
- **Khóa đặt hàng một lần và xác nhận giá.** Trang Checkout sinh `KhoaDatHang`; cùng khóa chỉ tạo một đơn và lần gửi lại trả đơn đã tạo. Form cũng mang tổng tạm tính và cờ VIP khách đã thấy: chỉ để so sánh, lệch thì không đặt và hiện lại trang với số mới.
- **`READ COMMITTED` mặc định, không bật `READ_COMMITTED_SNAPSHOT`.** Không dùng `NOLOCK`; các luồng nhạy cảm dùng `Serializable`. Bật snapshot cần đổi cấu hình CSDL dùng chung và không giúp các luồng đã dựa vào khóa ghi.
- **Nhận việc nguyên tử bằng khóa đơn thay vì `UPDATE ... WHERE trạng_thái_cũ`.** Mỗi thao tác đổi trạng thái đơn lấy khóa ứng dụng của đơn rồi kiểm lại trạng thái trong giao dịch; kết quả giống nhận việc bằng cập nhật có điều kiện nhưng dùng chung được với hoàn kho và thông báo.
- **Nguồn:** `Services/ConcurrencyGuard.cs`, `Services/OrderService.cs`, `Services/PendingPayment.cs`, `Areas/Admin/Services/*`, `DoAnLTW.Tests/Services/*SqlServerTests.cs`.

## Bài học có chứng cứ

- PR #52–#55 cho thấy workflow phụ thuộc khóa cần xử lý trường hợp thiếu khóa trước khi dựa vào nó; PR #55 chuyển cơ chế review sang Orca. Trạng thái bot hiện tại cần kiểm tra ngoài repo.
- PR #59–#60 cho thấy lazy loading cần kiểm tra theo hành vi từng vùng ảnh, đặc biệt vùng tự chuyển.
- PR #41 cho thấy khi gộp nhánh cần giữ phần có chức năng ở cả hai phía và chạy lại test liên quan.

## Mẫu bổ sung

<!-- TODO: nhóm điền khi có quyết định thật và nguồn kiểm chứng -->

| Bối cảnh | Quyết định | Lý do | Hệ quả | Nguồn PR/commit |
|---|---|---|---|---|
|  |  |  |  |  |
