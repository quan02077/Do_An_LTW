# Ma trận rà soát validate

Trạng thái: rà soát ưu tiên theo rủi ro ngày 13/12/2026 (ba đợt). Bảng ghi các luồng đã kiểm tra trực tiếp; chưa phải kiểm kê toàn bộ endpoint. Kết quả HTTP chi tiết nằm ở cuối [TESTPLAN.md](TESTPLAN.md).

| Form/endpoint | Trường | Luật server | Luật client | Test |
|---|---|---|---|---|
| POST /Addresses/Add | Nhan, TenNguoiNhan, Sdt, DiaChi, TinhThanh | Nhãn thuộc danh sách; tên và địa chỉ không rỗng/khoảng trắng, độ dài 100/255; SĐT 10 số bắt đầu 0; tỉnh tối đa 100, không chỉ khoảng trắng; lọc theo khách, tối đa 10 địa chỉ | required, maxlength, type tel, pattern SĐT, thông báo gắn trường | AddressBookTests, gồm WhitespaceFieldsAreRejectedBeforeWriting |
| POST /Addresses/Update | id và các trường địa chỉ | Cùng luật Add; id phải thuộc khách hiện tại, không có trả 404 | Chưa có form sửa trên trang Index | AddressBookTests.LimitIsTen_AndOtherCustomerCannotTouchAddress |
| POST /Orders/Checkout | CheckoutViewModel | ModelState và OrderService kiểm tra giỏ, giá, mã giảm, tồn kho, sở hữu khách; antiforgery | Razor checkout có validation | OrderTests, GiftOrderTests, PromotionLimitTests |
| POST /Account/Login | TenDangNhap, MatKhau, ReturnUrl | Required; tối đa 50/100 ký tự; xác thực service; 10 lượt/phút/IP; chỉ redirect URL nội bộ | required, maxlength, lỗi gắn field | AuthBoundaryTests, HTTP đăng nhập khách/Admin |
| POST /Account/Register | tên, email, SĐT, mật khẩu | DataAnnotations, trùng tài khoản/email qua service, role luôn Customer; 10 lượt/10 phút/IP (policy `auth-register` riêng, không chung với Quên/Reset mật khẩu) | Form Register và unobtrusive validation | AccountControllerValidationTests, HTTP dữ liệu sai |
| POST /Account/ForgotPassword, ResetPassword, VerifyEmail, ResendVerification | Email, token, mã OTP, mật khẩu | email tối đa 100; token tối đa 200; OTP đúng 6 số; rate limit; token dùng một lần qua service | type email/password, validation summary | AuthBoundaryTests, EmailVerificationTests, HTTP email/OTP sai |
| POST /Account/Profile, ChangePassword | họ tên, email, SĐT, ngày sinh, mật khẩu | Account ID lấy claim; service không tin VaiTro/MaKH form; kiểm ngày sinh và mật khẩu hiện tại | Profile form | AccountTests, HTTP đổi mật khẩu sai |
| GET/POST /OrderTracking | MaDonHang, SoDienThoai | mã DH hoặc số tối đa 10 chữ số; SĐT VN; GET và POST cùng validate; 10 lượt/10 phút/IP (chỉ tính POST hoặc GET có `maDon`/`sdt`; GET trang trống không tính; `maDon`/`sdt` chỉ gồm khoảng trắng vẫn tính lượt và trả lỗi "vui lòng nhập đầy đủ"); tra cứu cần khớp cả mã và SĐT | Form tra cứu | OrderTrackingBoundaryTests, OrderTrackingTests |
| GET /Orders/PrintSlip, Payment, PaymentStatus; GET /Warranty/MyOrder | id | Lấy khách từ claim, service/DB lọc theo chủ; dữ liệu người khác trả 404 | Không áp dụng | OrderPaymentTests, WarrantyTests, HTTP khách A đọc đơn khách B |
| POST /Admin/Product/Add, Edit | tên, loại, thương hiệu, giá, tồn, ảnh | Tên Required (chặn cả khoảng trắng, một thông báo duy nhất); ID loại/thương hiệu >0 và tồn tại; giá/tồn có trần (giá dùng `Range(typeof(decimal))`, số cực lớn không còn 500); ảnh kiểm đuôi/MIME/signature/kích thước trong service, lưu bằng tên GUID | Form Admin có validation | AdminInputBoundaryTests, AdminOverflowBoundaryTests, AdminProductTests, HTTP giá/tồn âm và quá lớn, upload giả/svg/php/6 MB/hợp lệ |
| POST /Admin/Promotion/Add, Edit | tên, mã, %, ngày, giới hạn | Tên Required (chặn cả khoảng trắng, một thông báo duy nhất); % 1–100; ngày 2000–2100, kết thúc >= bắt đầu; giới hạn có trần; đơn tối thiểu dùng `Range(typeof(decimal))` | Form Admin | AdminInputBoundaryTests, AdminOverflowBoundaryTests, PromotionLimitTests, HTTP % và ngày sai, đơn tối thiểu quá lớn |
| POST /Admin/Category/* | tên loại, tên thương hiệu | Required (chặn cả chỉ khoảng trắng, một lỗi chỉ hiện MỘT thông báo, không còn Validate() trùng), tối đa 100; service kiểm trùng | Form Admin | AdminInputBoundaryTests, AdminCategoryTests |
| GET /api/shipping/quote | zoneId, province, district, subTotal | zoneId >0, tỉnh/quận tối đa 100, tổng 0–1 tỷ | Không áp dụng | ShippingApiBoundaryTests |
| POST /api/payments/webhook | body, timestamp, signature | Body tối đa 64KB, HMAC và thời gian xác thực trong service; miễn CSRF vì callback máy chủ | Không áp dụng | BankWebhookTests, HTTP thiếu chữ ký |
| GET /api/search/suggest, /api/geo/*, /Catalog/Quiz | q, tọa độ, tile, bộ lọc | SearchText cắt 100 ký tự; Geo kiểm phạm vi và rate limit; quiz chọn từ tập cố định trong service | Search/quiz UI | BagFinderTests, GeoProxyTests, HTTP q dài/tọa độ sai |
| POST /Admin/Inventory/Receive; GET Inventory, Export, Home/RevenueCsv | RequestKey, ghi chú, dòng nhập, from/to | Khóa ≤ 64, ghi chú ≤ 300, số lượng 1–100.000, không trùng sản phẩm; idempotent theo khóa; ngày lọc kẹp 2000–2100 (`to` < 2000 hoặc `from` > 2100 trả tập rỗng, không kẹp thành ngày biên), RevenueCsv trả 400 ngoài khoảng | Form phiếu nhập | ReviewFixesTests, AdminOverflowBoundaryTests, HTTP nhập hợp lệ hai lần chỉ cộng một lần, ngày 0001/9999 |
| POST /Admin/AdminOrder/UpdateStatus, ConfirmPayment | id, trangThai | Chuyển trạng thái theo bảng hợp lệ, trạng thái lạ bị từ chối, hủy hoàn tồn đúng một lần, role BackOffice (ConfirmPayment chỉ Admin) | Nút theo trạng thái | AdminOrderAndDashboardTests, HTTP DH thật: sai luồng, `zzz`, hủy hai lần, khách gọi bị AccessDenied |
| POST /Admin/RoleManagement/SetStaff, SetVip | id, staff, vip | Chỉ Admin; không sửa Admin; id lạ báo lỗi; VIP cần đủ chi tiêu | Form quyền | RoleManagementTests, HTTP id 1/-1/99999/abc |
| POST /Wishlist/Toggle, ReviewUpsert, ReviewDelete; /Cart/Add, Update, Remove | maTui, soSao, maDG, số lượng, returnUrl | Mã khách lấy từ claim; sao 1–5, nội dung ≤ 1000; xóa đánh giá lọc theo chủ; số lượng 1–99; `returnUrl` qua `Url.IsLocalUrl` | Form chi tiết/giỏ | ReviewServiceTests, CartTests, HTTP khách khác xóa đánh giá, sản phẩm 0/âm/lạ, returnUrl `//`/`https://` |
| POST /api/payments/webhook (số tiền) | amount | Số tiền 0,01–1.000.000.000.000 (khớp `decimal(15,2)` và CHECK > 0), ngoài khoảng hoặc quá 2 chữ số thập phân (vd 1000.001) trả 400 `invalid_payload`, không làm tròn | Không áp dụng | BankWebhookTests.SignedAmountOutsideColumnRange, HTTP chữ ký thật |
| Mọi form (thông báo lỗi gán dữ liệu, 400/405, gửi hai lần) | số/ngày/GUID sai kiểu, token hết hạn, GET vào route POST | Thông báo `ModelBindingMessageProvider` tiếng Việt; 400/405 khi điều hướng HTML dựng trang tiếng Việt (`/Home/StatusPage`), API/hub giữ thân rỗng | `form-guard.js` khóa nút submit sau khi gửi (8 giây), mọi view có `asp-validation-for` nạp `_ValidationScriptsPartial` | ModelBindingMessagesTests, HttpPagesTests, StaticAssetsNoCdnTests, HTTP vòng 3 |
| Tất cả POST MVC trừ webhook | CSRF token | ValidateAntiForgeryToken | Form tạo token | PostAntiforgeryAuditTests |

## Còn cần rà soát

Danh sách trên vẫn chưa phải kiểm kê từng trường của mọi endpoint. Ba đợt HTTP có đăng nhập (đợt 3: client/Razor, XSS, giỏ/đặt hàng biên, phân trang/tìm kiếm, lỗi Production, log) đã bao phủ Auth, IDOR, Admin POST, webhook, API công khai, redirect và 404/500. Chưa kiểm tra bằng client thật: SignalR hub chat (chỉ đọc mã và negotiate), `aria-invalid`/`aria-describedby` (chưa gắn tự động), form-guard/jQuery Validate trong trình duyệt, reverse geocode (môi trường không có Internet, trả 503), gửi email thật, và các ca đua nhiều tài khoản trên giao diện (đã có test SQL Server thật cho phần đua).

Current behavior: both admin forms and the shipping quote API were removed. StoreSettings is validated at startup; shipping is free for all new orders (`phiVanChuyen = 0`).

G2 update (2026-12-16): check matched order code + phone, common mismatch message, owner-only MyOrder and order-date-based expiry. Serial checks above are historical.

## Kiểm chứng cache bộ nhớ và ngày lễ (16/12/2026)

| Luồng | Nguồn / fallback | Kiểm chứng |
| --- | --- | --- |
| Ngày lễ 2026–2030 | Bộ nhớ đồng bộ Tallyfy → snapshot JSON → `CommercialHolidays` | `NgayLeCacheTests`: năm ngoài phạm vi không gọi HTTP, JSON lỗi bỏ mục, lỗi API giữ bản cũ, snapshot đủ 5 năm |
| Reverse và tile | Cache bộ nhớ, stale tối đa 7 ngày; offline 503/204 | `GeoProxyTests`: fake handler đếm 0 lời gọi khi `ExternalApis__OfflineMode=true` |
| Chatbot | Bộ nhớ cho tư vấn đã kiểm bám dữ liệu; offline dùng fallback sản phẩm | `ChatbotLlmCacheTests` |
| Migration | Bỏ hai bảng cache, còn 28 DbSet | `DropApiCacheAndNgayLeMigrationTests`: `Up` trên bảng có dữ liệu và `Down` tạo lại schema/index |
