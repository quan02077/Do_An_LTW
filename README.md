# BaSau Bags

Đồ án Lập trình Web mô phỏng cửa hàng túi xách và balo. Khách xem sản phẩm, đặt hàng và theo dõi đơn. Nhân viên quản lý hàng hóa, xử lý đơn và hỗ trợ khách. Quản trị viên có thêm quyền cấp vai trò và hạng VIP.

Các mở rộng gồm cấu hình cửa hàng qua `StoreSettings`, đặt quà tặng, đối soát chuyển khoản bằng webhook và mua theo dịp.

## Chạy đồ án

1. Cài .NET SDK 8 và SQL Server hoặc LocalDB. Nếu chạy test, cài thêm .NET SDK 10.
2. Đặt chuỗi kết nối trong `DoAnLTW/DoAnLTW/appsettings.Local.json` (xem [các bước cài đặt trên máy mới](Docs/CAI_DAT_NHANH.md)); có thể dùng biến môi trường `ConnectionStrings__DefaultConnection` thay thế. Khi chạy ở Development, ứng dụng áp dụng migration và nạp dữ liệu mẫu nếu cần.
3. Mở [run.bat](run.bat) hoặc chạy lệnh dưới đây từ thư mục gốc. Vào `http://localhost:5226` hoặc địa chỉ được in ở terminal.

```powershell
dotnet run --project DoAnLTW/DoAnLTW/DoAnLTW.csproj
```

Để thử trên điện thoại, mở [chay-lan.bat](chay-lan.bat) rồi vào địa chỉ IP mà script in ra. Máy tính và điện thoại cần cùng Wi-Fi. Cấu hình SMTP, chatbot và ảnh ngoài trên máy phát triển bằng `dotnet user-secrets set "<Khóa>" "<giá trị>"` trong project `DoAnLTW/DoAnLTW` (ví dụ `EmailSettings:SenderEmail`, `EmailSettings:AppPassword`, `Chatbot:Groq:ApiKey`, `Chatbot:OpenRouter:ApiKey`, `Pixabay:ApiKey`, `Payments:WebhookSecret`). Ứng dụng không đọc file `.env`.

| Tài khoản demo | Dùng để thử |
| --- | --- |
| `minhquan` / `123456` | Giỏ hàng, đặt hàng, theo dõi đơn và chat hỗ trợ. |
| `admin` / `123456` | Sản phẩm, danh mục, đơn hàng, thống kê và quản lý quyền. |

Hai tài khoản trên do bộ nạp dữ liệu mẫu tạo trên CSDL mới. Hệ thống chỉ có **3 vai trò đăng nhập** (`Quản trị viên`, `Nhân viên bán hàng`, `Khách hàng`) kèm cờ VIP (`KhachHang.isVip`), **không có vai trò Quản lý**. Nhân viên bán hàng vận hành cửa hàng; riêng quản lý quyền (`/Admin/RoleManagement`), xác nhận đã nhận tiền chuyển khoản (`ConfirmPayment`), đối soát giao dịch ngân hàng (`/Admin/BankTransactions`), cấu hình gói trả góp (`/Admin/Installment`) và tải/xóa ảnh banner (`/api/banner-images/{khoa}`) chỉ dành cho **Quản trị viên**. [Ma trận quyền](Docs/ROLE_MATRIX.md)

