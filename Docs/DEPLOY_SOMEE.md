# Triển khai demo lên Somee (Windows/IIS, .NET 8, SQL Server của host)

Tài liệu này là đường đi ngắn nhất để **demo đủ tính năng trên Somee** mà không cần biến môi trường. Phần tổng quát (schema thủ công, reverse proxy, quyền thư mục) vẫn ở [DEPLOY.md](DEPLOY.md).

**Trạng thái kiểm chứng.** Đã thử trên máy dev: publish Release, chạy `ASPNETCORE_ENVIRONMENT=Production` trên LocalDB riêng với `appsettings.Production.json` bật migrate + seed, rồi mở trang chủ, danh mục, đăng nhập admin/nhân viên, `/demo` (đăng nhập nhanh) đều chạy được. **Chưa chạy trên Somee thật.** Mục [Chưa kiểm chứng](#chưa-kiểm-chứng-trên-somee-thật) liệt kê những gì còn phải thử.

## Nguyên tắc cấu hình (đọc trước)

Repo công khai, nên **không commit giá trị thật**. Thay cho biến môi trường:

| File | Commit? | Nội dung |
|---|---|---|
| `appsettings.json` | Có | Mọi khóa cấu hình, giá trị an toàn hoặc placeholder `"<điền-khi-deploy>"`, kèm chú thích. |
| `appsettings.Production.example.json` | Có | Mẫu đầy đủ khóa cần điền khi deploy. |
| `appsettings.Production.json` | **KHÔNG** (đã nằm trong `.gitignore`) | Giá trị thật và bí mật. Bạn tự tạo trên máy, upload cùng bản publish. |

ASP.NET Core nạp `appsettings.json` rồi `appsettings.Production.json` (khi môi trường là `Production`, mặc định của IIS/Somee) nên file Production ghi đè file chung. Biến môi trường vẫn ghi đè cả hai nếu bạn có dùng.

Giá trị dạng `<...>` (ví dụ `<điền-khi-deploy>`) được **coi là chưa cấu hình**: tính năng tương ứng tự tắt hoặc dùng dự phòng, app vẫn khởi động bình thường.

## Các bước

1. **Publish** (máy dev, .NET SDK 8):
   ```bash
   dotnet publish DoAnLTW/DoAnLTW/DoAnLTW.csproj -c Release -o publish
   ```
   SDK Web mặc định chép mọi `appsettings*.json` vào `publish/`, nên **không cần sửa csproj**. Đã xác minh: tạo thử `appsettings.Production.json` cạnh `appsettings.json` rồi publish, file xuất hiện trong thư mục publish.
2. **Tạo DB trên Somee**: trong bảng điều khiển Somee tạo database SQL Server, ghi lại chuỗi kết nối (server, tên DB, user, mật khẩu). Chuỗi nên có `TrustServerCertificate=True` nếu gặp lỗi chứng chỉ.
3. **Tạo `appsettings.Production.json`**: sao chép `appsettings.Production.example.json` (trong `publish/` hoặc `DoAnLTW/DoAnLTW/`) thành `appsettings.Production.json`, điền:
   - `ConnectionStrings:DefaultConnection`: chuỗi kết nối của Somee.
   - `Database:MigrateOnStartup` = `true` và `Database:SeedDemoData` = `true` (lần chạy đầu).
   - `Demo:AdminPassword`, `Demo:StaffPassword`, `Demo:CustomerPassword`: mật khẩu demo bạn tự chọn (tối thiểu 6 ký tự). Repo **không** chứa mật khẩu demo cho Production.
   - Tùy chọn theo bảng tính năng bên dưới (`Payments:WebhookSecret`, `EmailSettings:*`, `Chatbot:*:ApiKey`, `BankTransfer:*`...).
   - Muốn dùng trang `/demo`: `Demo:QuickLogin:Enabled` = `true` **và** `Demo:QuickLogin:AllowOutsideDevelopment` = `true`.
   - Muốn demo không phụ thuộc mạng ngoài: `ExternalApis:OfflineMode` = `true`.
4. **Upload** toàn bộ nội dung `publish/` (kèm `appsettings.Production.json`) lên thư mục gốc site qua FTP. Cấp quyền ghi cho `wwwroot/HinhAnh/` và `wwwroot/images/holiday-cache/` (xem [DEPLOY.md mục 6](DEPLOY.md#6-thư-mục-cần-quyền-ghi)).
5. **Lần chạy đầu**: mở trang chủ. App chạy `MigrateAsync()` (tạo schema) rồi seed dữ liệu mẫu khi CSDL còn trống. Log ghi một cảnh báo lớn `SEED DỮ LIỆU DEMO ĐANG CHẠY NGOÀI DEVELOPMENT`. Tài khoản tạo ra:
   | Tài khoản | Vai trò | Mật khẩu |
   |---|---|---|
   | `admin` | Quản trị viên | `Demo:AdminPassword` |
   | `nhanvien` | Nhân viên bán hàng | `Demo:StaffPassword` |
   | `minhquan`, `ngocanh`, `thanhhoa`, `quanghuy`, `thimai` | Khách hàng | `Demo:CustomerPassword` |
   
   Nếu thiếu mật khẩu admin/khách, seed bị bỏ qua và log báo lỗi rõ (app vẫn lên). Nếu migrate lỗi, log ghi nguyên nhân và seed không chạy; trang sẽ báo lỗi chứ không treo trắng.
6. **Sau lần chạy đầu**: sửa `appsettings.Production.json` đặt lại `MigrateOnStartup` và `SeedDemoData` = `false` (không bắt buộc vì seed chỉ chạy khi CSDL trống, nhưng tránh cảnh báo mỗi lần khởi động). Nếu migrate không chạy được trên Somee, dùng script SQL idempotent theo [DEPLOY.md mục 2](DEPLOY.md#2-tạo-schema-trong-db) rồi chỉ bật `SeedDemoData`.
7. **Kiểm tra** theo checklist bên dưới. **Sau buổi demo**: tắt `Demo:QuickLogin:Enabled`, đổi hoặc xóa mật khẩu demo.

> Đổi `appsettings.Production.json` trên IIS làm app khởi động lại; các cờ `Database:*` chỉ đọc lúc khởi động.

## Kiểm kê khóa cấu hình

Cột "Bí mật" = chỉ đặt trong `appsettings.Production.json`/biến môi trường, không bao giờ commit.

| Khóa | Mục đích | Bí mật | Mặc định (appsettings.json) | Tính năng cần |
|---|---|---|---|---|
| `ConnectionStrings:DefaultConnection` | Chuỗi kết nối SQL Server | Có | SQL Server cục bộ `QL_TuiXach` | Mọi thứ |
| `Database:MigrateOnStartup` | Tự `MigrateAsync()` khi khởi động | Không | `false` (Development: `true`) | Tạo schema |
| `Database:SeedDemoData` | Nạp tài khoản và dữ liệu mẫu khi CSDL trống | Không | `false` (Development: `true`) | Demo |
| `Demo:AdminPassword`, `Demo:StaffPassword`, `Demo:CustomerPassword` | Mật khẩu tài khoản demo khi seed ngoài Development | Có | placeholder | Seed ở Production |
| `Demo:QuickLogin:Enabled`, `Demo:QuickLogin:AllowOutsideDevelopment`, `Demo:QuickLogin:Accounts` | Trang `/demo` đăng nhập nhanh | Không | `false`, `false`, `["minhquan"]` | Demo nhanh |
| `ExternalApis:OfflineMode`, `ExternalApis:TimeoutSeconds` | Chặn gọi dịch vụ ngoài; thời gian chờ | Không | `false`, `3` | Demo ngoại tuyến |
| `Payments:WebhookSecret` | Khóa HMAC cho `POST /api/payments/webhook` | Có | placeholder (webhook trả 503) | Webhook, mô phỏng thanh toán |
| `BankTransfer:BankId`, `AccountNo`, `AccountName` | Tài khoản nhận tiền để sinh VietQR | Số TK là dữ liệu cá nhân, không commit số thật | giá trị giả | VietQR |
| `EmailSettings:SenderEmail`, `AppPassword`, `SmtpServer`, `Port`, `SecureSocket`, `SenderName` | SMTP gửi OTP và email đơn | `AppPassword` có | giả / placeholder | Email, OTP |
| `Auth:RequireEmailVerification`, `Auth:VerificationCleanupHours` | Bắt xác minh email khi đăng ký; chu kỳ dọn OTP | Không | `false`, `1` | Đăng ký |
| `Chatbot:Groq:ApiKey`, `Chatbot:OpenRouter:ApiKey` | Khóa LLM | Có | placeholder | Chatbot AI |
| `Chatbot:*` còn lại (model, timeout, hạn mức) | Tinh chỉnh chatbot | Không | xem file | Chatbot AI |
| `Pixabay:ApiKey` | Ảnh banner theo ngày lễ | Có | placeholder | Banner |
| `Orders:BankTransferHoldMinutes` | Phút giữ hàng cho đơn chuyển khoản; `0` tắt | Không | `30` | Đặt hàng |
| `Chat:StaffOfflineGraceSeconds` | Độ trễ báo nhân viên offline | Không | `10` | Chat |
| `HomeCacheSeconds`, `ApiCache:*`, `GeoProxy:*` | Cache và proxy bản đồ | Không | xem file/mã | Hiệu năng, bản đồ |
| `StoreSettings:*` | Tên, hotline, địa chỉ, phí gói quà... | Không | dữ liệu mẫu | Giao diện |
| `Swagger:Enabled` | Mở `/swagger` ở Production | Không | `false` | Tài liệu API |
| `ForwardedHeaders:*` | Tin `X-Forwarded-*` sau proxy | Không | tắt | Rate limit theo IP |
| `Authentication:Google:ClientId`, `Authentication:Google:ClientSecret` | Đăng nhập Google | `ClientSecret` có | placeholder (nút Google ẩn, `/Account/GoogleLogin` 404) | Đăng nhập Google |

Ngoài ra `ASPNETCORE_ENVIRONMENT` (Somee/IIS thường mặc định `Production`) vẫn đọc từ môi trường host. Biến môi trường kiểu `A__B` luôn ghi đè appsettings.

## Từng tính năng demo thế nào

| Tính năng | Cần cấu hình | Nếu thiếu | Cách demo không cần dịch vụ ngoài |
|---|---|---|---|
| Đăng nhập, đăng ký | Seed demo (hoặc tự đăng ký) | Không có tài khoản | Đăng nhập `admin`/`nhanvien`/`minhquan` bằng mật khẩu đã đặt. Để `Auth:RequireEmailVerification=false` thì đăng ký không cần OTP. |
| Giỏ hàng, checkout COD | Seed sản phẩm | Trang rỗng | COD không cần dịch vụ ngoài. |
| VietQR | `BankTransfer:*` hợp lệ | Không hiện mã QR, đơn vẫn tạo | Mã QR sinh tại server, không cần mạng ngoài; dùng số tài khoản demo. |
| Webhook thanh toán | `Payments:WebhookSecret` | Webhook trả 503, trang Admin/BankTransactions báo chưa cấu hình | Không có ngân hàng thật gọi vào. Dùng `scripts/simulate-webhook.ps1 -OrderCode DH<mã> -Amount <số tiền> -BaseUrl https://<site>.somee.com -Secret <khóa>` từ máy dev để giả lập; đơn chuyển sang đã thanh toán.  (Nút mô phỏng trong Admin/BankTransactions chỉ hoạt động ở Development, nên ở Somee dùng script.) |
| Email OTP / xác nhận đơn | `EmailSettings:SenderEmail` + `AppPassword` (Gmail mật khẩu ứng dụng) | Không gửi mail; đặt hàng và đăng ký vẫn thành công | Giữ `RequireEmailVerification=false`; xem `/Admin/EmailLog`. Chưa kiểm chứng việc Somee có cho SMTP ra cổng 587. |
| Chatbot AI | `Chatbot:Groq:ApiKey` hoặc `OpenRouter:ApiKey` | Chatbot trả lời bằng gợi ý sản phẩm từ CSDL | Để trống khóa hoặc bật `ExternalApis:OfflineMode`: vẫn trả lời từ CSDL. |
| Chat khách - nhân viên (SignalR) | Tài khoản `nhanvien` + khách | Không có nhân viên thì không có người nhận | Mở hai trình duyệt: khách `minhquan` và nhân viên `nhanvien`. |
| Quét QR đơn `/Admin/ScanOrder` | Trang **HTTPS** (trình duyệt chỉ cấp camera cho HTTPS hoặc localhost) | Camera không bật | Dùng địa chỉ `https://` của Somee. Trang có ô nhập mã đơn thủ công (ví dụ `DH04`) khi không dùng được camera. |
| Đăng nhập Google | `Authentication:Google:ClientId` + `ClientSecret`, và HTTPS (xem mục [Đăng nhập Google](#đăng-nhập-google)) | Nút Google ẩn, `/Account/GoogleLogin` trả 404; đăng nhập thường vẫn dùng được | Dùng tài khoản demo. |
| Bản đồ, địa chỉ (Geo) | Mạng ra Nominatim/OSM | Hết thời gian chờ ngắn rồi dùng cache hoặc nhập địa chỉ tay | `ExternalApis:OfflineMode=true` để khỏi chờ. |
| Ngày lễ, banner | Không bắt buộc | Dùng snapshot `Data/Fallback/ngay-le-2026-2030.json` và ảnh nền dự phòng | Offline hoàn toàn được. |
| Đăng nhập nhanh `/demo` | `Demo:QuickLogin:Enabled=true` và `AllowOutsideDevelopment=true` | `/demo` trả 404 | Thêm `"admin"`, `"nhanvien"` vào `Accounts` nếu cần vai đó. **Chỉ bật cho buổi demo**; mặc định allowlist chỉ có `minhquan`. |

## Đăng nhập Google

1. Trong Google Cloud Console tạo OAuth client (Web application).
2. Thêm vào **Authorized redirect URIs**: `https://<host>.somee.com/signin-google` (đúng tên miền Somee, đúng `https`, không dấu `/` cuối). Giữ cả URI localhost nếu còn thử trên máy dev.
3. Điền `Authentication:Google:ClientId` và `ClientSecret` trong `appsettings.Production.json` (không commit). Để placeholder thì tính năng tắt: nút ẩn và `/Account/GoogleLogin` trả 404.
4. Chỉ demo khi site có HTTPS; Google từ chối redirect URI `http://` ngoài localhost. Chưa kiểm chứng HTTPS và cookie xác thực qua proxy của Somee (xem [Chưa kiểm chứng](#chưa-kiểm-chứng-trên-somee-thật)).

## Checklist demo

- [ ] `/` và `/Catalog` có sản phẩm và ảnh.
- [ ] Đăng nhập `admin` vào `/Admin`; đăng nhập `minhquan` bị từ chối `/Admin`.
- [ ] Đặt đơn COD; đơn hiện trong Admin.
- [ ] Đặt đơn chuyển khoản, thấy VietQR; chạy `simulate-webhook.ps1`, đơn thành đã thanh toán.
- [ ] Chat: khách nhắn, nhân viên nhận (kiểm tra SignalR).
- [ ] Chatbot trả lời (AI hoặc gợi ý CSDL).
- [ ] `/Admin/ScanOrder` mở camera qua HTTPS.
- [ ] Nếu bật Google: nút "Đăng nhập bằng Google" hiện trên `/Account/Login`, bấm vào quay lại site đã đăng nhập (redirect URI `/signin-google` đã đăng ký); nếu chưa cấu hình, nút ẩn.
- [ ] `/swagger` trả 404; `/nope` trả trang 404 tiếng Việt.
- [ ] Sau demo: tắt `/demo`, đổi mật khẩu demo.

## Chưa kiểm chứng trên Somee thật

- **WebSocket** có được bật trên gói Somee hay không. Nếu không, SignalR tự rơi về Server-Sent Events/long polling nên chat và thông báo vẫn nên chạy, nhưng chậm hơn (chưa thử).
- **Trần dung lượng DB / số kết nối / RAM** của gói: bản seed mẫu nhỏ nhưng chưa biết gói free có đủ cho 40 migration và dữ liệu mẫu hay không.
- **HTTPS** cho `*.somee.com` và chuyển hướng HTTP→HTTPS (camera quét QR phụ thuộc điều này); nếu log báo `Failed to determine the https port`, xem [DEPLOY.md](DEPLOY.md#sau-reverse-proxy-iis-arr-nginx-cloudflare).
- **SMTP ra ngoài** (cổng 587) và **gọi HTTP ra ngoài** (Groq, OSM, Tallyfy) có bị chặn hay không.
- Quyền ghi `wwwroot/HinhAnh/`, thời gian khởi động lạnh, và `MigrateAsync()` chạy bằng tài khoản DB của Somee (cần quyền tạo bảng).
- Đăng nhập Google: chưa thử vòng đăng nhập thật với tên miền Somee (cần HTTPS và redirect URI đã đăng ký).

## Sự cố thường gặp

| Hiện tượng | Nguyên nhân | Cách xử lý |
|---|---|---|
| Trang 500.19/500.30, không lên | Thiếu .NET 8 trên gói hoặc `appsettings.Production.json` sai JSON | Chọn gói .NET 8; kiểm tra JSON (không dấu phẩy thừa; chú thích `//` được phép). Bật tạm `stdoutLogEnabled="true"` trong `web.config`. |
| Log: `ConnectionStrings:DefaultConnection chưa được cấu hình` | Còn placeholder | Điền chuỗi kết nối thật. |
| Log: `MIGRATE THẤT BẠI` | Sai chuỗi kết nối hoặc thiếu quyền DDL | Sửa chuỗi; hoặc chạy script SQL idempotent ([DEPLOY.md mục 2](DEPLOY.md#2-tạo-schema-trong-db)). |
| Log: `Bỏ qua seed: thiếu Demo:AdminPassword...` | Mật khẩu demo để placeholder hoặc dưới 6 ký tự | Điền mật khẩu, khởi động lại. |
| Trang chủ rỗng | Chưa seed | Bật `SeedDemoData`; seed chỉ chạy khi chưa có sản phẩm. |
| `/demo` 404 | Thiếu một trong hai cờ QuickLogin | Bật cả `Enabled` và `AllowOutsideDevelopment`. |
| Webhook 503 | Chưa có `Payments:WebhookSecret` | Điền khóa, khởi động lại. |
| Không nhận email | Chưa có `AppPassword` hoặc Somee chặn SMTP | Xem `/Admin/EmailLog`; dùng demo không cần email. |
| Chat không kết nối | WebSocket bị tắt, proxy chặn `/hubs/*` | Thử lại (SignalR có thể tự dùng long polling); kiểm tra log trình duyệt. |
