# Nhật ký quyết định kỹ thuật

Hỗ trợ cả Somee/IIS và Azure App Service + Azure SQL; hướng dẫn và workflow Azure chưa kiểm chứng live.

## Bài học có chứng cứ

| Việc gặp phải | Cách nhóm xử lý | Kinh nghiệm cho lần sau |
| --- | --- | --- |
| Workflow review thiếu khóa nên có thể chạy lỗi. | Thêm điều kiện bỏ qua khi thiếu khóa rồi chuyển review sang Orca. | Kiểm tra cấu hình trước khi dùng workflow làm bước bắt buộc. [PR #53](https://github.com/quan02077/Do_An_LTW/pull/53) · [PR #55](https://github.com/quan02077/Do_An_LTW/pull/55) |
| Ảnh trong slider có thể chưa tải kịp khi tự chuyển. | Ưu tiên tải ảnh cần để slider đổi ảnh đúng lúc. | Thử trên trình duyệt sau mỗi thay đổi cách tải ảnh. [PR #59](https://github.com/quan02077/Do_An_LTW/pull/59) · [PR #60](https://github.com/quan02077/Do_An_LTW/pull/60) |
| Hai nhánh cùng sửa trang lịch sử đơn và CSS. | Giữ phần tiến trình đơn và footer của cả hai phía, rồi sửa và chạy lại test tra cứu. | Đọc thay đổi hai bên trước khi giải xung đột. [PR #41](https://github.com/quan02077/Do_An_LTW/pull/41) |

### Hai bài học nhóm tự rút ra

1. **Tách nhánh theo đầu việc.** Ban đầu nhóm có commit trực tiếp lên `main`. Lần sau, nhóm sẽ tạo nhánh riêng cho từng phần và mở PR để cả nhóm xem trước khi gộp. [Quy trình Git](../CONTRIBUTING.md)
2. **Học thêm cách tối ưu web và tự viết unit test.** Nhóm muốn biết cách đo chỗ nào tải chậm và thử lại sau khi sửa. Hiện unit test có AI hỗ trợ, nên nhóm muốn tập tự viết ca kiểm thử và giải thích được mỗi ca đang kiểm tra điều gì. [Kết quả đo hiệu năng](PERFORMANCE.md) · [Kế hoạch kiểm thử](TESTPLAN.md)

## Yêu cầu thiết kế và báo giá (đã gỡ)

Ảnh tham khảo lưu ngoài web root và được phục vụ qua controller có kiểm quyền. Báo giá chỉ chuyển từ Mới; khách chỉ có thể chấp nhận/từ chối báo giá của chính mình; hoàn tất chỉ từ Chấp nhận. `UPDATE` có điều kiện làm claim nguyên tử, nên hai nhân viên không thể cùng ghi báo giá. Tệp mới tạo được xóa nếu ghi CSDL thất bại.

## Thông số và so sánh sản phẩm

Thông số gộp vào `TuiXach` thành sáu cột nullable vì quan hệ 1–1 không cần bảng riêng. Migration chép dữ liệu cũ và chép ngược khi rollback. Danh sách so sánh và đã xem lưu ID trong cookie HttpOnly; server giới hạn số lượng và tra lại dữ liệu từ CSDL.

## P12. Một địa chỉ hồ sơ cho mỗi khách

Bỏ sổ địa chỉ nhiều địa chỉ để giảm một bảng cho đồ án học phần. Checkout lấy tên, số điện thoại, địa chỉ từ `KhachHang`; khách sửa tay trong form và cập nhật địa chỉ hồ sơ ở trang cá nhân (giới hạn 255 ký tự). Đặt hàng không ghi đè hồ sơ.

## Một sản phẩm có thể dùng cho nhiều dịp tặng

`DipTang.Slug` duy nhất để tạo URL ổn định; bảng nối `TuiXachDipTang` có khóa ghép để không gắn trùng. Form Admin sửa danh sách dịp cùng sản phẩm và vẫn dùng `RowVersion` hiện có để ngăn ghi đè khi lưu đồng thời. Các dịp mặc định được seed idempotent; chỉ mẫu sản phẩm seed nhận diện bằng tên được gắn dịp mẫu.

## Cách gắn nhãn sản phẩm

Nhãn Bán chạy lấy top 5 theo số lượng bán 30 ngày, bỏ đơn đã hủy; cache 2 phút giảm truy vấn. Ngày tạo thêm vào sản phẩm; bản ghi cũ nhận mốc năm 0001 để không bị gắn nhãn Mới sai khi nâng cấp. Nhãn thủ công VIP/Cao cấp độc lập với nhãn tự tính.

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
- **Quyết định:** Thêm middleware đầu pipeline trong `Program.cs` dùng `Response.OnStarting` + `TryAdd` để gắn `X-Content-Type-Options: nosniff`, `X-Frame-Options: SAMEORIGIN`, `Referrer-Policy: strict-origin-when-cross-origin`, `Permissions-Policy: camera=(self), microphone=(), geolocation=(self)` tại `/Admin/ScanOrder` và `camera=(), microphone=(), geolocation=(self)` trên các route khác. Chưa đặt `Content-Security-Policy` cứng (và chưa bật Report-Only gây cảnh báo console).
- **Lý do:** Trang Checkout và Hồ sơ (`wwwroot/js/map.js`) dùng `navigator.geolocation.getCurrentPosition` kèm bản đồ Leaflet/OSM nên cần `geolocation=(self)`. Giao diện hiện có nhiều inline script/style (Razor views, Swagger UI), tài nguyên CDN (`cdn.jsdelivr.net`), SignalR WebSocket (`/hubs/*`), tile/API OpenStreetMap & Nominatim và ảnh VietQR; áp CSP cứng lúc này sẽ làm hỏng các tính năng trên.
- **Hệ quả:** Mọi phản hồi (trang HTML, chuyển hướng 302, file tĩnh, API) đều có lớp phòng vệ clickjacking/MIME-sniffing/referrer leak mà không làm hỏng SignalR, Checkout hay Swagger; muốn áp CSP sau này cần loại bỏ inline script hoặc gắn nonce.
- **Nguồn:** `DoAnLTW/DoAnLTW/Program.cs`, `DoAnLTW/DoAnLTW.Tests/Controllers/HttpPagesTests.cs`.

## 7. Chiến lược xử lý đồng thời (tháng 12/2026)

- **Không giữ hàng trong giỏ.** Giỏ chỉ cảnh báo tồn tại thời điểm xem; tồn kho chỉ trừ khi đặt hàng. Giữ hàng trong giỏ cần hạn, nhả hàng và tự dọn, trong khi phần lớn giỏ bị bỏ quên; người thua nhận thông báo rõ và giỏ vẫn còn.
- **Giữ hàng 30 phút cho đơn chuyển khoản chưa báo.** Đơn chuyển khoản trừ kho ngay nhưng không có hạn nên một đơn bỏ dở giữ món cuối vô thời hạn. Cấu hình `Orders:BankTransferHoldMinutes` (mặc định 30, 0 = tắt, đọc qua `IConfiguration`, không sửa `appsettings.json`); hạn = `ngayDat + hold`, không thêm cột. `PendingPaymentExpiryService` quét mỗi phút, hủy đơn `ChuyenKhoan` + `Chờ duyệt` + `ChuaThanhToan` quá hạn, hoàn kho, nối ghi chú hệ thống (không ghi đè ghi chú của khách) và thông báo khách. Đơn đã `ChoXacNhan`/`DaThanhToan` không bị hủy. Admin **không** xác nhận tiền cho đơn đã tự hủy (kho đã hoàn và có thể đã bán): hiện thông báo để hoàn tiền hoặc nhờ khách đặt lại; khách báo chuyển khoản vào đơn đã hủy được hướng dẫn liên hệ shop. Nếu báo chuyển khoản rơi đúng lúc quá hạn nhưng trước khi quét thì được chấp nhận (khóa đơn quyết định bên thắng).
- **Khóa ghi trước, Serializable, thử lại; không dùng trừ kho nguyên tử một câu lệnh.** Đã cân nhắc `UPDATE ... SET soLuong = soLuong - @n WHERE soLuong >= @n`, nhưng đơn hàng còn phải kiểm mã dùng một lần, tính giá theo khuyến mãi và tạo đơn trong cùng giao dịch Serializable, nên vẫn cần đọc sản phẩm. Giải pháp đơn giản nhất mà đúng: khóa khách (`sp_getapplock`) + khóa ghi các dòng sản phẩm theo thứ tự mã ngay đầu giao dịch, rồi đọc/ghi bình thường bằng EF; mọi lỗi thua cuộc đua còn lại (1205/1222/3960/concurrency) rollback và thử lại tối đa 3 lần, sau cùng báo thân thiện. `CHECK soLuong >= 0` là lưới cuối.
- **`rowversion` cho `TuiXach`.** Form sửa sản phẩm của Admin mang `RowVersion` (base64); lệch thì từ chối với thông báo tải lại trang, thay vì ghi đè số trừ kho. Chọn từ chối cả khi chỉ sửa tên (đơn giản, an toàn) thay vì trộn từng trường. Các luồng khác ghi `soLuong` qua đối tượng đã được khóa ghi nên không xung đột; `DbUpdateConcurrencyException` được thử lại ở `ConcurrencyGuard`. Migration `AddRaceSafetyConstraints` gộp rowversion, chỉ số duy nhất (tên đăng nhập, email, tên loại/thương hiệu, khóa đặt hàng) và đổi khóa ngoại xóa dây chuyền sang `Restrict`; migration dừng với thông báo rõ nếu dữ liệu hiện có đã trùng (không tự xóa dữ liệu).
- **Khóa đặt hàng một lần và xác nhận giá.** Trang Checkout sinh `KhoaDatHang`; cùng khóa chỉ tạo một đơn và lần gửi lại trả đơn đã tạo. Form cũng mang tổng tạm tính và cờ VIP khách đã thấy: chỉ để so sánh, lệch thì không đặt và hiện lại trang với số mới.
- **`READ_COMMITTED_SNAPSHOT` theo cấu hình thực tế từng CSDL.** CSDL do EF Core tạo mới (như DB test LocalDB) có thể có `READ_COMMITTED_SNAPSHOT = ON`, trong khi `QL_TuiXach` trên máy dev hiện đang `OFF`. Không dùng `NOLOCK`/`READ UNCOMMITTED`; các luồng ghi nhạy cảm dùng tường minh `Serializable`, `sp_getapplock` và `WITH (UPDLOCK, ROWLOCK)` nên hành vi đúng ở cả hai chế độ mà không cần buộc đổi cấu hình CSDL dùng chung.
- **Nhận việc nguyên tử bằng khóa đơn thay vì `UPDATE ... WHERE trạng_thái_cũ`.** Mỗi thao tác đổi trạng thái đơn lấy khóa ứng dụng của đơn rồi kiểm lại trạng thái trong giao dịch; kết quả giống nhận việc bằng cập nhật có điều kiện nhưng dùng chung được với hoàn kho và thông báo.
- **Nguồn:** `Services/ConcurrencyGuard.cs`, `Services/OrderService.cs`, `Services/PendingPayment.cs`, `Areas/Admin/Services/*`, `DoAnLTW.Tests/Services/*SqlServerTests.cs`.

## 8. Proxy tải lười cho OSM/Nominatim

- **Bối cảnh:** Trước đây trình duyệt gọi trực tiếp `img.vietqr.io`, `tile.openstreetmap.org`, `nominatim.openstreetmap.org` và tải thư viện/phông từ `cdn.jsdelivr.net`, `fonts.googleapis.com`, `fonts.gstatic.com`. Khi mất mạng hoặc CDN/API chậm, giao diện mất kiểu dáng/biểu tượng, bản đồ và mã QR không hiện; đồng thời gọi trực tiếp Nominatim/OSM từ nhiều trình duyệt khó kiểm soát tốc độ và chính sách nhà cung cấp.
- **Quyết định:**
  1. `ApiCacheService` dùng bộ nhớ với **single-flight theo khóa**, **stale-while-error**, giới hạn mỗi mục 512 KB, toàn bộ 128 MB và LRU theo nguồn. Mục hết hạn logic còn tồn tại tối đa 7 ngày để dự phòng lỗi; `IMemoryCache` tự loại mục sau đó.
  2. **OSM Tile & Nominatim dùng proxy tải theo nhu cầu (lazy proxy), KHÔNG prefetch hàng loạt:** Chính sách sử dụng tile của OpenStreetMap và Nominatim nghiêm cấm cào dữ liệu/tải trước số lượng lớn, yêu cầu `User-Agent` định danh không chứa dữ liệu cá nhân, Nominatim tối đa 1 request/giây và bắt buộc giữ ghi công `© OpenStreetMap contributors`. Server kiểm chặt tham số (`z` trong `5..18`, `0 <= x,y < 2^z`, tọa độ trong khung Việt Nam, tuyệt đối không nhận URL/host từ client để chống SSRF), áp rate limit riêng (`geo-tile` 120/phút, `geo-reverse` 20/phút + `NominatimRateGate` toàn cục 1,1 giây/lượt) và giới hạn kho tile ≤ 64 MB.
  3. **VietQR tự sinh ở server (EMVCo NAPAS 247 + CRC16-CCITT + `QRCoder`):** Loại bỏ hoàn toàn phụ thuộc `img.vietqr.io`; endpoint `/Orders/PaymentQr/{maDH}` yêu cầu `[Authorize]`, chỉ trả mã QR cho chủ đơn chuyển khoản còn hiệu lực (chống IDOR) kèm `Cache-Control: private` và lưu ảnh PNG trong bộ nhớ.
  4. **LLM cache chỉ cho phần tư vấn an toàn (`ChatbotService`):** Chỉ tạo khóa từ hash tiêu chí cấu trúc do `ChatProductSearch` sinh + danh sách sản phẩm/giá/tồn kho (TTL 20 phút). Không lưu văn bản tự do của khách, mã đơn hay thông tin cá nhân; tự vô hiệu ngay khi giá hoặc tồn kho thay đổi.
  5. **Thư viện & phông CDN chuyển sang tệp cục bộ** (`wwwroot/lib/`, `wwwroot/font/`) để 0 request ra ngoài origin trên toàn bộ trang khách và quản trị chung (ngoại lệ duy nhất phát sinh sau này là `/Admin/ScanOrder` đang nạp `html5-qrcode@2.3.8` từ `unpkg.com` kèm SRI; nhập tay mã đơn vẫn hoạt động ngoại tuyến).
- **Hệ quả:** Ứng dụng hoạt động ngoại tuyến với tài nguyên tĩnh, VietQR, snapshot ngày lễ, ảnh banner và dữ liệu tile/địa chỉ còn trong bộ nhớ; giảm độ trễ và tránh vi phạm chính sách OSM/Nominatim. Cache tile, địa chỉ và LLM mất sau khi khởi động lại.
- **Nguồn:** `Services/ApiCacheService.cs`, `Services/VietQrService.cs`, `Services/GeoProxyService.cs`, `Controllers/GeoController.cs`, `Controllers/OrdersController.cs`, `Services/Chatbot/ChatbotService.cs`.

## 9. Bỏ bảng cache API và ngày lễ

- **Quyết định:** Migration `DropApiCacheAndNgayLe` bỏ `ApiCache` và `NgayLeCache`, đưa DbContext về 28 DbSet (sau đó `MergeBagSpecsIntoProduct` và `DropAddressBook` tiếp tục đưa mô hình về **26 thực thể / 26 `DbSet` + 1 bảng nối `TuiXachDipTang` = 27 bảng vật lý**). Ngày lễ ưu tiên bản mới đồng bộ từ Tallyfy trong `IMemoryCache`, kế đến snapshot thật 2026–2030 ngoài `wwwroot`, cuối cùng `CommercialHolidays`. Không thay đổi `BannerAnhCache`.
- **Vận hành:** `ExternalApis__OfflineMode=true` chặn Nominatim, OSM, Tallyfy, Pixabay và LLM; `ExternalApis__TimeoutSeconds` mặc định 3 giây cho HTTP của bốn dịch vụ đầu. Timeout riêng có chủ đích của LLM giữ nguyên.
- **Đánh đổi:** Cache API không tồn tại qua restart; khi offline ngay sau restart, tile/địa chỉ chưa có trả fallback, còn ngày lễ vẫn có snapshot và QR vẫn tạo được.

## Sổ kho

Lịch sử có dòng `Đầu kỳ` khi nâng cấp dữ liệu cũ, nhờ đó tổng biến động có nghĩa rõ ràng. Xóa sản phẩm sẽ xóa lịch sử tương ứng theo quan hệ hiện tại; nếu cần lưu lịch sử sau khi xóa sản phẩm, nên chuyển sang ngừng kinh doanh mềm ở giai đoạn sau.
## Bảo hành [Lịch sử — đã thay thế bởi `20261216034928_DropSerialTui`]

Trước khi bỏ serial, vòng đời đơn không có trạng thái “Đã giao”; `Hoàn tất` là thời điểm cấp serial. Số tháng bảo hành đọc từ `IOptions<StoreSettings>` (`appsettings.json`, trước PR #108 đọc từ bảng cấu hình đã gỡ) tại thời điểm cấp và lưu hạn cố định trên từng serial.

## Thu cũ, trả góp, email và mã giảm giá

- **G10 (biến thể sản phẩm) bỏ qua** vì rủi ro cao: chạm vào giỏ hàng, kho, đơn và hai luồng đua; để giai đoạn sau.
- **G3 Thu cũ [Lịch sử — đã gỡ bởi `20261216032256_DropTradeIn`]:** mã `TC-` là voucher cố định, dùng một lần, chỉ chủ sở hữu, hạn 90 ngày, không cộng dồn với VIP/khuyến mãi; hủy đơn thì hoàn lại voucher.
- **G4 Trả góp:** là công cụ tính số tiền tham khảo. Mục trả góp hiện khi sản phẩm có giá từ 3.000.000 đồng (`InstallmentService.MinPrice`) và đã có gói được bật (dữ liệu seed có 1 sản phẩm giá 3.500.000 đ để hiển thị widget khi demo).
- **G7 Xác minh email:** cờ `Auth:RequireEmailVerification` mặc định TẮT; tài khoản cũ mặc định đã xác minh. Nhật ký email ghi lúc xếp hàng đợi (trạng thái "Đã xếp hàng"), không lưu mã OTP.
- **G9 Khuyến mãi:** giới hạn mỗi người (mặc định 1), tổng lượt và đơn tối thiểu; bản ghi sử dụng gỡ khi hủy đơn, migration backfill từ đơn cũ.
- **Chatbot:** chỉ `installment` và `bag_finder` trả lời từ dữ liệu/tính năng hiện hành; `trade_in` và `custom_design` trả lời từ chối cố định trung thực do hai tính năng đã bị gỡ.
- **Cấu hình công khai dùng dữ liệu giả.** `EmailSettings:SenderEmail`, `BankTransfer:AccountNo` và `BankTransfer:AccountName` trong `appsettings.json` là giá trị giả; khi triển khai thật phải ghi đè bằng biến môi trường tương ứng trên host, không commit thông tin thật.
- **Đăng nhập demo:** mặc định tắt và allowlist chỉ có khách `minhquan`; quản trị phải được thêm tường minh trên DB demo, vì đăng nhập không mật khẩu có rủi ro chiếm quyền nếu bật trên site thật.

## Gộp bảng mã xác thực (`MaXacThucs`)

Mã OTP xác minh email và token đặt lại mật khẩu dùng chung bảng mã dùng một lần `MaXacThucs`, giảm từ 40 `DbSet` xuống 39 `DbSet`. Cột `Muoi` cho phép `NULL` vì OTP dùng muối HMAC theo từng mã còn token đặt lại mật khẩu lưu mã băm SHA-256. Chỉ mục duy nhất có lọc trên `MaTK` chỉ áp dụng cho `Loai = XacMinhEmail` để mỗi tài khoản chỉ có một OTP đang hiệu lực nhưng có thể có nhiều token đặt lại mật khẩu. `MaXacThucCleanupService` mặc định dọn các mã đã dùng và token đặt lại mật khẩu hết hạn mỗi 1 giờ (`Auth:VerificationCleanupHours`); các dòng OTP hết hạn được giữ thêm 24 giờ.

### Chuyển `StoreSettings` sang Options Pattern và miễn phí vận chuyển (15/12/2026)

Ba bảng `CauHinhCuaHang`, `NhatKyCauHinh` và `PhiVanChuyenKhuVuc` nằm ngoài phạm vi chấm điểm. Gỡ ba bảng này giảm mô hình từ 39 xuống 36 `DbSet`, đánh đổi bằng việc không còn giao diện Admin sửa cấu hình trực tiếp. `IOptions<StoreSettings>` đọc thông tin cửa hàng, phí gói quà, ngưỡng tồn thấp, số tháng bảo hành và thanh thông báo một lần khi khởi động, nên thay đổi cấu hình cần khởi động lại ứng dụng; thông tin tài khoản VietQR vẫn nằm dưới `BankTransfer` (`IConfiguration`, `BankTransfer__BankId`/`BankTransfer__AccountNo`/`BankTransfer__AccountName`). Tệp `appsettings.json` chỉ chứa giá trị mẫu công khai; khi triển khai phải dùng biến môi trường. Cửa hàng **miễn phí vận chuyển cho mọi đơn hàng mới** (không ngưỡng tối thiểu): đơn mới lưu `phiVanChuyen = 0`, `khuVucGiao = null`, `thoiGianGiaoDuKien = null`, và giao diện hiển thị `"Phí vận chuyển: Miễn phí"`; các đơn cũ giữ nguyên giá trị đã lưu.

## Gỡ tính năng thu cũ đổi mới (16/12/2026)

Tính năng nằm ngoài yêu cầu chấm điểm, ít phù hợp với cửa hàng túi xách và làm phức tạp luồng checkout. Gỡ tính năng này giảm mô hình từ 36 xuống 33 `DbSet`, đánh đổi bằng việc không còn đổi túi cũ lấy voucher. Áp dụng `20261216032256_DropTradeIn` xóa vĩnh viễn ba bảng thu cũ cùng dữ liệu; các đơn cũ giữ nguyên `maGiamGia` và `soTienGiamGia` đã ghi. Quyết định G3 ở trên mang tính lịch sử.

## Bảo hành không dùng số serial (16/12/2026)

`20261216034928_DropSerialTui` xóa bảng `SerialTuis` (giảm từ 33 xuống 32 `DbSet`). Tra cứu bảo hành dùng mã đơn và số điện thoại; hạn bảo hành bằng ngày đặt hàng cộng `StoreSettings.WarrantyMonths` (không có cột ngày giao thực tế). Đánh đổi: không theo dõi từng chiếc túi riêng lẻ, và nếu giao hàng trễ thì thời gian bảo hành thực tế có thể ngắn hơn vài ngày. Giữ nguyên `LichSuTonKho`, hook ghi sổ trong `DbContext`, lịch sử tồn kho và phiếu nhập kho vì không tái hiện được lỗi thực tế trong khi việc gỡ bỏ có rủi ro chạm vào luồng checkout. Quyết định bảo hành cũ ở trên mang tính lịch sử.

## Gỡ tính năng yêu cầu thiết kế riêng (`20261216041041_DropCustomDesign`)

Cửa hàng chỉ bán túi có sẵn, không sản xuất theo đơn đặt may riêng. Tính năng không thuộc tiêu chí chấm và CSDL phát triển không có yêu cầu hay ảnh tham khảo thật. Đã gỡ toàn bộ luồng khách/quản trị, hai bảng CSDL và lớp hỗ trợ lưu ảnh không còn dùng. Migration `Down` chỉ tạo lại lược đồ, không khôi phục dữ liệu đã xóa; ảnh đã tải lên trên máy phát triển (nếu có) không bị xóa tự động khỏi đĩa.

## QR mã đơn (16/12/2026)

Ý tưởng quét camera, chọn ảnh và nhập tay lấy từ view soát vé trong đồ án PHP công khai của chính người dùng (`quan02077/Do_An_PHP`, `Do_an_php/resources/views/admin/tabs/registrations.blade.php`). Triển khai lại bằng Razor và JS của ứng dụng này. QR chỉ chứa URL `/Warranty?maDon=DH…`, không chứa SĐT hoặc dữ liệu cá nhân; trang bảo hành vẫn yêu cầu SĐT để tra cứu. PNG do QRCoder phía server tạo, được giới hạn theo chủ đơn hoặc BackOffice. Không thay đổi cơ sở dữ liệu. Lưu ý: trang `/Admin/ScanOrder` hiện nạp `html5-qrcode@2.3.8` từ `unpkg.com` kèm SRI, header `Permissions-Policy` cho phép `camera=(self)` tại route này và chặn camera trên các route khác (`camera=()`), và mới chỉ kiểm thử tự động phần nhập tay mã `DHxx` (chưa kiểm chứng quét camera/tải ảnh trên thiết bị thật).

## Bỏ trang theo dõi đơn công khai (2026-12-16)

Vận chuyển bàn giao cho đơn vị bên thứ ba (ví dụ VNPost, Viettel Post); hệ thống chỉ ghi nhận trạng thái đơn, KHÔNG tích hợp API của hãng vận chuyển. Trang theo dõi đơn công khai (`/OrderTracking`) đã bị gỡ vì trả địa chỉ, SĐT, khung giờ giao và thông tin quà tặng cho bất kỳ ai biết mã đơn + SĐT; `GET /OrderTracking` nay chỉ chuyển hướng tới `/Orders/History` để khách xem lại đơn sau khi đăng nhập. Tra cứu bảo hành công khai tại `/Warranty` giữ nguyên bằng mã đơn + SĐT vì chỉ hiện tên túi, số lượng, ngày đặt, hạn bảo hành và thời gian còn lại (với đơn Hoàn tất). Mục 5 ở trên mang tính lịch sử.

## Xác nhận thông tin nhận hàng

**Quyết định:** khách phải xác nhận thông tin nhận hàng thì cửa hàng mới được duyệt đơn. **Lý do:** tránh giao nhầm địa chỉ hoặc số điện thoại sau khi đã duyệt. **Cách làm:** một cột `XacNhanThongTinLuc` trên `DonHang`, không thêm bảng, không thêm trạng thái đơn, không mã tra cứu hay OTP. Khóa đóng thì địa chỉ chỉ xem; hủy đơn không bị chặn; mọi vai trò back office chịu cùng quy tắc. **Đã bỏ có chủ đích:** hẹn giờ, tác vụ nền hay tự xác nhận theo thời gian. Hạn chế đã biết: nếu khách không xác nhận thì đơn đứng yên ở Chờ duyệt; nhân viên liên hệ khách hoặc hủy đơn và hoàn tiền thủ công. Hệ thống không có hẹn giờ hay tự xác nhận, đây là lựa chọn có chủ đích.

## SignalR: giới hạn kết nối/kích thước (2026-12-16)

Hai hub `/hubs/notifications` và `/hubs/support-chat` dùng chung giới hạn tường minh, đặt trong `Hubs/HubLimits.cs` và áp qua `AddSignalR`/`AddHubOptions` (có thể ghi đè bằng mục cấu hình `SignalR`): `MaximumReceiveMessageSize` 8 KB (mặc định ASP.NET là 32 KB; tin vượt giới hạn làm server ngắt kết nối), `MaximumParallelInvocationsPerClient` 1, `KeepAliveInterval` 15 giây, `ClientTimeoutInterval` 30 giây, `HandshakeTimeout` 15 giây, `EnableDetailedErrors` chỉ bật ở Development. Tin chat còn bị giới hạn 1000 ký tự và giới hạn tốc độ gửi theo tài khoản.

- **Ưu:** thông báo và chat đến tức thời, không phải tải lại trang; kết nối chết được dọn nhờ keep-alive/timeout; tin quá lớn không làm tràn bộ nhớ.
- **Nhược:** mỗi kết nối chiếm bộ nhớ trên server; chỉ có một server và không có backplane Redis nên không mở rộng ngang được; chưa kiểm thử tải; chưa giới hạn số kết nối đồng thời mỗi tài khoản/IP ở mức hub (việc còn lại, đợi PR #133 sửa hub).
- **Kiểm thử:** test xUnit kiểm `HubOptions` của cả hai hub; chưa có test ngắt kết nối do tin quá lớn vì project test chưa có thư viện SignalR client.
