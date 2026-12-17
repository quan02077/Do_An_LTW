# Hướng dẫn đưa BaSau lên host (Somee / IIS)

## Chọn nền tảng

- **Somee/IIS (demo, cấu hình bằng `appsettings.Production.json`):** làm theo mục [Demo nhanh trên Somee](#demo-nhanh-trên-somee) ở cuối tài liệu.

**Trạng thái kiểm chứng (17/12/2026):** Đã triển khai live thành công lên Somee tại **https://nhom11-tuixach.somee.com/** (CSDL MS SQL `do_an_LTW`, 27 bảng vật lý, 41 migration, `DoAnLTW.dll` bản Release, ~48 MB / 150 MB dung lượng host).

Không bao giờ ghi giá trị thật (chuỗi kết nối, mật khẩu, khóa API) vào file trong repo; repo công khai. Đặt chúng trong `appsettings.Production.json` (đã nằm trong `.gitignore`, tạo từ `appsettings.Production.example.json`) hoặc trong biến môi trường của host.

## 0. Điều cần biết trước (khác với lúc chạy local)

1. **Production mặc định không tự migrate và không tự seed**, nhưng có cờ cấu hình: `Database:MigrateOnStartup` (chạy `MigrateAsync()`) và `Database:SeedDemoData` (nạp tài khoản và dữ liệu mẫu khi CSDL trống; cần `Demo:AdminPassword`, `Demo:StaffPassword`, `Demo:CustomerPassword`). Development bật cả hai theo mặc định. Không bật cờ nào thì app kết nối thẳng vào DB và giả định schema đã có ([mục 2](#2-tạo-schema-trong-db)). Seed demo ở Production ghi cảnh báo lớn vào log và chỉ nên dùng cho buổi demo.
2. **Production không có tài khoản admin sẵn** trừ khi bật `Database:SeedDemoData` ([mục 3](#3-tạo-tài-khoản-quản-trị-đầu-tiên)).
3. Ứng dụng **không còn đọc file `.env`** (đã gỡ hẳn). Ở host, đặt cấu hình trong `appsettings.Production.json` hoặc biến môi trường. Ở máy phát triển, dùng `dotnet user-secrets set "<Khóa>" "<giá trị>"` trong project `DoAnLTW/DoAnLTW`, hoặc `appsettings.Development.json` cục bộ không chứa bí mật thật.
4. `appsettings.json` trong repo chỉ chứa giá trị an toàn hoặc placeholder `<điền-khi-deploy>` (coi như chưa cấu hình). Chuỗi kết nối là `localhost`; email gửi và tài khoản nhận chuyển khoản là **giá trị giả**. Khi triển khai thật, ghi đè trong `appsettings.Production.json` (xem mục 4).

## 1. Chuẩn bị

- Host chạy được ASP.NET Core 8 (Somee: chọn gói Windows có .NET 8; IIS: cài *.NET 8 Hosting Bundle*). Đã kiểm chứng chạy ổn định trên gói Somee `.NET Core (all versions)` (150 MB web / 30 MB DB).
- Một CSDL SQL Server **trống** do host cấp, kèm chuỗi kết nối (tên máy chủ, tên DB, user, mật khẩu do host cho).
- Máy dev có .NET SDK 8 (để publish) và `dotnet-ef` (`dotnet tool install --global dotnet-ef`) nếu dùng phương án script.

## 2. Tạo schema trong DB

Repo có **41 migration** EF Core (thư mục `DoAnLTW/DoAnLTW/Migrations/`, không tính `.Designer.cs` và `ModelSnapshot`, tính tới 16/12/2026). Chọn một cách.

### Cách A (khuyên dùng): sinh script SQL rồi chạy tay

Chạy trên máy dev, trong thư mục dự án web:

```bash
cd DoAnLTW/DoAnLTW
dotnet ef migrations script --idempotent -o schema.sql
```

Mở `schema.sql` bằng công cụ SQL của host (SSMS hoặc trang quản trị SQL của Somee) và chạy trên DB trống. `--idempotent` cho phép chạy lại an toàn: migration nào đã có trong bảng `__EFMigrationsHistory` sẽ bị bỏ qua. Không commit `schema.sql`.

Nếu host giới hạn kích thước một lần chạy, tách script theo từng `GO` hoặc chạy từng migration (`dotnet ef migrations script <từ> <đến>`). **Lưu ý với Somee / `sqlcmd`:** vì CSDL có các filtered unique index (`KhachHangs`, `KhuyenMais`, `DonHangs`, `MaXacThucs`, `BannerAnhCache`), cần đặt `SET ANSI_NULLS ON; SET QUOTED_IDENTIFIER ON;` trước mỗi batch `GO` để tránh lỗi `Msg 1934`.

### Cách B: chạy migration từ máy dev nhắm thẳng vào DB host

Chỉ dùng khi host cho phép kết nối SQL từ ngoài. Đặt chuỗi kết nối bằng biến môi trường của phiên shell (không ghi ra file), rồi:

```bash
# bash; PowerShell dùng $env:ConnectionStrings__DefaultConnection = "..."
export ConnectionStrings__DefaultConnection='<chuỗi kết nối của host>'
cd DoAnLTW/DoAnLTW
dotnet ef database update
```

Tài khoản SQL cần quyền tạo bảng, ràng buộc, chỉ mục (ví dụ `db_ddladmin` + `db_datareader`/`db_datawriter`, hoặc `db_owner` cho lần đầu). Mô hình hiện tại có **26 thực thể (26 `DbSet`) + 1 bảng nối N-N `TuiXachDipTang` = 27 bảng vật lý** trong `DbContext_TuiXach`.

> Ghi chú về `MigrateAsync()`: đặt `Database:MigrateOnStartup=true` trong `appsettings.Production.json` để app tự migrate khi khởi động (lỗi được ghi log, app không dừng). Không đặt cờ thì chỉ Development tự migrate; xem [MIGRATIONS_CHANGELOG.md](MIGRATIONS_CHANGELOG.md).

## 3. Tạo tài khoản quản trị đầu tiên

Mật khẩu được băm bằng `IPasswordService` nên **không thể tự viết `INSERT` SQL cho tài khoản mới**. Các lựa chọn:

1. **Seed bằng cờ cấu hình (khuyên dùng cho demo):** đặt `Database:SeedDemoData=true` cùng `Demo:AdminPassword`, `Demo:StaffPassword`, `Demo:CustomerPassword` trong `appsettings.Production.json`. Lần khởi động đầu (CSDL chưa có sản phẩm) tạo `admin`, `nhanvien`, năm khách mẫu và dữ liệu mẫu. Mật khẩu lấy từ cấu hình, không có mật khẩu mặc định ở Production. Xem mục [Demo nhanh trên Somee](#demo-nhanh-trên-somee).
2. **Seed một lần từ máy dev:** đặt `ASPNETCORE_ENVIRONMENT=Development` và `ConnectionStrings__DefaultConnection` trỏ vào DB host, chạy app local một lần. Tài khoản demo dùng **mật khẩu demo-only xem trong `Data/DbInitializer.cs`**; phải đổi mật khẩu hoặc xóa trước khi mở công khai.
3. **Đăng ký tài khoản qua web rồi nâng vai trò bằng SQL:** đăng ký tại `/Account/Register`, sau đó cập nhật cột `vaiTro` của bảng `TaiKhoans` thành `Quản trị viên` (đúng chuỗi trong `Constants/AppConstants.cs`). Cột `PhienQuyen` nên tăng thêm 1 để phiên cũ bị buộc đăng nhập lại.

Dù chọn cách nào, kiểm tra lại bằng checklist ở mục 8.

## 4. Biến môi trường / cấu hình cần đặt

Mọi khóa dưới đây đã có trong `appsettings.json` (giá trị an toàn hoặc placeholder). **Cách chính: đặt giá trị trong `appsettings.Production.json`** (JSON lồng, ví dụ `"Payments": { "WebhookSecret": "..." }`; mẫu: `appsettings.Production.example.json`). Bảng đầy đủ khóa, mặc định và tính năng cần: [Kiểm kê khóa cấu hình](#kiểm-kê-khóa-cấu-hình). Cột đầu bên dưới là tên biến môi trường tương đương `A__B` (hai dấu gạch dưới) cho host nào dùng biến; biến môi trường luôn ghi đè appsettings. Thêm các khóa `Database__MigrateOnStartup`, `Database__SeedDemoData`, `Demo__AdminPassword`, `Demo__StaffPassword`, `Demo__CustomerPassword` (xem mục 0 và 3).

| Biến môi trường | Bắt buộc? | Ý nghĩa |
|---|---|---|
| `ConnectionStrings__DefaultConnection` | Có | Chuỗi kết nối SQL Server của host. Không dùng giá trị `localhost` trong repo. |
| `Payments__WebhookSecret` (hoặc `Payments:WebhookSecret` trong `appsettings.Production.json`) | Chỉ khi dùng webhook | Khóa HMAC-SHA256 cho `POST /api/payments/webhook`. Ưu tiên đặt `Payments:WebhookSecret` trong `appsettings.Production.json` trên máy chủ (file không commit, không ghi khóa thật vào `appsettings.json` của repo); biến môi trường là cách thay thế. Máy phát triển đặt trong `appsettings.Local.json` (đã có trong `.gitignore`). Để trống thì webhook trả 503 `unconfigured` và trang Admin/BankTransactions báo chưa cấu hình. Dùng chuỗi ngẫu nhiên dài, không dùng lại mật khẩu khác. |
| `EmailSettings__SenderEmail` | Nếu gửi mail | Địa chỉ gửi. Giá trị trong `appsettings.json` là giả; ghi đè bằng địa chỉ gửi thật trên host. |
| `EmailSettings__AppPassword` | Nếu gửi mail | "Mật khẩu ứng dụng" Gmail 16 ký tự (bật xác minh 2 bước trước). **Để trống thì không gửi mail**; đặt hàng vẫn thành công. |
| `EmailSettings__SmtpServer`, `__Port`, `__SecureSocket` | Không | Mặc định `smtp.gmail.com`, `587`, `StartTls`. Chỉ đổi nếu dùng SMTP khác. |
| `BankTransfer__BankId`, `BankTransfer__AccountNo`, `BankTransfer__AccountName` | Có | Tài khoản nhận chuyển khoản dùng để sinh VietQR. Giá trị trong repo là giả; ghi đè trên host khi triển khai thật. `BankTransfer__BankId` là mã ngân hàng công khai. Không ghi thông tin thật vào repo. |
| `Chatbot__Groq__ApiKey`, `Chatbot__OpenRouter__ApiKey` | Không | Không có khóa thì chatbot dùng gợi ý từ CSDL. |
| `Authentication__Google__ClientId`, `Authentication__Google__ClientSecret` | Không | Đăng nhập Google. Placeholder/để trống thì nút ẩn và `/Account/GoogleLogin` 404. Redirect URI `https://<host>/signin-google`; xem [Đăng nhập Google](#đăng-nhập-google). `ClientSecret` là bí mật. |
| `Pixabay__ApiKey` | Không | Không có khóa thì banner dùng ảnh nền sẵn có. |
| `Auth__RequireEmailVerification` | Không | `true` để bắt xác minh email khi đăng ký (cần SMTP chạy được). Mặc định `false`. |
| `Orders__BankTransferHoldMinutes` | Không | Số phút giữ hàng cho đơn chuyển khoản, mặc định 30, `0` = tắt tự hủy. |
| `ExternalApis__OfflineMode` | Không | Đặt `true` để chặn các lệnh HTTP ra ngoài (Nominatim, OSM tile, Tallyfy, Pixabay, LLM) khi demo ngoại tuyến. Mặc định `false`. |
| `ExternalApis__TimeoutSeconds` | Không | Thời gian chờ tối đa (giây) cho HTTP Nominatim, OSM, Tallyfy, Pixabay. Mặc định `3`. |
| `GeoProxy__UserAgent` | Không | Chuỗi `User-Agent` định danh gửi tới OSM/Nominatim theo chính sách nhà cung cấp. Mặc định `BaSauBags/1.0 (+https://basaubags.local)`. |
| `Auth__VerificationCleanupHours` | Không | Chu kỳ (giờ) chạy tác vụ nền `MaXacThucCleanupService` dọn OTP/token hết hạn. Mặc định `1.0`. |
| `Chat__StaffOfflineGraceSeconds` | Không | Số giây giữ trạng thái trực tuyến của nhân viên sau khi mất kết nối chat. Mặc định `10`. |
| `HomeCacheSeconds` | Không | TTL (giây) cache trang chủ cho khách ẩn danh. Mặc định `45` (`0` = tắt, tối đa `60`). |
| `ApiCache__MaxEntryBytes`, `ApiCache__MaxTotalBytes`, `ApiCache__BackgroundGracePeriod`, `ApiCache__MaxBytesPerSource__*` | Không | Tinh chỉnh bộ nhớ đệm API (`IMemoryCache`): mặc định 512 KB/mục, tổng 128 MB, giữ bản stale tối đa 7 ngày, hạn mức theo nguồn (OSM 64 MB, Nominatim 16 MB, VietQR 16 MB, LLM 8 MB). |
| `Swagger__Enabled` | Không | `true` để mở `/swagger` ở Production. Mặc định tắt; không nên bật trên site công khai. |
| `ASPNETCORE_ENVIRONMENT` | Có | Để `Production`. **Không đặt `Development` trên host công khai** (lộ trang lỗi chi tiết, bật Swagger, và chạy seed demo). |

### Cấu hình cửa hàng (`StoreSettings`)

Giá trị trong `appsettings.json` chỉ là dữ liệu mẫu công khai. Nếu nâng cấp từ bản cũ còn bảng `CauHinhCuaHang`, cần chép lại các giá trị đã chỉnh sang biến môi trường trước khi chạy migration xóa bảng. Mọi thay đổi `StoreSettings` có hiệu lực sau khi khởi động lại ứng dụng.

| Biến môi trường | Ý nghĩa |
|---|---|
| `StoreSettings__StoreName` | Tên cửa hàng hiển thị trên giao diện và email |
| `StoreSettings__Hotline` | Số hotline liên hệ |
| `StoreSettings__Email` | Email liên hệ của cửa hàng |
| `StoreSettings__Address` | Địa chỉ cửa hàng |
| `StoreSettings__OpeningHours` | Giờ mở cửa |
| `StoreSettings__GiftWrapFee` | Phí gói quà (VNĐ) |
| `StoreSettings__LowStockThreshold` | Ngưỡng cảnh báo tồn kho thấp trong khu quản trị |
| `StoreSettings__WarrantyMonths` | Số tháng bảo hành tính từ ngày đặt hàng |
| `StoreSettings__Announcement__Enabled` | Bật/tắt thanh thông báo đầu trang (`true`/`false`) |
| `StoreSettings__Announcement__Text` | Nội dung thanh thông báo |
| `StoreSettings__Announcement__Link` | Đường dẫn đích khi bấm vào thanh thông báo (tùy chọn) |

### Email

`EmailService` gửi SMTP qua hàng đợi nền, lỗi gửi không chặn đặt hàng. Gmail SMTP (`smtp.gmail.com:587`, `StartTls`) đã được kiểm thử gửi thành công ngày 17/12/2026 (`AppPassword` trong repo mặc định để trống). Nếu host chặn cổng 587 ra ngoài hoặc chưa cấu hình `AppPassword`, mail sẽ không đi nhưng đơn hàng vẫn được tạo; xem log và bảng nhật ký email trong Admin (`/Admin/EmailLog`).

### Webhook thanh toán

Endpoint `POST /api/payments/webhook` yêu cầu hai header `X-Webhook-Timestamp` (giây Unix, lệch quá ±5 phút bị từ chối) và `X-Webhook-Signature` (HMAC-SHA256 theo `Payments:WebhookSecret`; công thức ở `BankWebhookService.ComputeSignature`). Khóa đặt ưu tiên trong `appsettings.Production.json` trên máy chủ (hoặc `appsettings.Local.json` khi chạy local). Chưa có tích hợp với cổng/ngân hàng thật nào trong repo; để thử, dùng `scripts/simulate-webhook.ps1`, script đọc khóa từ biến môi trường `Payments__WebhookSecret` hoặc, nếu không có, từ `Payments:WebhookSecret` trong `DoAnLTW/DoAnLTW/appsettings.Local.json`.

### Sau reverse proxy (IIS ARR, Nginx, Cloudflare)

Mặc định ứng dụng **không** tin `X-Forwarded-*`, nên mọi khách sẽ có chung IP của proxy và dùng chung hạn mức rate limit. Để rate limit theo IP khách thật:

| Biến | Giá trị |
|---|---|
| `ForwardedHeaders__Enabled` | `true` |
| `ForwardedHeaders__KnownProxies__0` | IP của reverse proxy (thêm `__1`, `__2`... nếu có nhiều) |
| `ForwardedHeaders__TrustProto` | `true` chỉ khi proxy luôn ghi đè `X-Forwarded-Proto` |

Nếu `Enabled=true` mà `KnownProxies` rỗng hoặc không hợp lệ, app bỏ qua header và ghi cảnh báo khi khởi động. Chi tiết: [ARCHITECTURE.md](ARCHITECTURE.md), mục "Triển khai sau reverse proxy". Nếu host chuyển HTTPS ở lớp proxy, ứng dụng đang gọi `UseHttpsRedirection`; nếu log báo `Failed to determine the https port`, đặt biến `ASPNETCORE_HTTPS_PORT` hoặc `https_port`.

## 5. Build và publish

```bash
dotnet publish DoAnLTW/DoAnLTW/DoAnLTW.csproj -c Release -o publish
```

Thư mục `publish/` chứa `DoAnLTW.dll`, `web.config` và `wwwroot/`. Tải toàn bộ nội dung `publish/` lên thư mục gốc của site (FTP/Web Deploy của host). `appsettings.Production.json` (nếu bạn đã tạo cạnh `appsettings.json`) được SDK tự chép vào `publish/`; không commit file này. Đừng tải `appsettings.Development.json` chứa cấu hình riêng của máy bạn nếu có sửa.

Trên IIS: tạo site trỏ vào thư mục này, Application Pool đặt **No Managed Code**, cài Hosting Bundle. SignalR (`/hubs/notifications`, `/hubs/support-chat`) ưu tiên WebSocket (IIS: tính năng *WebSocket Protocol*). Nếu host không bật WebSocket, SignalR tự hạ về Server-Sent Events hoặc long polling (đã kiểm chứng trên Somee: hoạt động ổn định qua **Server-Sent Events**).

## 6. Thư mục cần quyền ghi

Tài khoản chạy Application Pool (trên IIS thường là `IIS AppPool\<tên pool>`) cần quyền **ghi** vào:

| Thư mục (tính từ gốc site) | Dùng cho |
|---|---|
| `wwwroot/HinhAnh/` | Ảnh sản phẩm do Admin tải lên (`ProductService`) |
| `wwwroot/images/holiday-cache/` | Ảnh banner ngày lễ cache từ Pixabay |

Ghi chú: repo **không** có thư mục `wwwroot/uploads` hay `App_Data`; ứng dụng chỉ ghi tệp lên `wwwroot/HinhAnh/` và `wwwroot/images/holiday-cache/`. Nếu thiếu quyền ghi, thao tác tải ảnh sẽ lỗi. Mỗi lần publish đè có thể ghi đè hoặc xóa ảnh đã tải lên: cần sao lưu `wwwroot/HinhAnh/` và `wwwroot/images/holiday-cache/` trước khi triển khai lại (hoặc dùng publish không xóa file đích).

## 7. Mở ứng dụng lần đầu

1. Truy cập trang chủ. Lần đầu sau khi restart pool có thể chậm hơn bình thường do app nạp (`StartupWarmup`, đồng bộ ngày lễ, cache); các lượt tải sau ổn định (xem [PERFORMANCE.md](PERFORMANCE.md)).
2. Nếu thấy trang lỗi hoặc 500, bật tạm `stdoutLogEnabled="true"` trong `web.config` (IIS) hoặc xem log của host, rồi tắt lại sau khi xong.

## 8. Checklist sau khi deploy

- [x] `/` mở được, có sản phẩm (đã kiểm chứng trên `https://nhom11-tuixach.somee.com/`).
- [x] Bảng `__EFMigrationsHistory` có đủ **41** dòng migration.
- [x] Đăng nhập admin được; tài khoản demo tách biệt hoàn toàn với cấu hình trong repo.
- [x] `/Admin` với tài khoản khách bị chuyển tới trang không đủ quyền.
- [x] Thêm sản phẩm kèm ảnh hoạt động (kiểm tra quyền ghi `wwwroot/HinhAnh/`).
- [x] Đặt thử đơn COD; đơn xuất hiện trong Admin.
- [x] Đặt thử đơn chuyển khoản: thấy mã VietQR đúng cấu hình `BankTransfer:*`.
- [x] Đã đặt `Payments:WebhookSecret` trong `appsettings.Production.json`; gọi thử webhook bằng `scripts/simulate-webhook.ps1` (thiếu/sai chữ ký trả 401, gọi lặp cùng mã giao dịch không tạo thêm).
- [x] Đã cấu hình Gmail SMTP (`EmailSettings:*`) trong `appsettings.Production.json` và kiểm thử gửi thư thành công; đặt hàng không bị chặn nếu mail lỗi.
- [x] Chat khách - nhân viên hoạt động và thông báo đơn thời gian thực (SignalR qua Server-Sent Events trên Somee).
- [x] *(Tùy chọn)* `ForwardedHeaders`: đã cấu hình tùy chọn trong `appsettings.json` (bật khi triển khai sau reverse proxy để tách IP rate limit).
- [x] `/swagger` trả 404 ở Production.
- [x] Trang `/nope` trả 404 tiếng Việt, không lộ stack trace.
- [x] `ASPNETCORE_ENVIRONMENT` là `Production`.

## Lỗi thường gặp

Kết quả thử cục bộ và các bước còn cần xác nhận trên host: [KIEM_CHUNG_DICH_VU.md](KIEM_CHUNG_DICH_VU.md).

| Hiện tượng | Nguyên nhân thường gặp | Cách xử lý |
|---|---|---|
| 500 ngay khi mở trang, log nói `Invalid object name 'TuiXachs'` hoặc tương tự | Chưa tạo schema (Production không tự migrate) | Làm [mục 2](#2-tạo-schema-trong-db) |
| Trang chủ rỗng, không có tài khoản nào đăng nhập được | DB có schema nhưng chưa seed | Xem [mục 3](#3-tạo-tài-khoản-quản-trị-đầu-tiên) |
| `Cannot open database` / `Login failed for user` | Sai chuỗi kết nối hoặc user thiếu quyền | Kiểm tra `ConnectionStrings__DefaultConnection` theo thông tin host cấp |
| Lỗi chứng chỉ khi kết nối SQL | Host dùng chứng chỉ tự ký | Thêm `TrustServerCertificate=True` vào chuỗi kết nối (chỉ khi tin host) |
| Migration `AddRaceSafetyConstraints` dừng với lỗi trùng | DB cũ có dữ liệu trùng tên đăng nhập/email/tên loại/thương hiệu | Xử lý dữ liệu trùng rồi chạy lại (xem [MIGRATIONS_CHANGELOG.md](MIGRATIONS_CHANGELOG.md)) |
| Webhook trả 503 `unconfigured` | Chưa đặt `Payments:WebhookSecret` | Thêm khóa vào `appsettings.Production.json` (hoặc biến `Payments__WebhookSecret`) rồi khởi động lại app |
| Webhook trả 401 `replay_rejected` | Đồng hồ máy gọi lệch quá 5 phút | Đồng bộ giờ máy gọi |
| Webhook trả 401 `invalid_signature` | Sai khóa hoặc ký sai chuỗi (timestamp + thân JSON thô) | Dùng đúng công thức trong `BankWebhookService.ComputeSignature` |
| Không nhận được email | `EmailSettings__AppPassword` trống, sai, hoặc host chặn cổng 587 | Đặt mật khẩu ứng dụng; xem `/Admin/EmailLog` và log |
| Tải ảnh sản phẩm báo lỗi hoặc ảnh mất sau publish | Thiếu quyền ghi hoặc publish ghi đè | Xem [mục 6](#6-thư-mục-cần-quyền-ghi) |
| Rate limit làm khách bị 429 cùng lúc | Sau proxy, mọi khách chung một IP | Bật `ForwardedHeaders__*` ở mục 4 |
| Chat không kết nối được | WebSocket bị tắt ở host/proxy | Bật WebSocket; kiểm tra proxy cho phép `/hubs/*` |
| POST thân lớn (ví dụ ảnh) trả 400, không phải 413 | Vượt giới hạn mặc định của Kestrel/IIS | Webhook riêng trả 413 khi thân >64KB. Xem [README.md](../README.md#phạm-vi-và-giới-hạn) |

## CẢNH BÁO đăng nhập nhanh demo

Không bật `Demo__QuickLogin__Enabled` trên site công khai có dữ liệu thật và **không đưa `admin` vào allowlist trên site công khai**. Mặc định allowlist chỉ có `minhquan`; quyền quản trị chỉ đăng nhập nhanh khi người vận hành thêm tên `admin` tường minh. Nếu cần cho giảng viên chấm, dùng máy và DB demo chỉ chứa dữ liệu mẫu, bật rõ `Demo__QuickLogin__Enabled=true`, đặt `Demo__QuickLogin__Accounts__1=admin` nếu cần vai quản trị, và (ngoài Development) `Demo__QuickLogin__AllowOutsideDevelopment=true`. Đặt lại tính năng về tắt ngay sau khi chấm.

### Demo ngoại tuyến và cache ngày lễ

Đặt biến môi trường `ExternalApis__OfflineMode=true` trước khi chạy để chặn các lệnh HTTP tới Nominatim, OSM tile, Tallyfy, Pixabay và LLM. Ngày lễ đọc từ `Data/Fallback/ngay-le-2026-2030.json` được copy cạnh bản build; tập tin nằm ngoài `wwwroot`. VietQR vẫn sinh tại server. `ExternalApis__TimeoutSeconds` mặc định 3 giây cho Nominatim, OSM, Tallyfy và Pixabay; timeout riêng của LLM giữ nguyên. Cache API trong bộ nhớ mất sau restart. Migration `DropApiCacheAndNgayLe` xóa dữ liệu hai bảng cũ; sao lưu nếu cần giữ dữ liệu lịch sử.

## Đăng nhập Google

Tạo OAuth client loại **Web application** trong Google Cloud Console. Thêm Authorized redirect URI `https://<host>/signin-google` cho môi trường triển khai và `https://localhost:<port>/signin-google` cho máy phát triển (đúng cổng HTTPS đang chạy).

Đặt `Authentication:Google:ClientId` và `Authentication:Google:ClientSecret` bằng `dotnet user-secrets set` trong project `DoAnLTW/DoAnLTW` khi phát triển, hoặc bằng biến môi trường `Authentication__Google__ClientId` và `Authentication__Google__ClientSecret` trên máy chủ. Không đưa khóa vào repository. Thiếu một trong hai khóa thì nút và endpoint đăng nhập Google đều tắt. Tài khoản Google phải có email đã xác minh; tài khoản nội bộ có cùng email cũng phải được xác minh trước khi liên kết. Người dùng mới có thể dùng Quên mật khẩu để đặt mật khẩu nội bộ.

Hệ thống chỉ nhận diện theo email đã xác minh, không lưu Google subject ID. Nếu email Google đổi, hệ thống có thể tạo tài khoản mới. **Đã kiểm chứng thực tế** trên `https://nhom11-tuixach.somee.com/signin-google` ngày 17/12/2026 (sau khi bổ sung mapping claim `verified_email` / `email_verified` trong `Program.cs`, commit `87138f2`).

**Lưu ý về tài khoản Nhân viên/Quản trị viên:** tài khoản Google có email trùng với một tài khoản Nhân viên hoặc Quản trị viên (email đã xác minh) sẽ đăng nhập vào chính tài khoản đó. Chỉ cấu hình Google khi chấp nhận điều này. Các tài khoản back-office phải dùng email do chính chủ kiểm soát.

## Demo nhanh trên Somee

Đường đi ngắn nhất để **demo đủ tính năng trên Somee** mà không cần biến môi trường (gộp từ tài liệu triển khai Somee riêng trước đây); các phần tổng quát ở trên (schema thủ công, reverse proxy, quyền thư mục, đăng nhập Google) dùng chung.

**Trạng thái kiểm chứng.** Đã thử trên máy dev (publish Release, chạy `ASPNETCORE_ENVIRONMENT=Production` trên LocalDB riêng) và đã triển khai trên Somee thật; xem chi tiết tại mục [Kết quả kiểm chứng trên Somee thật (17/12/2026)](#kết-quả-kiểm-chứng-trên-somee-thật-17122026).

### Nguyên tắc cấu hình (đọc trước)

Repo công khai, nên **không commit giá trị thật**. Thay cho biến môi trường:

| File | Commit? | Nội dung |
|---|---|---|
| `appsettings.json` | Có | Mọi khóa cấu hình, giá trị an toàn hoặc placeholder `"<điền-khi-deploy>"`, kèm chú thích. |
| `appsettings.Production.example.json` | Có | Mẫu đầy đủ khóa cần điền khi deploy. |
| `appsettings.Production.json` | **KHÔNG** (đã nằm trong `.gitignore`) | Giá trị thật và bí mật. Bạn tự tạo trên máy, upload cùng bản publish. |

ASP.NET Core nạp `appsettings.json` rồi `appsettings.Production.json` (khi môi trường là `Production`, mặc định của IIS/Somee) nên file Production ghi đè file chung. Biến môi trường vẫn ghi đè cả hai nếu bạn có dùng.

Giá trị dạng `<...>` (ví dụ `<điền-khi-deploy>`) được **coi là chưa cấu hình**: tính năng tương ứng tự tắt hoặc dùng dự phòng, app vẫn khởi động bình thường.

### Các bước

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
4. **Upload** toàn bộ nội dung `publish/` (kèm `appsettings.Production.json`) lên thư mục gốc site qua FTP. Cấp quyền ghi cho `wwwroot/HinhAnh/` và `wwwroot/images/holiday-cache/` (xem [mục 6](#6-thư-mục-cần-quyền-ghi)).
5. **Lần chạy đầu**: mở trang chủ. App chạy `MigrateAsync()` (tạo schema) rồi seed dữ liệu mẫu khi CSDL còn trống. Log ghi một cảnh báo lớn `SEED DỮ LIỆU DEMO ĐANG CHẠY NGOÀI DEVELOPMENT`. Tài khoản tạo ra:
   | Tài khoản | Vai trò | Mật khẩu |
   |---|---|---|
   | `admin` | Quản trị viên | `Demo:AdminPassword` |
   | `nhanvien` | Nhân viên bán hàng | `Demo:StaffPassword` |
   | `minhquan`, `ngocanh`, `thanhhoa`, `quanghuy`, `thimai` | Khách hàng | `Demo:CustomerPassword` |
   
   Nếu thiếu mật khẩu admin/khách, seed bị bỏ qua và log báo lỗi rõ (app vẫn lên). Nếu migrate lỗi, log ghi nguyên nhân và seed không chạy; trang sẽ báo lỗi chứ không treo trắng.
6. **Sau lần chạy đầu**: sửa `appsettings.Production.json` đặt lại `MigrateOnStartup` và `SeedDemoData` = `false` (không bắt buộc vì seed chỉ chạy khi CSDL trống, nhưng tránh cảnh báo mỗi lần khởi động). Nếu migrate không chạy được trên Somee, dùng script SQL idempotent theo [mục 2](#2-tạo-schema-trong-db) rồi chỉ bật `SeedDemoData`.
7. **Kiểm tra** theo checklist bên dưới. **Sau buổi demo**: tắt `Demo:QuickLogin:Enabled`, đổi hoặc xóa mật khẩu demo.

> Đổi `appsettings.Production.json` trên IIS làm app khởi động lại; các cờ `Database:*` chỉ đọc lúc khởi động.

### Kiểm kê khóa cấu hình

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

### Từng tính năng demo thế nào

| Tính năng | Cần cấu hình | Nếu thiếu | Cách demo không cần dịch vụ ngoài |
|---|---|---|---|
| Đăng nhập, đăng ký | Seed demo (hoặc tự đăng ký) | Không có tài khoản | Đăng nhập `admin`/`nhanvien`/`minhquan` bằng mật khẩu đã đặt. Để `Auth:RequireEmailVerification=false` thì đăng ký không cần OTP. |
| Giỏ hàng, checkout COD | Seed sản phẩm | Trang rỗng | COD không cần dịch vụ ngoài. |
| VietQR | `BankTransfer:*` hợp lệ | Không hiện mã QR, đơn vẫn tạo | Mã QR sinh tại server, không cần mạng ngoài; dùng số tài khoản demo. |
| Webhook thanh toán | `Payments:WebhookSecret` | Webhook trả 503, trang Admin/BankTransactions báo chưa cấu hình | Không có ngân hàng thật gọi vào. Dùng `scripts/simulate-webhook.ps1 -OrderCode DH<mã> -Amount <số tiền> -BaseUrl https://<site>.somee.com -Secret <khóa>` từ máy dev để giả lập; đơn chuyển sang đã thanh toán.  (Nút mô phỏng trong Admin/BankTransactions chỉ hoạt động ở Development, nên ở Somee dùng script.) |
| Email OTP / xác nhận đơn | `EmailSettings:SenderEmail` + `AppPassword` (Gmail mật khẩu ứng dụng) | Không gửi mail; đặt hàng và đăng ký vẫn thành công | Giữ `RequireEmailVerification=false` (mặc định) hoặc bật `true` khi đã cấu hình Gmail SMTP; xem `/Admin/EmailLog`. |
| Chatbot AI | `Chatbot:Groq:ApiKey` hoặc `OpenRouter:ApiKey` | Chatbot trả lời bằng gợi ý sản phẩm từ CSDL | Để trống khóa hoặc bật `ExternalApis:OfflineMode`: vẫn trả lời từ CSDL. |
| Chat khách - nhân viên (SignalR) | Tài khoản `nhanvien` + khách | Không có nhân viên thì không có người nhận | Mở hai trình duyệt: khách `minhquan` và nhân viên `nhanvien`. |
| Quét QR đơn `/Admin/ScanOrder` | Trang **HTTPS** (trình duyệt chỉ cấp camera cho HTTPS hoặc localhost) | Camera không bật | Dùng địa chỉ `https://` của Somee. Trang có ô nhập mã đơn thủ công (ví dụ `DH04`) khi không dùng được camera. |
| Đăng nhập Google | `Authentication:Google:ClientId` + `ClientSecret`, và HTTPS (xem mục [Đăng nhập Google](#đăng-nhập-google)) | Nút Google ẩn, `/Account/GoogleLogin` trả 404; đăng nhập thường vẫn dùng được | Dùng tài khoản demo. |
| Bản đồ, địa chỉ (Geo) | Mạng ra Nominatim/OSM | Hết thời gian chờ ngắn rồi dùng cache hoặc nhập địa chỉ tay | `ExternalApis:OfflineMode=true` để khỏi chờ. |
| Ngày lễ, banner | Không bắt buộc | Dùng snapshot `Data/Fallback/ngay-le-2026-2030.json` và ảnh nền dự phòng | Offline hoàn toàn được. |
| Đăng nhập nhanh `/demo` | `Demo:QuickLogin:Enabled=true` và `AllowOutsideDevelopment=true` | `/demo` trả 404 | Thêm `"admin"`, `"nhanvien"` vào `Accounts` nếu cần vai đó. **Chỉ bật cho buổi demo**; mặc định allowlist chỉ có `minhquan`. |

### Checklist demo

- [x] `/` và `/Catalog` có sản phẩm và ảnh.
- [x] Đăng nhập `admin` vào `/Admin`; đăng nhập `minhquan` bị từ chối `/Admin`.
- [x] Đặt đơn COD; đơn hiện trong Admin.
- [x] Đặt đơn chuyển khoản, thấy VietQR; đã cấu hình `Payments:WebhookSecret` để thử qua `simulate-webhook.ps1`.
- [x] Chat: khách nhắn, nhân viên nhận (SignalR qua Server-Sent Events).
- [x] Chatbot trả lời (AI hoặc gợi ý CSDL).
- [x] `/Admin/ScanOrder` hoạt động qua HTTPS (hỗ trợ camera, tải ảnh QR và nhập tay mã đơn).
- [x] Google Login: đã cấu hình và xác minh nút "Đăng nhập bằng Google" quay lại site thành công (`/signin-google`).
- [x] `/swagger` trả 404; `/nope` trả trang 404 tiếng Việt.
- [x] Sau khi chấm xong: tắt `/demo` (nếu có bật), đổi mật khẩu demo.

### Kết quả kiểm chứng trên Somee thật (17/12/2026)

- **SignalR:** Đã kiểm chứng chạy ổn định trên Somee qua cơ chế Server-Sent Events (`200 OK`) cho cả `/hubs/support-chat` và `/hubs/notifications`.
- **Dung lượng host & DB:** Đã kiểm chứng đủ cho gói free — web chiếm ~48 MB / 150 MB, dữ liệu DB thực tế (gồm 513 đơn demo) chiếm ~12 MB / 30 MB.
- **HTTPS:** Hoạt động ổn định tại `https://nhom11-tuixach.somee.com/` (đáp ứng yêu cầu cấp quyền camera cho `/Admin/ScanOrder`).
- **Dịch vụ ngoài (SMTP / LLM / Pixabay / Geo):** Đã cấu hình Gmail SMTP (`587`/`StartTls`), Groq/OpenRouter và Pixabay trong `appsettings.Production.json` trên host. Khi dịch vụ ngoài gián đoạn hoặc chưa đặt khóa, ứng dụng tự chuyển sang dữ liệu dự phòng (CSDL/snapshot) mà không làm sập trang.
- **Khởi tạo CSDL:** Trên gói free Somee, đã nạp thành công **27 bảng vật lý** + **41 bản ghi** `__EFMigrationsHistory` vào `do_an_LTW` bằng script SQL idempotent (có `SET ANSI_NULLS ON; SET QUOTED_IDENTIFIER ON;` trước mỗi batch `GO` do DB có filtered unique index), tránh rủi ro timeout/cắt script khi chạy 41 migration nối tiếp.
- **Đăng nhập Google:** Đã cấu hình và xác minh thành công với `https://nhom11-tuixach.somee.com/signin-google` (sau khi bổ sung mapping claim `verified_email` / `email_verified` ở commit `87138f2`).

### Sự cố thường gặp khi demo trên Somee

| Hiện tượng | Nguyên nhân | Cách xử lý |
|---|---|---|
| Trang 500.19/500.30, không lên | Thiếu .NET 8 trên gói hoặc `appsettings.Production.json` sai JSON | Chọn gói .NET 8; kiểm tra JSON (không dấu phẩy thừa; chú thích `//` được phép). Bật tạm `stdoutLogEnabled="true"` trong `web.config`. |
| Log: `ConnectionStrings:DefaultConnection chưa được cấu hình` | Còn placeholder | Điền chuỗi kết nối thật. |
| Log: `MIGRATE THẤT BẠI` | Sai chuỗi kết nối hoặc thiếu quyền DDL | Sửa chuỗi; hoặc chạy script SQL idempotent ([mục 2](#2-tạo-schema-trong-db)). |
| Log: `Bỏ qua seed: thiếu Demo:AdminPassword...` | Mật khẩu demo để placeholder hoặc dưới 6 ký tự | Điền mật khẩu, khởi động lại. |
| Trang chủ rỗng | Chưa seed | Bật `SeedDemoData`; seed chỉ chạy khi chưa có sản phẩm. |
| `/demo` 404 | Thiếu một trong hai cờ QuickLogin | Bật cả `Enabled` và `AllowOutsideDevelopment`. |
| Webhook 503 | Chưa có `Payments:WebhookSecret` | Điền khóa, khởi động lại. |
| Không nhận email | Chưa có `AppPassword` hoặc Somee chặn SMTP | Xem `/Admin/EmailLog`; dùng demo không cần email. |
| Chat không kết nối | WebSocket bị tắt, proxy chặn `/hubs/*` | Thử lại (SignalR tự hạ về Server-Sent Events hoặc long polling); kiểm tra log trình duyệt. |