Trong Production, mặc định ứng dụng không tự migration hoặc seed; người triển khai chuẩn bị CSDL và tài khoản quản trị. Có thể bật `Database:MigrateOnStartup` và `Database:SeedDemoData` trong `appsettings.Production.json` (không commit) cho buổi demo, xem [triển khai demo lên Somee](Docs/DEPLOY.md#demo-nhanh-trên-somee). Trang đăng nhập nhanh `/demo` chỉ mở khi cấu hình cho phép. [Hướng dẫn triển khai](Docs/DEPLOY.md)

## Ba việc có thể demo

1. Đăng nhập bằng khách rồi mở khu Admin để xem cách ứng dụng từ chối truy cập.
2. Tìm một túi, thêm vào giỏ, đặt COD và mở lịch sử đơn.
3. Đăng nhập bằng Admin, thêm một loại túi và kiểm tra mục mới trên danh sách.

Khách cũng có thể lọc theo dịp tặng và khoảng giá, so sánh tối đa ba túi, đánh giá sau khi mua và xem lịch sử đơn trong tài khoản. Với đơn hoàn tất, khách có thể tra hạn bảo hành tại `/Warranty` bằng mã đơn và số điện thoại nhận hàng. Nhân viên quét QR trên phiếu đơn để mở chi tiết trong trang quản trị. Admin có sổ kho, phiếu nhập, cảnh báo tồn thấp và thống kê doanh thu. [Kiến trúc và luồng đặt hàng](Docs/ARCHITECTURE.md)

## Hệ thống xử lý thế nào?

Web dùng ASP.NET Core MVC .NET 8, EF Core và SQL Server. Controller nhận yêu cầu, service xử lý nghiệp vụ, EF Core đọc hoặc ghi dữ liệu. SignalR hỗ trợ chat và thông báo đơn. Email xác nhận được đưa vào hàng đợi sau khi tạo đơn. [Kiến trúc, ERD và sơ đồ đặt hàng](Docs/ARCHITECTURE.md)

Trang chủ giữ dữ liệu dùng chung trong `IMemoryCache`, mặc định 45 giây. SQL Server có index `(maCTC, guiLuc)` để tra lịch sử chat và `(maKH, maGiamGia, ngayDat)` để tra mã ưu đãi theo khách. Lịch ngày lễ dùng bộ nhớ đệm và bản lưu dự phòng. [Kết quả đo và log SQL](Docs/PERFORMANCE.md)

Khi mất Internet, giao diện chính vẫn dùng thư viện và font cục bộ (`/Admin/ScanOrder` cũng nạp `html5-qrcode@2.3.8` từ tệp cục bộ; nhập tay mã đơn vẫn hoạt động khi mất mạng). Server tự sinh VietQR. Bản đồ dùng dữ liệu đã lưu trong bộ nhớ khi có. Khách vẫn có thể nhập địa chỉ tay. Chatbot có thể gợi ý túi từ CSDL. Thư gửi qua SMTP cần kết nối tới máy chủ mail.

## Phạm vi và giới hạn

- **Thanh toán là mô phỏng, hoàn tiền thủ công:** COD dùng được để demo đặt hàng. Đối soát VietQR tự động cần webhook đã cấu hình (`Payments__WebhookSecret`, chưa tích hợp ngân hàng/cổng thanh toán thật). **Quản trị viên** cũng có thể xác nhận đã nhận tiền chuyển khoản thủ công (`ConfirmPayment`, chỉ vai trò Quản trị viên) sau khi kiểm tra thực tế; mọi trường hợp hoàn tiền đều xử lý thủ công ngoài hệ thống. Đơn chuyển khoản chưa báo mặc định được giữ hàng 30 phút, có thể đổi qua `Orders__BankTransferHoldMinutes`.
- **Theo dõi đơn và vận chuyển:** khách xem trạng thái đơn sau khi đăng nhập tại `/Orders/History` (`GET /OrderTracking` chuyển hướng về `/Orders/History`). Cửa hàng bàn giao vận chuyển cho đơn vị bên thứ ba, **không tích hợp API hãng vận chuyển** (chỉ ghi nhận trạng thái đơn). Đơn mới được miễn phí giao hàng (`phiVanChuyen = 0`); đơn cũ giữ phí đã lưu.
- **Bảo hành tính từ ngày đặt hàng:** hạn bảo hành bằng `ngayDat + StoreSettings.WarrantyMonths` (chưa có cột ngày giao thực tế nên giao hàng trễ có thể rút ngắn vài ngày bảo hành thực tế); tra cứu công khai tại `/Warranty` bằng mã đơn + SĐT (có chuẩn hóa `+84`/`84`, khoảng trắng và dấu phân tách).
- **Trạng thái triển khai sống (17/12/2026):** Đã triển khai live tại https://nhom11-tuixach.somee.com/ (Somee/IIS, MS SQL `do_an_LTW`, HTTP 200 OK, 27/27 ảnh tải thành công, SignalR hoạt động qua Server-Sent Events). Trang đăng nhập `/Account/Login` đo DevTools trên Somee đạt `Finish: 382 ms` (`DOMContentLoaded: 364 ms`). Gmail SMTP đã cấu hình và gửi thử thành công ngày 17/12/2026; đăng nhập Google đã cấu hình và xác minh hoạt động trên domain Somee.
- **Quét QR bằng camera tại `/Admin/ScanOrder`:** chưa thử trên thiết bị có camera thật (E2E mới kiểm tra nhập tay mã `DHxx`). Header `Permissions-Policy` cho phép `camera=(self)` tại route này; các trang khác đặt `camera=()`. Quy trình quét camera và tải ảnh QR vẫn cần kiểm chứng trên thiết bị thật.
- Tác giả gốc và giấy phép của mô hình túi 3D còn cần xác nhận. [Nguồn và công cụ hỗ trợ](Docs/CREDITS.md)
- Nhóm thử webhook bằng dữ liệu mô phỏng. Khi không có khóa AI, chatbot gợi ý từ dữ liệu sản phẩm của cửa hàng. Các giới hạn đã gặp khi thử biểu mẫu được ghi trong [biên bản demo](Docs/DEMO_RUN.md).

## Kiểm thử và Swagger

GitHub Actions chạy build, test và các luồng trình duyệt khi mở PR có thay đổi mã; PR chỉ sửa tài liệu được bỏ qua test nặng. Kết quả gần nhất trên commit `3a7e6aa` (17/12/2026): **1.523 ca xUnit** và **21 ca E2E**. Đối chiếu trên `main` hiện tại: **41 migration EF Core** (không tính `.Designer.cs` và `ModelSnapshot`); **26 thực thể (26 `DbSet`) + 1 bảng nối N-N `TuiXachDipTang` = 27 bảng vật lý** (182 cột); **21 lớp controller khách/API trong 19 tệp `.cs`** (18 tệp ở `Controllers/` + 1 tệp `Controllers/Api/ReadApiControllers.cs` chứa 3 lớp API); **14 lớp controller quản trị trong 14 tệp `.cs`** ở `Areas/Admin/Controllers/` (gồm `AdminBaseController` + 13 controller con); **74 tệp `.cs` tầng dịch vụ** (67 tệp trong `Services/` gồm `Services/Chatbot/` + 7 tệp trong `Areas/Admin/Services/`); **72 tệp `.cshtml`** (43 trong `Views/` + 29 trong `Areas/Admin/Views/`, tính cả layout, partial, `_ViewImports`/`_ViewStart`); **6 `IHostedService`** đăng ký `AddHostedService` trong `Program.cs`. Xem cách chạy lại, kết quả theo từng phiên bản và các ca kiểm tra trên web. [Kế hoạch kiểm thử](Docs/TESTPLAN.md) · [Quy trình kiểm thử](Docs/QUY_TRINH_KIEM_THU.md)

Mở `/swagger` khi chạy ở Development để xem API. [Tài liệu API](Docs/API.md)

![Swagger UI](Docs/img/swagger-ui.png)

## Ảnh minh chứng

![Danh mục trên Chrome ở 1280 px](Docs/minh-chung/catalog-1280.png)

| Minh chứng | Ảnh |
| --- | --- |
| Bố cục giao diện | [Danh mục mobile 390 px](Docs/minh-chung/catalog-390.png) · [Danh mục tablet 768 px](Docs/minh-chung/catalog-768.png) · [Form Admin tablet 768 px](Docs/minh-chung/admin-form-768.png) |
| Mua hàng và quản trị | [Checkout](Docs/minh-chung/checkout-demo.png) · [Dashboard Admin](Docs/minh-chung/dashboard-demo.png) |
| Kiểm tra biểu mẫu và phân quyền | [Lỗi ở trình duyệt](Docs/minh-chung/login-client.png) · [Lỗi do máy chủ trả về](Docs/minh-chung/login-server.png) · [Khách bị từ chối vào Admin](Docs/minh-chung/khach-bi-tu-choi-admin.png) |
| Đo hiệu năng trên Chrome của nhóm | [Catalog, Load 415 ms](Docs/minh-chung/network-catalog-chrome.png) · [Trang chủ, Load 720 ms](Docs/minh-chung/network-trang-chu-chrome.png) |
| Truy vấn và cache | [Network của lượt đo tự động](Docs/minh-chung/devtools-network-catalog.png) · [Bảng số đo và header cache](Docs/minh-chung/network-local.png) · [Log SQL phân trang Catalog](Docs/minh-chung/sql-catalog-local.png) |
| Kiểm thử và Git | [1.213 test đạt](Docs/minh-chung/dotnet-test-1213.png) · [Danh sách nhánh](Docs/minh-chung/git-branches.png) |
| Ảnh từ bản cũ | [Danh mục](Docs/minh-chung/danh-muc.png) · [Form đăng nhập](Docs/minh-chung/dang-nhap.png) · [Mốc 309 test](Docs/minh-chung/ket-qua-dotnet-test.png) |

## Tài liệu của nhóm

Nhóm có dùng AI để hỗ trợ viết mã, viết unit test và soạn tài liệu. [Công cụ đã dùng và ví dụ cụ thể](Docs/CREDITS.md#nhóm-dùng-ai-vào-việc-gì)

| Chủ đề | File |
| --- | --- |
| Cấu trúc hệ thống và dữ liệu | [Kiến trúc](Docs/ARCHITECTURE.md) · [Luồng dữ liệu](Docs/DFD.md) · [Từ điển dữ liệu](Docs/DATA_DICTIONARY.md) · [Đặc tả CSDL](Docs/Dac_Ta_Co_So_Du_Lieu_QL_TuiXach.md) |
| Giao diện, quyền và kết quả đo | [Giao diện](Docs/DESIGN_SYSTEM.md) · [Phân quyền](Docs/ROLE_MATRIX.md) · [Hiệu năng](Docs/PERFORMANCE.md) |
| Phân công và cách phối hợp | [Phân công](Docs/TASKS.md) · [Trao đổi nhóm](Docs/MEETING_NOTES.md) · [Đánh giá đồng đội](Docs/PEER_REVIEW.md) · [Quy trình Git](CONTRIBUTING.md) |
| Quyết định và nguồn | [Phần mở rộng và hạn chế](Docs/EXTENSION.md) · [Bài học kinh nghiệm](Docs/DECISIONS.md#bài-học-có-chứng-cứ) · [Nguồn mã và tài nguyên](Docs/CREDITS.md) |

Hướng dẫn khác của nhóm gồm [chạy E2E](Docs/TESTPLAN.md#5-e2e-trình-duyệt), [kiểm chứng dịch vụ ngoài](Docs/KIEM_CHUNG_DICH_VU.md), [triển khai Somee](Docs/DEPLOY.md#demo-nhanh-trên-somee) và [checklist nộp bài](Docs/CHECKLIST_NOP_BAI.md). [Biên bản chạy thử](Docs/DEMO_RUN.md) · [Lịch sử migration](Docs/MIGRATIONS_CHANGELOG.md)

## Cấu trúc thư mục

```text
DoAnLTW/
  DoAnLTW/             ứng dụng MVC
    Areas/Admin/        controller, view, service quản trị
    Controllers/        giao diện khách và JSON API
    Services/           nghiệp vụ, cache, tác vụ nền, chatbot
    Data/               DbContext và seed
    Models/             entity
    ViewModels/         dữ liệu cho view và form
    ViewComponents/     thành phần view dùng lại
    Views/              Razor views
    Middleware/         WebP negotiation
    Hubs/               SignalR
    Migrations/         EF Core migrations
    wwwroot/            CSS, JS, ảnh, model GLB
  DoAnLTW.Tests/        xUnit tests
Docs/                   tài liệu dự án
```

## Sơ đồ 14 nghiệp vụ chính

Sơ đồ cho thấy 14 nghiệp vụ chính của khách vãng lai, khách đăng nhập và khu quản trị.

```mermaid
flowchart LR
    Guest(["Khách vãng lai"]):::guest
    Customer(["Khách hàng"]):::customer
    Admin(["Quản trị viên / Nhân viên bán hàng"]):::admin

    Customer -- kế thừa --> Guest

    subgraph System ["Hệ thống Website Bán Túi Xách & Balo Thời Trang (QL_TuiXach)"]
        UC01(["UC01: Xem & Tìm kiếm sản phẩm"])
        UC02(["UC02: Xem chi tiết túi xách & Ảnh"])
        UC03(["UC03: Đăng ký tài khoản"])
        UC04(["UC04: Đăng nhập hệ thống"])
        
        UC05(["UC05: Quản lý thông tin cá nhân"])
        UC06(["UC06: Quản lý giỏ hàng"])
        UC07(["UC07: Đặt hàng & Thanh toán"])
        UC07_INC(["Kiểm tra tồn kho & Áp dụng khuyến mãi"]):::inc
        UC08(["UC08: Theo dõi & Hủy đơn hàng"])

        UC09(["UC09: Quản lý thương hiệu"])
        UC10(["UC10: Quản lý loại túi"])
        UC11(["UC11: Quản lý sản phẩm túi xách"])
        UC11_INC(["Quản lý thư viện hình ảnh túi"]):::inc
        UC12(["UC12: Quản lý khuyến mãi"])
        UC13(["UC13: Quản lý & Duyệt đơn hàng"])
        UC14(["UC14: Thống kê doanh thu & Tồn kho"])
    end

    Guest --- UC01
    Guest --- UC02
    Guest --- UC03
    Guest --- UC04

    Customer --- UC04
    Customer --- UC05
    Customer --- UC06
    Customer --- UC07
    UC07 -.->|<<include>>| UC07_INC
    Customer --- UC08

    Admin --- UC04
    Admin --- UC09
    Admin --- UC10
    Admin --- UC11
    UC11 -.->|<<include>>| UC11_INC
    Admin --- UC12
    Admin --- UC13
    Admin --- UC14

    classDef guest fill:#e0e7ff,stroke:#4f46e5,stroke-width:2px;
    classDef customer fill:#c7d2fe,stroke:#3730a3,stroke-width:2px;
    classDef admin fill:#fee2e2,stroke:#dc2626,stroke-width:2px;
    classDef inc fill:#f1f5f9,stroke:#64748b,stroke-dasharray: 5 5;
```

### Khách và nhân viên làm gì?

| Mã UC | Tên Use Case | Tác nhân chính | Quan hệ phụ thuộc | Mô tả nghiệp vụ |
| :---: | :--- | :--- | :---: | :--- |
| **UC01** | Xem & Tìm kiếm sản phẩm | Khách vãng lai, Khách hàng | - | Lọc theo thương hiệu, loại túi, mức giá và tìm kiếm theo từ khóa. |
| **UC02** | Xem chi tiết túi xách & Ảnh | Khách vãng lai, Khách hàng | - | Xem thông tin chi tiết, giá ưu đãi, tồn kho và thư viện ảnh nhiều góc độ. |
| **UC03** | Đăng ký tài khoản | Khách vãng lai | - | Tạo tài khoản thành viên mới để mua hàng và tích lũy lịch sử. |
| **UC04** | Đăng nhập hệ thống | Khách vãng lai, Khách hàng, Quản trị viên, Nhân viên | - | Xác thực danh tính bằng Cookie Authentication, phân quyền vai trò (`Quản trị viên`, `Nhân viên bán hàng`, `Khách hàng`; xem `Models/Roles.cs`). |
| **UC05** | Quản lý thông tin cá nhân | Khách hàng | - | Cập nhật họ tên, số điện thoại, địa chỉ nhận hàng và đổi mật khẩu. |
| **UC06** | Quản lý giỏ hàng | Khách hàng | - | Thêm túi vào giỏ, cập nhật số lượng (kiểm tra tồn kho), xóa từng món hoặc làm trống giỏ. |
| **UC07** | Đặt hàng & Thanh toán | Khách hàng | `<<include>>` Kiểm tra tồn kho & Áp dụng khuyến mãi | Chọn địa chỉ (kèm toạ độ bản đồ Leaflet), chọn phương thức (COD/Chuyển khoản), tính tiền tự động. |
| **UC08** | Theo dõi & Hủy đơn hàng | Khách hàng | - | Xem trạng thái xử lý đơn do cửa hàng cập nhật; được phép hủy đơn khi trạng thái là `Chờ duyệt`. |
| **UC09** | Quản lý thương hiệu | Quản trị viên, Nhân viên bán hàng | - | Thêm, sửa, xóa các thương hiệu đối tác (CHARLES & KEITH, Pedro, ELLY...). |
| **UC10** | Quản lý loại túi | Quản trị viên, Nhân viên bán hàng | - | Quản lý danh mục phân loại túi xách (Balo, Túi đeo chéo, Túi tote...). |
| **UC11** | Quản lý sản phẩm túi xách | Quản trị viên, Nhân viên bán hàng | `<<include>>` Quản lý thư viện hình ảnh túi | Thêm mới, cập nhật giá, tồn kho sản phẩm kèm bộ sưu tập ảnh chi tiết. |
| **UC12** | Quản lý khuyến mãi | Quản trị viên, Nhân viên bán hàng | - | Thiết lập các đợt giảm giá, phần trăm chiết khấu và thời gian áp dụng Flash Sale. |
| **UC13** | Quản lý & Duyệt đơn hàng | Quản trị viên, Nhân viên bán hàng | - | Xem danh sách đơn, duyệt đơn từ `Chờ duyệt` sang `Đang giao` hoặc `Hoàn tất` (đồng bộ Stepper). |
| **UC14** | Thống kê doanh thu & Tồn kho | Quản trị viên, Nhân viên bán hàng | - | Dashboard doanh thu 7/30/90 ngày, đơn hoàn tất, top bán chạy, cảnh báo tồn kho thấp và tải CSV doanh thu (`/Admin/Home`). |

## Xác nhận thông tin nhận hàng

Sau khi đặt hàng (cả COD lẫn chuyển khoản), khách được chuyển tới `/Orders/ConfirmInfo/{id}` để kiểm tra tên, số điện thoại và địa chỉ giao hàng, sửa nếu cần rồi bấm Xác nhận thông tin nhận hàng. Mốc xác nhận lưu ở cột `DonHang.XacNhanThongTinLuc` (NULL là chưa xác nhận). Nhân viên bán hàng và Quản trị viên chỉ chuyển đơn sang Đang giao hoặc Hoàn tất khi khách đã xác nhận; hủy đơn không bị chặn. Đơn chuyển khoản chưa thanh toán vẫn có liên kết Tiếp tục thanh toán trên trang xác nhận. Hạn chế đã biết: nếu khách không xác nhận thì đơn đứng yên ở Chờ duyệt; nhân viên liên hệ khách hoặc hủy đơn và hoàn tiền thủ công. Hệ thống không có hẹn giờ hay tự xác nhận, đây là lựa chọn có chủ đích.
