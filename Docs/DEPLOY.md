# Hướng dẫn đưa BaSau lên host (Somee / IIS)

## Chọn nền tảng

- **Somee/IIS (demo, cấu hình bằng `appsettings.Production.json`):** làm theo [DEPLOY_SOMEE.md](DEPLOY_SOMEE.md); tài liệu này giữ phần tổng quát.
- **Azure App Service + Azure SQL:** xem [DEPLOY_AZURE.md](DEPLOY_AZURE.md). Quy trình Azure chưa được kiểm chứng trên tài khoản thật.

Tài liệu cho người mới. **Trạng thái kiểm chứng:** các bước dưới đây được viết từ mã nguồn và cấu hình trong repo. **Chưa có lần triển khai thật nào lên Somee hay IIS được nhóm chạy và ghi lại**, nên mọi bước đều là "đúng theo mã, chưa thử trên host". Gặp khác biệt thì ghi lại vào mục [Lỗi thường gặp](#lỗi-thường-gặp).

Không bao giờ ghi giá trị thật (chuỗi kết nối, mật khẩu, khóa API) vào file trong repo; repo công khai. Đặt chúng trong `appsettings.Production.json` (đã nằm trong `.gitignore`, tạo từ `appsettings.Production.example.json`) hoặc trong biến môi trường của host.

## 0. Điều cần biết trước (khác với lúc chạy local)

1. **Production mặc định không tự migrate và không tự seed**, nhưng có cờ cấu hình: `Database:MigrateOnStartup` (chạy `MigrateAsync()`) và `Database:SeedDemoData` (nạp tài khoản và dữ liệu mẫu khi CSDL trống; cần `Demo:AdminPassword`, `Demo:StaffPassword`, `Demo:CustomerPassword`). Development bật cả hai theo mặc định. Không bật cờ nào thì app kết nối thẳng vào DB và giả định schema đã có ([mục 2](#2-tạo-schema-trong-db)). Seed demo ở Production ghi cảnh báo lớn vào log và chỉ nên dùng cho buổi demo.
2. **Production không có tài khoản admin sẵn** trừ khi bật `Database:SeedDemoData` ([mục 3](#3-tạo-tài-khoản-quản-trị-đầu-tiên)).
3. Ứng dụng **không còn đọc file `.env`** (đã gỡ hẳn). Ở host, đặt cấu hình trong `appsettings.Production.json` hoặc biến môi trường. Ở máy phát triển, dùng `dotnet user-secrets set "<Khóa>" "<giá trị>"` trong project `DoAnLTW/DoAnLTW`, hoặc `appsettings.Development.json` cục bộ không chứa bí mật thật.
4. `appsettings.json` trong repo chỉ chứa giá trị an toàn hoặc placeholder `<điền-khi-deploy>` (coi như chưa cấu hình). Chuỗi kết nối là `localhost`; email gửi và tài khoản nhận chuyển khoản là **giá trị giả**. Khi triển khai thật, ghi đè trong `appsettings.Production.json` (xem mục 4).

## 1. Chuẩn bị

- Host chạy được ASP.NET Core 8 (Somee: chọn gói Windows có .NET 8; IIS: cài *.NET 8 Hosting Bundle*). Chưa kiểm chứng gói Somee cụ thể nào đủ.
- Một CSDL SQL Server **trống** do host cấp, kèm chuỗi kết nối (tên máy chủ, tên DB, user, mật khẩu do host cho).
- Máy dev có .NET SDK 8 (để publish) và `dotnet-ef` (`dotnet tool install --global dotnet-ef`) nếu dùng phương án script.

## 2. Tạo schema trong DB

Repo có **40 migration** EF Core (thư mục `DoAnLTW/DoAnLTW/Migrations/`, không tính `.Designer.cs` và `ModelSnapshot`, tính tới 16/12/2026). Chọn một cách.

### Cách A (khuyên dùng): sinh script SQL rồi chạy tay

Chạy trên máy dev, trong thư mục dự án web:

```bash
cd DoAnLTW/DoAnLTW
dotnet ef migrations script --idempotent -o schema.sql
```

Mở `schema.sql` bằng công cụ SQL của host (SSMS, Azure Data Studio, hoặc trang quản trị SQL của Somee) và chạy trên DB trống. `--idempotent` cho phép chạy lại an toàn: migration nào đã có trong bảng `__EFMigrationsHistory` sẽ bị bỏ qua. Không commit `schema.sql`.

Nếu host giới hạn kích thước một lần chạy, tách script theo từng `GO` hoặc chạy từng migration (`dotnet ef migrations script <từ> <đến>`).

### Cách B: chạy migration từ máy dev nhắm thẳng vào DB host

Chỉ dùng khi host cho phép kết nối SQL từ ngoài. Đặt chuỗi kết nối bằng biến môi trường của phiên shell (không ghi ra file), rồi:

```bash
# bash; PowerShell dùng $env:ConnectionStrings__DefaultConnection = "..."
export ConnectionStrings__DefaultConnection='<chuỗi kết nối của host>'
cd DoAnLTW/DoAnLTW
dotnet ef database update
```

Tài khoản SQL cần quyền tạo bảng, ràng buộc, chỉ mục (ví dụ `db_ddladmin` + `db_datareader`/`db_datawriter`, hoặc `db_owner` cho lần đầu). Mô hình hiện tại có **26 thực thể (26 `DbSet`) + 1 bảng nối N-N `TuiXachDipTang` = 27 bảng vật lý** trong `DbContext_TuiXach`; thời gian chạy toàn bộ migration trên DB trống chưa được nhóm đo trên host.

> Ghi chú về `MigrateAsync()`: đặt `Database:MigrateOnStartup=true` trong `appsettings.Production.json` để app tự migrate khi khởi động (lỗi được ghi log, app không dừng). Không đặt cờ thì chỉ Development tự migrate; xem [MIGRATIONS_CHANGELOG.md](MIGRATIONS_CHANGELOG.md).

## 3. Tạo tài khoản quản trị đầu tiên

Mật khẩu được băm bằng `IPasswordService` nên **không thể tự viết `INSERT` SQL cho tài khoản mới**. Các lựa chọn:

1. **Seed bằng cờ cấu hình (khuyên dùng cho demo):** đặt `Database:SeedDemoData=true` cùng `Demo:AdminPassword`, `Demo:StaffPassword`, `Demo:CustomerPassword` trong `appsettings.Production.json`. Lần khởi động đầu (CSDL chưa có sản phẩm) tạo `admin`, `nhanvien`, năm khách mẫu và dữ liệu mẫu. Mật khẩu lấy từ cấu hình, không có mật khẩu mặc định ở Production. Xem [DEPLOY_SOMEE.md](DEPLOY_SOMEE.md).
2. **Seed một lần từ máy dev:** đặt `ASPNETCORE_ENVIRONMENT=Development` và `ConnectionStrings__DefaultConnection` trỏ vào DB host, chạy app local một lần. Tài khoản demo dùng **mật khẩu demo-only xem trong `Data/DbInitializer.cs`**; phải đổi mật khẩu hoặc xóa trước khi mở công khai.
3. **Đăng ký tài khoản qua web rồi nâng vai trò bằng SQL:** đăng ký tại `/Account/Register`, sau đó cập nhật cột `vaiTro` của bảng `TaiKhoans` thành `Quản trị viên` (đúng chuỗi trong `Constants/AppConstants.cs`). Cột `PhienQuyen` nên tăng thêm 1 để phiên cũ bị buộc đăng nhập lại.

Dù chọn cách nào, kiểm tra lại bằng checklist ở mục 8.

## 4. Biến môi trường / cấu hình cần đặt

Mọi khóa dưới đây đã có trong `appsettings.json` (giá trị an toàn hoặc placeholder). **Cách chính: đặt giá trị trong `appsettings.Production.json`** (JSON lồng, ví dụ `"Payments": { "WebhookSecret": "..." }`; mẫu: `appsettings.Production.example.json`). Bảng đầy đủ khóa, mặc định và tính năng cần: [DEPLOY_SOMEE.md](DEPLOY_SOMEE.md#kiểm-kê-khóa-cấu-hình). Cột đầu bên dưới là tên biến môi trường tương đương `A__B` (hai dấu gạch dưới) cho host nào dùng biến; biến môi trường luôn ghi đè appsettings. Thêm các khóa `Database__MigrateOnStartup`, `Database__SeedDemoData`, `Demo__AdminPassword`, `Demo__StaffPassword`, `Demo__CustomerPassword` (xem mục 0 và 3).

| Biến môi trường | Bắt buộc? | Ý nghĩa |
|---|---|---|
| `ConnectionStrings__DefaultConnection` | Có | Chuỗi kết nối SQL Server của host. Không dùng giá trị `localhost` trong repo. |
| `Payments__WebhookSecret` (hoặc `Payments:WebhookSecret` trong `appsettings.Production.json`) | Chỉ khi dùng webhook | Khóa HMAC-SHA256 cho `POST /api/payments/webhook`. Ưu tiên đặt `Payments:WebhookSecret` trong `appsettings.Production.json` trên máy chủ (file không commit, không ghi khóa thật vào `appsettings.json` của repo); biến môi trường là cách thay thế. Máy phát triển đặt trong `appsettings.Local.json` (đã có trong `.gitignore`). Để trống thì webhook trả 503 `unconfigured` và trang Admin/BankTransactions báo chưa cấu hình. Dùng chuỗi ngẫu nhiên dài, không dùng lại mật khẩu khác. |
| `EmailSettings__SenderEmail` | Nếu gửi mail | Địa chỉ gửi. Giá trị trong `appsettings.json` là giả; ghi đè bằng địa chỉ gửi thật trên host. |
| `EmailSettings__AppPassword` | Nếu gửi mail | "Mật khẩu ứng dụng" Gmail 16 ký tự (bật xác minh 2 bước trước). **Để trống thì không gửi mail**; đặt hàng vẫn thành công. |
| `EmailSettings__SmtpServer`, `__Port`, `__SecureSocket` | Không | Mặc định `smtp.gmail.com`, `587`, `StartTls`. Chỉ đổi nếu dùng SMTP khác. |
| `BankTransfer__BankId`, `BankTransfer__AccountNo`, `BankTransfer__AccountName` | Có | Tài khoản nhận chuyển khoản dùng để sinh VietQR. Giá trị trong repo là giả; ghi đè trên host khi triển khai thật. `BankTransfer__BankId` là mã ngân hàng công khai. Không ghi thông tin thật vào repo. |
| `Chatbot__Groq__ApiKey`, `Chatbot__OpenRouter__ApiKey` | Không | Không có khóa thì chatbot dùng gợi ý từ CSDL. |
| `Authentication__Google__ClientId`, `Authentication__Google__ClientSecret` | Không | Đăng nhập Google. Placeholder/để trống thì nút ẩn và `/Account/GoogleLogin` 404. Redirect URI `https://<host>/signin-google`; xem [DEPLOY_SOMEE.md](DEPLOY_SOMEE.md#đăng-nhập-google). `ClientSecret` là bí mật. |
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

`EmailService` gửi SMTP qua hàng đợi nền, lỗi gửi không chặn đặt hàng. Chưa có lần gửi mail thật nào được nhóm xác minh (`AppPassword` mặc định để trống). Nếu host chặn cổng 587 ra ngoài, mail sẽ không đi; xem log và bảng nhật ký email trong Admin (`/Admin/EmailLog`).

### Webhook thanh toán

Endpoint `POST /api/payments/webhook` yêu cầu hai header `X-Webhook-Timestamp` (giây Unix, lệch quá ±5 phút bị từ chối) và `X-Webhook-Signature` (HMAC-SHA256 theo `Payments:WebhookSecret`; công thức ở `BankWebhookService.ComputeSignature`). Khóa đặt ưu tiên trong `appsettings.Production.json` trên máy chủ (hoặc `appsettings.Local.json` khi chạy local). Chưa có tích hợp với cổng/ngân hàng thật nào trong repo; để thử, dùng `scripts/simulate-webhook.ps1`, script đọc khóa từ biến môi trường `Payments__WebhookSecret` hoặc, nếu không có, từ `Payments:WebhookSecret` trong `DoAnLTW/DoAnLTW/appsettings.Local.json`.

### Sau reverse proxy (IIS ARR, Nginx, Cloudflare)

Mặc định ứng dụng **không** tin `X-Forwarded-*`, nên mọi khách sẽ có chung IP của proxy và dùng chung hạn mức rate limit. Để rate limit theo IP khách thật:

| Biến | Giá trị |
|---|---|
| `ForwardedHeaders__Enabled` | `true` |
| `ForwardedHeaders__KnownProxies__0` | IP của reverse proxy (thêm `__1`, `__2`... nếu có nhiều) |
| `ForwardedHeaders__TrustProto` | `true` chỉ khi proxy luôn ghi đè `X-Forwarded-Proto` |

Nếu `Enabled=true` mà `KnownProxies` rỗng hoặc không hợp lệ, app bỏ qua header và ghi cảnh báo khi khởi động. Chi tiết: [ARCHITECTURE.md](ARCHITECTURE.md), mục "Triển khai sau reverse proxy". Nếu host chuyển HTTPS ở lớp proxy, ứng dụng đang gọi `UseHttpsRedirection`; nếu log báo `Failed to determine the https port`, đặt biến `ASPNETCORE_HTTPS_PORT` hoặc `https_port` (chưa thử trên Somee).

## 5. Build và publish

```bash
dotnet publish DoAnLTW/DoAnLTW/DoAnLTW.csproj -c Release -o publish
```

Thư mục `publish/` chứa `DoAnLTW.dll`, `web.config` và `wwwroot/`. Tải toàn bộ nội dung `publish/` lên thư mục gốc của site (FTP/Web Deploy của host). `appsettings.Production.json` (nếu bạn đã tạo cạnh `appsettings.json`) được SDK tự chép vào `publish/`; không commit file này. Đừng tải `appsettings.Development.json` chứa cấu hình riêng của máy bạn nếu có sửa.

Trên IIS: tạo site trỏ vào thư mục này, Application Pool đặt **No Managed Code**, cài Hosting Bundle. SignalR (`/hubs/notifications`, `/hubs/support-chat`) cần bật WebSocket (IIS: tính năng *WebSocket Protocol*). Nếu host không có WebSocket, SignalR có thể hạ về kiểu kết nối khác, **chưa kiểm chứng**.

## 6. Thư mục cần quyền ghi

Tài khoản chạy Application Pool (trên IIS thường là `IIS AppPool\<tên pool>`) cần quyền **ghi** vào:

| Thư mục (tính từ gốc site) | Dùng cho |
|---|---|
| `wwwroot/HinhAnh/` | Ảnh sản phẩm do Admin tải lên (`ProductService`) |
| `wwwroot/images/holiday-cache/` | Ảnh banner ngày lễ cache từ Pixabay |

Ghi chú: repo **không** có thư mục `wwwroot/uploads` hay `App_Data`; ứng dụng chỉ ghi tệp lên `wwwroot/HinhAnh/` và `wwwroot/images/holiday-cache/`. Nếu thiếu quyền ghi, thao tác tải ảnh sẽ lỗi. Mỗi lần publish đè có thể ghi đè hoặc xóa ảnh đã tải lên: cần sao lưu `wwwroot/HinhAnh/` và `wwwroot/images/holiday-cache/` trước khi triển khai lại (hoặc dùng publish không xóa file đích).

## 7. Mở ứng dụng lần đầu

1. Truy cập trang chủ. Lần đầu có thể chậm vì app nạp (`StartupWarmup`, đồng bộ ngày lễ từ Tallyfy, cache); số đo thật trên host chưa có.
2. Nếu thấy trang lỗi hoặc 500, bật tạm `stdoutLogEnabled="true"` trong `web.config` (IIS) hoặc xem log của host, rồi tắt lại sau khi xong.

## 8. Checklist sau khi deploy

- [ ] `/` mở được, có sản phẩm (nếu DB trống thì trang rỗng là đúng; chưa seed).
- [ ] Bảng `__EFMigrationsHistory` có đủ 40 dòng migration.
- [ ] Đăng nhập admin được; mật khẩu demo đã đổi hoặc tài khoản demo đã xóa.
- [ ] `/Admin` với tài khoản khách bị chuyển tới trang không đủ quyền.
- [ ] Thêm sản phẩm kèm ảnh thành công và ảnh hiển thị (kiểm tra quyền ghi `wwwroot/HinhAnh`).
- [ ] Đặt thử một đơn COD; đơn xuất hiện trong Admin.
- [ ] Đặt thử đơn chuyển khoản: thấy mã VietQR và đúng tài khoản cửa hàng thật.
- [ ] Gọi thử webhook bằng `scripts/simulate-webhook.ps1` với đơn thử; đơn chuyển sang đã thanh toán, sau đó thử lại cùng mã giao dịch không tạo thêm.
- [ ] Đặt `Payments:WebhookSecret` trong `appsettings.Production.json` (hoặc biến `Payments__WebhookSecret`); gọi webhook thiếu/sai chữ ký phải trả 401.
- [ ] Gửi thử email (đăng ký có xác minh hoặc đặt hàng): nhận được thư, hoặc ghi nhận rõ là chưa cấu hình.
- [ ] Chat khách - nhân viên hoạt động (kiểm tra WebSocket) và thông báo đơn thời gian thực.
- [ ] Nếu bật `ForwardedHeaders`: đăng nhập sai liên tục từ hai mạng khác nhau không khóa chung nhau.
- [ ] `/swagger` trả 404 ở Production (trừ khi cố ý bật).
- [ ] Trang `/nope` trả 404 tiếng Việt, không lộ stack trace.
- [ ] `ASPNETCORE_ENVIRONMENT` là `Production`.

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
| POST thân lớn (ví dụ ảnh) trả 400, không phải 413 | Vượt giới hạn mặc định của Kestrel/IIS | Chưa xác định chính xác nguyên nhân/ngưỡng; webhook riêng trả 413 khi thân >64KB. Xem README mục "Phạm vi & hạn chế đã biết" |

## CẢNH BÁO đăng nhập nhanh demo

Không bật `Demo__QuickLogin__Enabled` trên site công khai có dữ liệu thật và **không đưa `admin` vào allowlist trên site công khai**. Mặc định allowlist chỉ có `minhquan`; quyền quản trị chỉ đăng nhập nhanh khi người vận hành thêm tên `admin` tường minh. Nếu cần cho giảng viên chấm, dùng máy và DB demo chỉ chứa dữ liệu mẫu, bật rõ `Demo__QuickLogin__Enabled=true`, đặt `Demo__QuickLogin__Accounts__1=admin` nếu cần vai quản trị, và (ngoài Development) `Demo__QuickLogin__AllowOutsideDevelopment=true`. Đặt lại tính năng về tắt ngay sau khi chấm.

### Demo ngoại tuyến và cache ngày lễ

Đặt biến môi trường `ExternalApis__OfflineMode=true` trước khi chạy để chặn các lệnh HTTP tới Nominatim, OSM tile, Tallyfy, Pixabay và LLM. Ngày lễ đọc từ `Data/Fallback/ngay-le-2026-2030.json` được copy cạnh bản build; tập tin nằm ngoài `wwwroot`. VietQR vẫn sinh tại server. `ExternalApis__TimeoutSeconds` mặc định 3 giây cho Nominatim, OSM, Tallyfy và Pixabay; timeout riêng của LLM giữ nguyên. Cache API trong bộ nhớ mất sau restart. Migration `DropApiCacheAndNgayLe` xóa dữ liệu hai bảng cũ; sao lưu nếu cần giữ dữ liệu lịch sử.

## Đăng nhập Google

Tạo OAuth client loại **Web application** trong Google Cloud Console. Thêm Authorized redirect URI `https://<host>/signin-google` cho môi trường triển khai và `https://localhost:<port>/signin-google` cho máy phát triển (đúng cổng HTTPS đang chạy).

Đặt `Authentication:Google:ClientId` và `Authentication:Google:ClientSecret` bằng `dotnet user-secrets set` trong project `DoAnLTW/DoAnLTW` khi phát triển, hoặc bằng biến môi trường `Authentication__Google__ClientId` và `Authentication__Google__ClientSecret` trên máy chủ. Không đưa khóa vào repository. Thiếu một trong hai khóa thì nút và endpoint đăng nhập Google đều tắt. Tài khoản Google phải có email đã xác minh; tài khoản nội bộ có cùng email cũng phải được xác minh trước khi liên kết. Người dùng mới có thể dùng Quên mật khẩu để đặt mật khẩu nội bộ.

Hệ thống chỉ nhận diện theo email đã xác minh, không lưu Google subject ID. Nếu email Google đổi, hệ thống có thể tạo tài khoản mới. Luồng chưa được kiểm chứng với Google thật cho đến khi nhóm cấu hình khóa và thử trên domain triển khai.

**Lưu ý về tài khoản Nhân viên/Quản trị viên:** tài khoản Google có email trùng với một tài khoản Nhân viên hoặc Quản trị viên (email đã xác minh) sẽ đăng nhập vào chính tài khoản đó. Chỉ cấu hình Google khi chấp nhận điều này. Các tài khoản back-office phải dùng email do chính chủ kiểm soát.
