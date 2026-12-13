# Ma trận rà soát validate

Trạng thái: rà soát ưu tiên theo rủi ro ngày 13/12/2026. Bảng ghi các luồng đã kiểm tra trực tiếp; chưa phải kiểm kê toàn bộ endpoint.

| Form/endpoint | Trường | Luật server | Luật client | Test |
|---|---|---|---|---|
| POST /Addresses/Add | Nhan, TenNguoiNhan, Sdt, DiaChi, TinhThanh | Nhãn thuộc danh sách; tên và địa chỉ không rỗng/khoảng trắng, độ dài 100/255; SĐT 10 số bắt đầu 0; tỉnh tối đa 100, không chỉ khoảng trắng; lọc theo khách, tối đa 10 địa chỉ | required, maxlength, type tel, pattern SĐT, thông báo gắn trường | AddressBookTests, gồm WhitespaceFieldsAreRejectedBeforeWriting |
| POST /Addresses/Update | id và các trường địa chỉ | Cùng luật Add; id phải thuộc khách hiện tại, không có trả 404 | Chưa có form sửa trên trang Index | AddressBookTests.LimitIsTen_AndOtherCustomerCannotTouchAddress |
| POST /Orders/Checkout | CheckoutViewModel | ModelState và OrderService kiểm tra giỏ, giá, mã giảm, tồn kho, sở hữu khách; antiforgery | Razor checkout có validation | OrderTests, GiftOrderTests, PromotionLimitTests |
| POST /CustomDesign/Create | CustomDesignInput, ảnh | ModelState; file qua ReferenceImageStorage; customer từ session; rate limit | Form Create | CustomDesignTests |
| POST /Admin/ShippingFee/Save | ShippingZoneEditModel | Required, độ dài, phí và ngưỡng có trần; role Admin, antiforgery | Razor Index | ShippingFeeTests |
| POST /Account/Login | TenDangNhap, MatKhau, ReturnUrl | Required; tối đa 50/100 ký tự; xác thực service; 10 lượt/phút/IP; chỉ redirect URL nội bộ | required, maxlength, lỗi gắn field | AuthBoundaryTests, HTTP đăng nhập khách/Admin |
| POST /Account/Register | tên, email, SĐT, mật khẩu | DataAnnotations, trùng tài khoản/email qua service, role luôn Customer; 5 lượt/10 phút/IP | Form Register và unobtrusive validation | AccountControllerValidationTests, HTTP dữ liệu sai |
| POST /Account/ForgotPassword, ResetPassword, VerifyEmail, ResendVerification | Email, token, mã OTP, mật khẩu | email tối đa 100; token tối đa 200; OTP đúng 6 số; rate limit; token dùng một lần qua service | type email/password, validation summary | AuthBoundaryTests, EmailVerificationTests, HTTP email/OTP sai |
| POST /Account/Profile, ChangePassword | họ tên, email, SĐT, ngày sinh, mật khẩu | Account ID lấy claim; service không tin VaiTro/MaKH form; kiểm ngày sinh và mật khẩu hiện tại | Profile form | AccountTests, HTTP đổi mật khẩu sai |
| GET/POST /OrderTracking | MaDonHang, SoDienThoai | mã DH hoặc số tối đa 10 chữ số; SĐT VN; GET và POST cùng validate; 10 lượt/10 phút/IP; tra cứu cần khớp cả mã và SĐT | Form tra cứu | OrderTrackingBoundaryTests, OrderTrackingTests |
| GET /Orders/PrintSlip, Payment, PaymentStatus; GET /Warranty/MyOrder | id | Lấy khách từ claim, service/DB lọc theo chủ; dữ liệu người khác trả 404 | Không áp dụng | OrderPaymentTests, WarrantyTests, HTTP khách A đọc đơn khách B |
| GET /CustomDesign/Detail, Image; GET /TradeIn/Lookup, Image | id, code | Lọc theo chủ sở hữu, dữ liệu người khác trả 404 | Không áp dụng | CustomDesignTests, TradeInTests, HTTP mã lạ |
| POST /Admin/Product/Add, Edit | tên, loại, thương hiệu, giá, tồn, ảnh | Tên không chỉ khoảng trắng; ID loại/thương hiệu >0 và tồn tại; giá/tồn có trần; ảnh kiểm đuôi/MIME/signature/kích thước trong service | Form Admin có validation | AdminInputBoundaryTests, AdminProductTests, HTTP giá/tồn âm |
| POST /Admin/Promotion/Add, Edit | tên, mã, %, ngày, giới hạn | Tên không chỉ khoảng trắng; % 1–100; ngày 2000–2100, kết thúc >= bắt đầu; giới hạn có trần | Form Admin | AdminInputBoundaryTests, PromotionLimitTests, HTTP % và ngày sai |
| POST /Admin/Category/* | tên loại, tên thương hiệu | Required, tối đa 100, không chỉ khoảng trắng; service kiểm trùng | Form Admin | AdminInputBoundaryTests, AdminCategoryTests |
| GET /api/shipping/quote | zoneId, province, district, subTotal | zoneId >0, tỉnh/quận tối đa 100, tổng 0–1 tỷ | Không áp dụng | ShippingApiBoundaryTests |
| POST /api/payments/webhook | body, timestamp, signature | Body tối đa 64KB, HMAC và thời gian xác thực trong service; miễn CSRF vì callback máy chủ | Không áp dụng | BankWebhookTests, HTTP thiếu chữ ký |
| GET /api/search/suggest, /api/geo/*, /Catalog/Quiz | q, tọa độ, tile, bộ lọc | SearchText cắt 100 ký tự; Geo kiểm phạm vi và rate limit; quiz chọn từ tập cố định trong service | Search/quiz UI | BagFinderTests, GeoProxyTests, HTTP q dài/tọa độ sai |
| Tất cả POST MVC trừ webhook | CSRF token | ValidateAntiForgeryToken | Form tạo token | PostAntiforgeryAuditTests |

## Còn cần rà soát

Các POST/API khác trong Controllers và Areas/Admin chưa được xác minh toàn diện theo từng trường và chưa có kiểm thử HTTP cho mọi trường hợp biên. Đặc biệt còn thiếu HTTP đổi trạng thái đơn, sổ kho, upload ảnh hợp lệ/sai magic bytes, checkout thành công và các ca đua trên app thật.
