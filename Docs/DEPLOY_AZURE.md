# Triển khai BaSau trên Azure App Service

Tài liệu dành cho Azure App Service (.NET 8, Linux hoặc Windows) và Azure SQL Database. Quy trình Somee/IIS vẫn ở [DEPLOY.md](DEPLOY.md).

## Tài nguyên và giới hạn

- Azure App Service chạy .NET 8, một App Service plan và Azure SQL Database. Cần máy phát triển có .NET SDK 8 và `dotnet-ef`, cùng quyền chạy SQL migration.
- Có thể bắt đầu bằng gói App Service F1 và lựa chọn Azure SQL miễn phí nếu tài khoản/khu vực hỗ trợ. Kiểm tra hạn mức hiện hành trong Azure Portal trước khi tạo: gói miễn phí giới hạn CPU, bộ nhớ, dung lượng và tính năng; dịch vụ có thể ngủ khi ít truy cập nên lần mở đầu chậm. Gói SQL miễn phí cũng có hạn mức sử dụng/lưu trữ. Chọn gói trả phí phù hợp khi cần Always On, tải ổn định hoặc scale.
- Tạo Azure SQL logical server và database; cấu hình firewall cho IP máy chạy migration. Nếu dùng kết nối từ App Service, cấu hình quy tắc mạng phù hợp. Tùy chọn “Allow Azure services and resources to access this server” mở rộng quyền truy cập tới dịch vụ Azure nói chung, nên chỉ dùng khi chấp nhận phạm vi đó.

## Application settings

Trong App Service → Environment variables → App settings, đặt các khóa `A__B` sau. Mọi giá trị dưới đây là mẫu; thay trong Azure Portal, không commit giá trị thật. Chuỗi kết nối nên dùng `Encrypt=True` và xác thực chứng chỉ TLS đúng cách.

| Khóa | Giá trị mẫu | Khi nào cần |
|---|---|---|
| `ConnectionStrings__DefaultConnection` | `Server=tcp:<máy-chủ>.database.windows.net,1433;Database=<cơ-sở-dữ-liệu>;User ID=<người-dùng>;Password=<mật-khẩu>;Encrypt=True;` | Bắt buộc |
| `ASPNETCORE_ENVIRONMENT` | `Production` | Bắt buộc |
| `Payments__WebhookSecret` | `<khóa-webhook>` | Khi dùng webhook thanh toán. Ưu tiên ghi `Payments:WebhookSecret` trong `appsettings.Production.json` (file không commit); đặt biến này trên App Service chỉ là cách thay thế. Máy phát triển dùng `appsettings.Local.json` |
| `EmailSettings__SenderEmail` | `<email-gửi>` | Khi gửi email |
| `EmailSettings__AppPassword` | `<mật-khẩu-ứng-dụng>` | Khi gửi email |
| `EmailSettings__SmtpServer` | `<máy-chủ-smtp>` | Khi đổi SMTP mặc định |
| `EmailSettings__Port` | `<cổng-smtp>` | Khi đổi SMTP mặc định |
| `EmailSettings__SecureSocket` | `<kiểu-bảo-mật-smtp>` | Khi đổi SMTP mặc định |
| `BankTransfer__BankId` | `<mã-ngân-hàng>` | Khi dùng chuyển khoản |
| `BankTransfer__AccountNo` | `<số-tài-khoản>` | Khi dùng chuyển khoản |
| `BankTransfer__AccountName` | `<tên-người-nhận>` | Khi dùng chuyển khoản |
| `ForwardedHeaders__Enabled` | `<true-hoặc-false>` | Chỉ bật khi đã biết proxy tin cậy |
| `ForwardedHeaders__KnownProxies__0` | `<ip-proxy>` | Cần nếu bật ForwardedHeaders |
| `ForwardedHeaders__TrustProto` | `<true-hoặc-false>` | Chỉ bật nếu proxy ghi đè `X-Forwarded-Proto` |

Các khóa email, ngân hàng và webhook có mô tả chi tiết tại [DEPLOY.md, mục 4](DEPLOY.md#4-biến-môi-trường--cấu-hình-cần-đặt). Không bật `Demo__QuickLogin__Enabled` trên site công khai có dữ liệu thật; đọc [cảnh báo demo](DEPLOY.md#cảnh-báo-đăng-nhập-nhanh-demo).

## Chuẩn bị cơ sở dữ liệu và admin

Production không tự chạy migration hay seed. Trên máy dev, tại `DoAnLTW/DoAnLTW`, sinh script:

```bash
dotnet ef migrations script --idempotent -o schema.sql
```

Chạy `schema.sql` trên Azure SQL bằng công cụ SQL đã kết nối và kiểm tra bảng `__EFMigrationsHistory`. Không commit script nếu chứa thông tin môi trường. Có thể dùng `dotnet ef database update --connection "<chuỗi-kết-nối-Azure-SQL>"` từ máy dev khi firewall và quyền SQL cho phép; lưu ý dòng lệnh có thể nằm trong lịch sử shell. Xem [hướng dẫn migration](DEPLOY.md#2-tạo-schema-trong-db) và [tạo admin đầu tiên](DEPLOY.md#3-tạo-tài-khoản-quản-trị-đầu-tiên). Chưa có công cụ tạo admin Production tự động.

## Triển khai thủ công qua GitHub Actions

1. Tạo App Service với runtime .NET 8 và cấu hình các Application settings trên. Bật HTTPS Only và WebSockets trong cấu hình App Service để SignalR ở `/hubs/*` hoạt động; bật Always On nếu gói hỗ trợ. Workflow cài cả SDK .NET 10 để build các dự án test trong solution, còn ứng dụng web vẫn publish .NET 8.
2. Lưu tên App Service trong GitHub repository variable `AZURE_WEBAPP_NAME`; lưu publish profile tải từ Azure Portal trong repository secret `AZURE_WEBAPP_PUBLISH_PROFILE`. Không đưa profile vào repo hoặc log. Sau khi lưu, GitHub Actions có quyền triển khai ứng dụng; quản lý quyền truy cập repository tương ứng.
3. Chạy workflow **Deploy Azure** bằng `workflow_dispatch`. `run_tests` mặc định tắt vì bộ integration test cần SQL Server riêng; nếu bật, chuẩn bị hạ tầng test trước. Workflow build solution, tùy chọn test, publish, lưu artifact rồi deploy. Workflow không tự chạy khi push.
4. Sau deploy, mở site và làm [checklist kiểm tra](DEPLOY.md#8-checklist-sau-khi-deploy), đặc biệt đăng nhập, ảnh tải lên, SignalR, email và thanh toán.

## Hạn chế lưu trữ

Ảnh sản phẩm ở `wwwroot/HinhAnh/` và cache banner ngày lễ ở `wwwroot/images/holiday-cache/` (ứng dụng không dùng `App_Data`). Các tệp này nằm trên ổ lưu trữ của App Service. Cần sao lưu trước khi deploy/đổi gói, kiểm tra cơ chế lưu trữ của gói và hệ điều hành đang dùng. Khi scale ngang, các instance có thể không nhìn thấy cùng tệp hoặc tệp không bền qua thay đổi môi trường. Trước khi scale, chuyển upload sang kho chung như Azure Blob Storage (cần sửa ứng dụng).

## Xử lý sự cố

| Hiện tượng | Kiểm tra |
|---|---|
| HTTP 500/500.30 khi khởi động | Xem App Service logs; kiểm tra `ConnectionStrings__DefaultConnection`, quyền SQL và schema đã migrate. 500.30 có nhiều nguyên nhân, không chỉ SQL. |
| SQL báo không kết nối được | Kiểm tra server/database, firewall và IP nguồn; cân nhắc phạm vi của “Allow Azure services” trước khi bật. |
| Chat không kết nối | Kiểm tra WebSockets của App Service và kết nối `/hubs/*` trong trình duyệt. |
| Lỗi CORS hoặc chuyển hướng HTTPS | Kiểm tra origin/URL thực tế, HTTPS Only và cấu hình forwarded headers/proxy tin cậy; xem log trước khi thay đổi. |
| Ảnh tải lên mất | Kiểm tra quyền ghi, đường dẫn và việc deploy/scale thay đổi ổ lưu trữ. |

## Chưa kiểm chứng

Tài liệu và workflow này **chưa được chạy thử trên tài khoản Azure thật**. Không coi các bước trên là kết quả triển khai đã xác nhận.

- **NHÓM ĐIỀN:** Ngày, gói App Service/Azure SQL và khu vực đã thử: `<điền-vào>`
- **NHÓM ĐIỀN:** Kết quả migration, deploy, WebSocket, upload và checklist: `<điền-vào>`
- **NHÓM ĐIỀN:** Lỗi phát sinh, cách xử lý và link run Actions: `<điền-vào>`

### Cấu hình cửa hàng (`StoreSettings`)

Giá trị trong `appsettings.json` chỉ là dữ liệu mẫu công khai. Nếu nâng cấp từ bản cũ còn bảng `CauHinhCuaHang`, cần chép các giá trị đã chỉnh sang App settings trước khi chạy migration xóa bảng, và khởi động lại App Service sau khi thay đổi cấu hình.

| Khóa App settings | Ý nghĩa |
|---|---|
| `StoreSettings__StoreName` | Tên cửa hàng |
| `StoreSettings__Hotline` | Số hotline liên hệ |
| `StoreSettings__Email` | Email liên hệ của cửa hàng |
| `StoreSettings__Address` | Địa chỉ cửa hàng |
| `StoreSettings__OpeningHours` | Giờ mở cửa |
| `StoreSettings__GiftWrapFee` | Phí gói quà (VNĐ) |
| `StoreSettings__LowStockThreshold` | Ngưỡng cảnh báo tồn kho thấp |
| `StoreSettings__WarrantyMonths` | Số tháng bảo hành tính từ ngày đặt hàng |
| `StoreSettings__Announcement__Enabled` | Bật/tắt thanh thông báo đầu trang (`true`/`false`) |
| `StoreSettings__Announcement__Text` | Nội dung thanh thông báo |
| `StoreSettings__Announcement__Link` | Đường dẫn đích khi bấm thanh thông báo |
