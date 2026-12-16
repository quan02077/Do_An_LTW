<<<<<<< HEAD
# BaSau Bags
=======
![CI](https://github.com/quan02077/Do_An_LTW/actions/workflows/ci.yml/badge.svg)

# ĐỒ ÁN LẬP TRÌNH WEB - SHOP TÚI XÁCH & BALO THỜI TRANG BASAU 👜
>>>>>>> c11141e2052227d650714fe0d5d6521c7edba6f7

Đồ án Lập trình Web mô phỏng cửa hàng túi xách và balo. Khách xem sản phẩm, đặt hàng và theo dõi đơn. Nhân viên quản lý hàng hóa, xử lý đơn và hỗ trợ khách. Quản trị viên có thêm quyền cấp vai trò và hạng VIP.

<<<<<<< HEAD
## Chạy đồ án
=======
Các mở rộng gồm cấu hình cửa hàng qua `StoreSettings`, đặt quà tặng, đối soát chuyển khoản bằng webhook và mua theo dịp. Miễn phí vận chuyển cho mọi đơn hàng.
>>>>>>> c11141e2052227d650714fe0d5d6521c7edba6f7

1. Cài .NET SDK 8 và SQL Server hoặc LocalDB. Nếu chạy test, cài thêm .NET SDK 10.
2. Đặt chuỗi kết nối qua biến môi trường `ConnectionStrings__DefaultConnection` hoặc user secrets. Khi chạy ở Development, ứng dụng áp dụng migration và nạp dữ liệu mẫu nếu cần.
3. Mở [run.bat](run.bat) hoặc chạy lệnh dưới đây từ thư mục gốc. Vào `http://localhost:5226` hoặc địa chỉ được in ở terminal.

```powershell
dotnet run --project DoAnLTW/DoAnLTW/DoAnLTW.csproj
```

<<<<<<< HEAD
Để thử trên điện thoại, mở [chay-lan.bat](chay-lan.bat) rồi vào địa chỉ IP mà script in ra. Máy tính và điện thoại cần cùng Wi-Fi. Cấu hình SMTP, chatbot và ảnh ngoài theo [.env.example](DoAnLTW/DoAnLTW/.env.example) trên máy phát triển.
=======
>>>>>>> c11141e2052227d650714fe0d5d6521c7edba6f7

| Tài khoản demo | Dùng để thử |
| --- | --- |
| `minhquan` / `123456` | Giỏ hàng, đặt hàng, theo dõi đơn và chat hỗ trợ. |
| `admin` / `123456` | Sản phẩm, danh mục, đơn hàng, thống kê và quản lý quyền. |

Hai tài khoản trên do bộ nạp dữ liệu mẫu tạo trên CSDL mới. Nhân viên bán hàng có quyền vận hành cửa hàng. Trang quản lý quyền dành cho quản trị viên. VIP là hạng của khách hàng. [Ma trận quyền](Docs/ROLE_MATRIX.md)

## Ba việc có thể demo

1. Đăng nhập bằng khách rồi mở khu Admin để xem cách ứng dụng từ chối truy cập.
2. Tìm một túi, thêm vào giỏ, đặt COD và mở lịch sử đơn.
3. Đăng nhập bằng Admin, thêm một loại túi và kiểm tra mục mới trên danh sách.

Khách cũng có thể lọc theo dịp tặng và khoảng giá, so sánh tối đa ba túi, đánh giá sau khi mua, gửi yêu cầu thiết kế hoặc thu cũ. Khi đơn hoàn tất, hệ thống cấp mã bảo hành theo từng sản phẩm. Admin có sổ kho, phiếu nhập, cảnh báo tồn thấp và thống kê doanh thu. [Kiến trúc và luồng đặt hàng](Docs/ARCHITECTURE.md)

## Hệ thống xử lý thế nào?

Web dùng ASP.NET Core MVC .NET 8, EF Core và SQL Server. Controller nhận yêu cầu, service xử lý nghiệp vụ, EF Core đọc hoặc ghi dữ liệu. SignalR hỗ trợ chat và thông báo đơn. Email xác nhận được đưa vào hàng đợi sau khi tạo đơn. [Kiến trúc, ERD và sơ đồ đặt hàng](Docs/ARCHITECTURE.md)

Trang chủ giữ dữ liệu dùng chung trong `IMemoryCache`, mặc định 45 giây. SQL Server có index `(maCTC, guiLuc)` để tra lịch sử chat, `(maKH, maGiamGia, ngayDat)` để tra mã ưu đãi theo khách và `NgayLeCache.Nam` để tra lịch theo năm. [Kết quả đo và log SQL](Docs/PERFORMANCE.md)

Khi mất Internet, giao diện vẫn dùng thư viện và font cục bộ. Server tự sinh VietQR. Bản đồ dùng dữ liệu đã lưu khi có và khách vẫn có thể nhập địa chỉ tay. Chatbot có thể gợi ý túi từ CSDL. Thư gửi qua SMTP cần kết nối tới máy chủ mail.

## Phạm vi và giới hạn

- COD dùng được để demo đặt hàng. Đối soát VietQR tự động cần webhook đã cấu hình. Nhân viên cũng có thể xác nhận chuyển khoản sau khi kiểm tra thực tế. Đơn chuyển khoản chưa báo mặc định được giữ hàng 30 phút, có thể đổi qua `Orders__BankTransferHoldMinutes`.
- Số đo hiệu năng hiện lấy trên localhost. Nhóm chưa xác minh tốc độ trên Somee.
- Tác giả gốc và giấy phép của mô hình túi 3D còn cần xác nhận. [Nguồn và công cụ hỗ trợ](Docs/CREDITS.md)

## Kiểm thử và Swagger

Ngày 13/12/2026, bản local `64aae8d` chạy bộ test với SQL Server và có **1.213 đạt, 0 lỗi, 0 bỏ qua**. Xem cách chạy lại, kết quả theo từng phiên bản và các ca kiểm tra trên web. [Kế hoạch kiểm thử](Docs/TESTPLAN.md)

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
| Cấu trúc hệ thống và dữ liệu | [Kiến trúc](Docs/ARCHITECTURE.md) · [Luồng dữ liệu](Docs/DFD.md) · [Từ điển dữ liệu](Docs/DATA_DICTIONARY.md) |
| Giao diện, quyền và kết quả đo | [Giao diện](Docs/DESIGN_SYSTEM.md) · [Phân quyền](Docs/ROLE_MATRIX.md) · [Hiệu năng](Docs/PERFORMANCE.md) |
| Phân công và cách phối hợp | [Phân công](Docs/TASKS.md) · [Trao đổi nhóm](Docs/MEETING_NOTES.md) · [Đánh giá đồng đội](Docs/PEER_REVIEW.md) · [Quy trình Git](CONTRIBUTING.md) |
| Quyết định và nguồn | [Bài học kinh nghiệm](Docs/DECISIONS.md#bài-học-có-chứng-cứ) · [Nguồn mã và tài nguyên](Docs/CREDITS.md) |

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
| **UC08** | Theo dõi & Hủy đơn hàng | Khách hàng | - | Xem tiến trình giao hàng qua thanh Shopee Stepper; được phép hủy đơn khi trạng thái là `Chờ duyệt`. |
| **UC09** | Quản lý thương hiệu | Quản trị viên, Nhân viên bán hàng | - | Thêm, sửa, xóa các thương hiệu đối tác (CHARLES & KEITH, Pedro, ELLY...). |
| **UC10** | Quản lý loại túi | Quản trị viên, Nhân viên bán hàng | - | Quản lý danh mục phân loại túi xách (Balo, Túi đeo chéo, Túi tote...). |
| **UC11** | Quản lý sản phẩm túi xách | Quản trị viên, Nhân viên bán hàng | `<<include>>` Quản lý thư viện hình ảnh túi | Thêm mới, cập nhật giá, tồn kho sản phẩm kèm bộ sưu tập ảnh chi tiết. |
| **UC12** | Quản lý khuyến mãi | Quản trị viên, Nhân viên bán hàng | - | Thiết lập các đợt giảm giá, phần trăm chiết khấu và thời gian áp dụng Flash Sale. |
| **UC13** | Quản lý & Duyệt đơn hàng | Quản trị viên, Nhân viên bán hàng | - | Xem danh sách đơn, duyệt đơn từ `Chờ duyệt` sang `Đang giao` hoặc `Hoàn tất` (đồng bộ Stepper). |
| **UC14** | Thống kê doanh thu & Tồn kho | Quản trị viên, Nhân viên bán hàng | - | Dashboard doanh thu 7/30/90 ngày, đơn hoàn tất, top bán chạy, cảnh báo tồn kho thấp và tải CSV doanh thu (`/Admin/Home`). |
<<<<<<< HEAD
=======

---

## 🛠️ Công Nghệ & Kỹ Thuật Nổi Bật

- **Nền tảng:** C# / .NET 8 (ASP.NET Core MVC).
- **ORM & CSDL:** Entity Framework Core 8 (Code-First với migration và seeder), SQL Server. Migration và seed tự chạy **chỉ ở môi trường Development**; ở Production phải tạo schema thủ công, xem [Docs/DEPLOY.md](Docs/DEPLOY.md).
- **Background Worker & Channels:** `System.Threading.Channels` kết hợp `IHostedService` (`OrderEmailQueue`) giúp gửi thư SMTP không làm chậm luồng thanh toán của khách.
- **Email Service:** MailKit & MimeKit, bảo mật thông tin bằng `.env` và mã hóa chống XSS/Phishing bằng `WebUtility.HtmlEncode`.
- **Giao tiếp Real-time:** SignalR WebSocket cho hỗ trợ chat khách - nhân viên (`SupportChatHub`) và cập nhật đơn hàng.
- **Bản đồ số & lưu đệm API:** Leaflet OpenStreetMap kết hợp proxy phía server (`/api/geo/tile`, `/api/geo/reverse`), tự sinh VietQR chuẩn EMVCo NAPAS 247 ở server (`/Orders/PaymentQr/{maDH}`), và `ApiCacheService` lưu đệm trong bộ nhớ có single-flight + stale-while-error.
- **Chạy ngoại tuyến (Offline-ready):** Toàn bộ thư viện giao diện (Bootstrap 5.3.3, Bootstrap Icons 1.11.3, SweetAlert2, Leaflet, SignalR, model-viewer) và phông chữ (Josefin Sans, Oswald, Inter) đã được đặt cục bộ trong `wwwroot/lib` và `wwwroot/font`.
- **Đồ họa 3D:** Google `<model-viewer>` hiển thị mô hình túi xoay 360° tương tác định dạng `.glb`.
- **Kiến trúc Code Clean:** Chuẩn hóa hằng số `AppConstants`, tách biệt mã JavaScript (`hot-marquee.js`, `flashsale-banner.js`) và CSS (`site.css`).

---

## 🚀 Hướng Dẫn Chạy Dự Án

### Cách 1: Chạy mạng LAN để test trên điện thoại thật (Khuyên dùng)
1. Kết nối máy tính và điện thoại vào **cùng một mạng Wi-Fi**.
2. Nhấp đúp chuột vào file **`chay-lan.bat`** ở thư mục gốc.
3. Script sẽ tự động tìm IP LAN thật (bỏ qua mạng ảo) và cổng trống.
4. Màn hình console sẽ in ra đường dẫn, ví dụ:  
   👉 **`http://192.168.1.15:5226`**
5. Lấy điện thoại mở trình duyệt gõ địa chỉ trên là bạn có thể test đầy đủ giao diện, đặt hàng và chat trực tiếp!

### Cách 2: Chạy thông thường trên máy tính
1. Nhấp đúp chuột vào file **`run.bat`** (hoặc mở solution trong Visual Studio 2022 và nhấn **F5**).
2. Trình duyệt sẽ tự động mở trang web tại địa chỉ:  
   👉 **`http://localhost:5226`**

## Mục tiêu và phạm vi

Đồ án xây dựng cửa hàng túi xách ASP.NET Core MVC có danh mục sản phẩm, tài khoản khách hàng, giỏ hàng, đặt đơn và khu vực quản trị. Sơ đồ 14 use case ở trên mô tả phạm vi nghiệp vụ; chi tiết triển khai và các giới hạn hiện tại được ghi trong tài liệu liên kết bên dưới.

## Kiến trúc và công nghệ

Trình duyệt gọi MVC controller hoặc JSON API/SignalR hub; controller gọi service, service dùng EF Core `DbContext_TuiXach` và SQL Server. Các tác vụ nền đồng bộ ngày lễ, ảnh banner, làm nóng trang chủ và gửi email đơn hàng. Xem [kiến trúc, ERD và luồng](Docs/ARCHITECTURE.md). Ứng dụng nhắm `.NET 8`; dự án xUnit nhắm `.NET 10`. Các thư viện chính từ csproj gồm EF Core 8, MailKit, Swashbuckle; giao diện có Bootstrap, Leaflet và model-viewer. Danh sách đầy đủ: [CREDITS.md](Docs/CREDITS.md).

| Thành phần | Công nghệ/thư viện | Vai trò |
| --- | --- | --- |
| Web | ASP.NET Core 8 MVC | Trang và controller |
| Dữ liệu | EF Core 8, SQL Server/LocalDB | Truy cập và lưu dữ liệu |
| Chat | SignalR | Tin nhắn thời gian thực |
| Bảo vệ truy cập | Cookie authentication, ASP.NET Core rate limiter | Đăng nhập và giới hạn yêu cầu |
| Thanh toán | VietQR | Mã QR chuyển khoản |
| Email | MailKit, hàng đợi SMTP | Gửi email đơn hàng trong nền |
| API | REST API v1 chỉ đọc | Cung cấp dữ liệu JSON |
| Giao diện | Bootstrap, Bootstrap Icons, Leaflet, model-viewer | Bố cục, biểu tượng, bản đồ và xem mô hình |
| Kiểm thử | xUnit, Playwright E2E | Kiểm thử ứng dụng và trình duyệt |
| CI | GitHub Actions | Chạy kiểm tra tự động |

## Chuẩn bị môi trường và chạy

Cần .NET SDK 8 cho ứng dụng, .NET SDK 10 khi chạy test, SQL Server hoặc LocalDB và một `DefaultConnection` trỏ tới CSDL riêng của máy. Cấu hình chuỗi kết nối qua user secrets, biến môi trường `ConnectionStrings__DefaultConnection` hoặc appsettings local không commit. Nếu dùng chatbot/ảnh từ dịch vụ ngoài, xem `DoAnLTW/DoAnLTW/.env.example` và thiết lập khóa ở môi trường cục bộ; không lưu khóa vào repo. Trong Development, `DbInitializer` áp migration và seed dữ liệu khi DB kết nối được. **Ở Production không có bước này** (`Program.cs` chỉ gọi `DbInitializer` khi `IsDevelopment()`): cần chạy script migration thủ công và tự tạo tài khoản quản trị; hướng dẫn từng bước ở [Docs/DEPLOY.md](Docs/DEPLOY.md).

- `run.bat`: chạy bản local trên máy; có thể mở `DoAnLTW/DoAnLTW.sln` trong Visual Studio.
- `chay-lan.bat`/`chay-lan.ps1`: khởi chạy cho thiết bị cùng LAN; đọc địa chỉ IP/cổng do script in ra. Máy và điện thoại cần cùng mạng, firewall phải cho phép kết nối.
- CLI: `dotnet run --project DoAnLTW/DoAnLTW/DoAnLTW.csproj`.
- Giữ hàng cho đơn chuyển khoản chưa báo: mặc định 30 phút rồi đơn tự hủy và hoàn kho. Đổi bằng biến môi trường `Orders__BankTransferHoldMinutes` (số phút; `0` tắt tự hủy), không cần sửa `appsettings.json`.

### Chạy ngoại tuyến (Offline)

Ứng dụng vẫn chạy bình thường khi không có kết nối Internet sau khi CSDL đã được khởi tạo:
- **Giao diện, biểu tượng, phông chữ, mô hình 3D:** toàn bộ nạp từ tệp cục bộ (`wwwroot/lib/`, `wwwroot/font/`), 0 request ra CDN ngoài.
- **Thanh toán VietQR:** ảnh PNG mã QR chuẩn EMVCo NAPAS 247 được sinh trực tiếp ở server (`/Orders/PaymentQr/{maDH}`) và lưu trong bộ nhớ, không phụ thuộc `img.vietqr.io`.
- **Ngày lễ & banner khuyến mãi:** đọc ngày lễ từ bộ nhớ hoặc snapshot `Data/Fallback/ngay-le-2026-2030.json`; 29 ảnh seed vẫn ở `BannerAnhCache`.
- **Bản đồ & địa chỉ Checkout:** ô bản đồ và địa chỉ đã truy cập trong phiên chạy được phục vụ từ bộ nhớ (bản stale tối đa 7 ngày sau TTL); ô chưa lưu trả `204` và form luôn cho nhập địa chỉ thủ công.
- **Chatbot tư vấn:** câu tư vấn theo tiêu chí đã lưu trong bộ nhớ vẫn trả lời bình thường; các yêu cầu khác dùng gợi ý trực tiếp từ CSDL.

Demo ngoại tuyến: đặt `ExternalApis__OfflineMode=true` trong môi trường trước khi chạy ứng dụng. Nominatim, OSM tile, Tallyfy, Pixabay và LLM không gọi mạng; ngày lễ đọc snapshot và VietQR vẫn được tạo tại server. `ExternalApis__TimeoutSeconds` mặc định là 3 giây cho HTTP Nominatim, OSM, Tallyfy và Pixabay; timeout riêng của LLM được giữ nguyên. Cache trong bộ nhớ mất khi khởi động lại.
- **Email SMTP:** xếp hàng bất đồng bộ qua `OrderEmailQueue`, không chặn đặt hàng khi ngoại tuyến.

## Vai trò và tài khoản demo

Khách vãng lai xem sản phẩm; khách đăng nhập quản lý giỏ/đơn và chat; vai trò BackOffice gồm `Quản trị viên` (Admin) và `Nhân viên bán hàng`; `Khách hàng` là vai trò riêng, còn VIP là `KhachHang.isVip = true` của khách hàng, không phải vai trò đăng nhập riêng. Khu vực quản trị (`Areas/Admin`) yêu cầu `Quản trị viên` hoặc `Nhân viên bán hàng`; riêng quản lý quyền (`/Admin/RoleManagement`) chỉ dành cho Quản trị viên. Vai trò cũ `Người bán` (`Roles.LegacySeller`) chỉ còn là hằng số tương thích cho dữ liệu cũ (migration `SplitBackOfficeRoles` đã chuyển các tài khoản này sang vai trò mới). Xem [ma trận quyền](Docs/ROLE_MATRIX.md). `DbInitializer.cs` seed tài khoản `admin`, `minhquan`, `ngocanh`, `thanhhoa`, `quanghuy`, `thimai` khi CSDL chưa có sản phẩm; mật khẩu demo xem ngay trong file seed, không dùng tài khoản này ở môi trường công khai.

| Vai trò | Tên đăng nhập demo | Chức năng nên thử | Cách vào |
| --- | --- | --- | --- |
| Khách vãng lai | Không cần tài khoản | Xem sản phẩm `/Catalog`; đăng ký `/Account/Register`; xem trang chủ `/` | Mở trực tiếp trang web |
| Khách hàng | `minhquan` | Giỏ hàng `/Cart`; đơn hàng của tôi `/Orders/History`; chat với cửa hàng | Đăng nhập hoặc chọn khách hàng tại `/demo` |
| Quản trị viên | `admin` | Dashboard `/Admin`; đơn hàng `/Admin/AdminOrder`; quyền `/Admin/RoleManagement`; tồn kho `/Admin/Inventory` | Đăng nhập hoặc cho phép tài khoản admin tại `/demo` |

Mật khẩu demo xem hằng `DbInitializer.DemoPassword` hoặc dùng trang `/demo` để vào không cần mật khẩu. `/demo` mặc định tắt; chỉ trong Development, bật bằng `Demo__QuickLogin__Enabled=true`. Muốn vào vai admin, đặt thêm `Demo__QuickLogin__Accounts__1=admin`. Xem [hướng dẫn demo](Docs/GRADING_DEMO.md).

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

Các thư mục HTML tĩnh giai đoạn đầu đã được dọn khỏi cây hiện tại; mã cũ còn trong lịch sử Git trước thay đổi này.

## Luồng tính năng

1. Khách xem danh mục, đăng ký hoặc đăng nhập qua `AccountController`; cookie xác thực được dùng cho giỏ hàng, đơn và chat.
2. Khách thêm sản phẩm vào giỏ, checkout COD hoặc chuyển khoản, xem trạng thái đơn sau khi đăng nhập tại `/Orders/History`. Với VietQR, có hai đường xác nhận: admin xác nhận thủ công, hoặc `POST /api/payments/webhook` (ký HMAC-SHA256 bằng `Payments__WebhookSecret`) tự đánh dấu đã thanh toán khi số tiền khớp đơn; giao dịch lệch tiền, trùng, đơn đã hủy hoặc đơn COD được ghi vào `/Admin/BankTransactions` để xử lý tay. Repo không có tích hợp với ngân hàng hay cổng thanh toán thật; webhook được thử bằng `scripts/simulate-webhook.ps1`.
3. Admin quản lý sản phẩm, loại túi, thương hiệu, đơn và khuyến mãi. Banner trang chủ lấy dữ liệu khuyến mãi/ngày lễ và ảnh cache; tác vụ nền có thể đồng bộ ngày lễ và ảnh.
4. Khách và nhân viên chat hỗ trợ qua SignalR, lịch sử lưu trong DB. Chatbot đọc dữ liệu thật để trả lời đơn hàng, khuyến mãi, thanh toán, bảo hành và chỉ dẫn khách thao tác trên trang có sẵn; bot chỉ đọc, không thay đổi đơn hoặc giỏ. Tư vấn túi dùng AI với cơ chế dự phòng từ CSDL.
5. **Đánh giá và nhận xét:** khách chỉ gửi, sửa hoặc xóa đánh giá (1–5 sao, tối đa 1000 ký tự, mỗi sản phẩm một đánh giá) khi đã có đơn **Hoàn tất** chứa sản phẩm đó; trang chi tiết hiển thị điểm trung bình và phân bố sao. Admin/Nhân viên xóa đánh giá tại `/Admin/Review`.
6. **Yêu thích:** khách đăng nhập bật/tắt tim ở sản phẩm và xem lại tại `/Wishlist`; dữ liệu luôn lọc theo khách của phiên.
7. **Dashboard thống kê và CSV:** `/Admin/Home` cho Admin/Nhân viên xem doanh thu (đơn hoàn tất và đã xác nhận thanh toán), top bán chạy, tồn kho thấp theo 7/30/90 ngày và tải CSV doanh thu (ô bắt đầu bằng ký tự công thức được thêm dấu nháy đơn để tránh CSV injection).
8. **Phân trang:** Catalog 12 sản phẩm/trang, danh sách đơn và sản phẩm Admin 15 dòng/trang, đánh giá Admin 20 dòng/trang; số trang ngoài khoảng được kẹp về trang hợp lệ, bộ lọc được giữ khi chuyển trang. Số đo ở [PERFORMANCE.md](Docs/PERFORMANCE.md).
9. **Chatbot nghiệp vụ:** khách đăng nhập hỏi tra đơn của mình (mã đơn khác tài khoản bị từ chối), khuyến mãi, mã giảm giá, VIP, thanh toán, phí ship, bảo hành, giỏ hàng; bot chỉ đọc và trả mẫu câu cố định kèm liên kết. Có nút chuyển nhân viên kèm ngữ cảnh (tối đa sáu lượt, giới hạn 3 lần/10 phút). Câu ngoài phạm vi (viết code, tiêm lệnh, chủ đề không liên quan) bị chặn bằng `ChatScopeGuard`; LLM chỉ nhận tiêu chí sản phẩm do code sinh, không nhận văn bản tự do. Chi tiết: [ARCHITECTURE.md](Docs/ARCHITECTURE.md), [API.md](Docs/API.md).
10. **Header bảo mật:** mọi phản hồi có `X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy`, `Permissions-Policy`; chưa cấu hình Content-Security-Policy.

### Triển khai sau reverse proxy

Muốn rate limit theo IP khách thật, đặt `ForwardedHeaders:Enabled=true` và liệt kê IP proxy ở `ForwardedHeaders:KnownProxies` (mặc định tắt; chỉ tin `X-Forwarded-For`, muốn tin cả `X-Forwarded-Proto` phải đặt thêm `ForwardedHeaders:TrustProto=true`). Chi tiết: `Docs/ARCHITECTURE.md`, mục "Triển khai sau reverse proxy".

## Phạm vi & hạn chế đã biết (Out of scope / Known issues)

Mục này chỉ ghi điều có bằng chứng trong repo; điều chưa ai chạy thật được ghi rõ là **chưa kiểm chứng**.

### Số liệu (đếm từ repo ngày 14/12/2026)

| Mục | Số |
|---|---|
| Migration EF Core (không tính `Designer`/`Snapshot`) | 34 |
| `DbSet` trong `DbContext_TuiXach` (bảng) | 26 |
| Controller khách / JSON API (`Controllers/`) | 21 |
| Controller khu quản trị (`Areas/Admin/Controllers`, gồm `AdminBaseController`) | 15 |
| Test xUnit (`dotnet test DoAnLTW/DoAnLTW.sln`, có `BASAU_TEST_SQLSERVER_MASTER` trỏ LocalDB) | **1276 đạt** (đếm ngày 14/12/2026 sau PR #89) |

Không đặt `BASAU_TEST_SQLSERVER_MASTER` thì các ca đua cần SQL Server thật bị bỏ qua. Kịch bản thiết bị thật và SMTP cần nhóm ghi kết quả thủ công trong [TESTPLAN.md](Docs/TESTPLAN.md).

### Chưa kiểm chứng trên hệ thống sống

- **Triển khai thật:** chưa deploy lên Somee/IIS hoặc Azure; chưa có số đo hiệu năng trên host (mọi số đo ở môi trường local, xem [PERFORMANCE.md](Docs/PERFORMANCE.md)). Hướng dẫn [Somee/IIS](Docs/DEPLOY.md) và [Azure](Docs/DEPLOY_AZURE.md) viết từ mã, chưa chạy thử trên host.
- **Chatbot LLM (Groq, dự phòng OpenRouter):** chưa cấu hình khóa nào khi chạy thử; biên bản [DEMO_RUN.md](Docs/DEMO_RUN.md) chỉ thấy đường dự phòng "gợi ý từ CSDL". Chất lượng câu trả lời AI chưa kiểm chứng.
- **Bản đồ OSM/Nominatim:** proxy và cache có test, nhưng chưa có biên bản dùng bản đồ thật qua Internet.
- **Email thật:** `EmailSettings:AppPassword` để trống trong repo; chưa gửi được thư thật nào ([TESTPLAN.md](Docs/TESTPLAN.md): "email thật không gửi được").
- **SignalR nhiều client:** hub chỉ kiểm bằng đọc mã và test; chưa gửi tin bằng client SignalR thật, chưa thử nhiều người cùng lúc.
- **Đồng bộ ngày lễ (Tallyfy) và ảnh banner (Pixabay):** phụ thuộc dịch vụ ngoài, có dữ liệu seed dự phòng; chưa kiểm chứng khi dịch vụ thật thay đổi.

### Thanh toán là mô phỏng

Không có cổng thanh toán hay API ngân hàng thật. COD do admin chuyển trạng thái; chuyển khoản dùng mã VietQR sinh ở server, xác nhận thủ công hoặc qua webhook HMAC tự gọi (xem "Luồng tính năng"). Số tài khoản, tên người nhận (`BankTransfer`) và email gửi trong `appsettings.json` là giá trị giả; khi triển khai thật phải ghi đè bằng các biến môi trường `BankTransfer__AccountNo`, `BankTransfer__AccountName`, `EmailSettings__SenderEmail` (xem [DEPLOY.md](Docs/DEPLOY.md)).

### Bảo mật và dữ liệu demo

- Tài khoản demo do `DbInitializer` seed (`admin`, `minhquan`, ...) dùng **mật khẩu demo-only**, ghi thẳng trong mã nguồn. Không dùng ở môi trường công khai; đổi hoặc xóa sau khi seed.
- Chưa cấu hình Content-Security-Policy.
- Nguồn và giấy phép của `wwwroot/models/model.glb` chưa xác minh ([CREDITS.md](Docs/CREDITS.md)); cần kiểm tra trước khi phân phối ngoài phạm vi đồ án.

### Lỗi/hạn chế giao diện còn lại

Từ [TESTPLAN.md](Docs/TESTPLAN.md) và [DEMO_RUN.md](Docs/DEMO_RUN.md) (mức Thấp nếu không ghi khác):

- `form-guard.js` khóa nút gửi form và **tự mở khóa sau 8 giây**; với tải ảnh lên chậm hơn 8 giây, khách vẫn có thể bấm gửi lần hai (gửi trùng). Chỉ checkout có khóa đặt hàng riêng ở phía server.
- `aria-invalid`/`aria-describedby` không tự gắn khi form lỗi (cần script trợ năng riêng).
- Thân yêu cầu quá lớn vượt giới hạn mặc định của Kestrel/IIS thì nhận **400**, không phải 413 (chưa xác định chính xác nguyên nhân/ngưỡng; webhook riêng trả 413 khi thân >64KB).
- Gửi form đăng ký quá 10 lần/10 phút/IP nhận 429 với JSON thô, không phải trang thân thiện.
- Trang Lịch sử tồn kho: mã phiếu dài ở cột "Tham chiếu" đè lên cột "Lúc" ở 1280 px.
- Khi chưa có khóa AI, chatbot báo trợ lý "đang bận" và chỉ trả gợi ý nhanh.
- Thông báo console của SignalR bằng tiếng Anh.
- Chưa đo thời gian từng trang bằng cùng phương pháp, chưa kiểm toán tương phản/kích thước vùng bấm bằng công cụ.

### Ngoài phạm vi

Không có: cổng thanh toán thật, tích hợp đơn vị vận chuyển, ứng dụng di động, đa ngôn ngữ (chỉ tiếng Việt), kiểm thử tải.

Tài liệu API tương tác mở tại `/swagger` trong Development; xem [API.md](Docs/API.md) để bật bằng cấu hình khi cần.

![Swagger UI](Docs/img/swagger-ui.png)

## Ảnh chụp màn hình

Hiện repo đã có `Docs/img/swagger-ui.png` (ảnh Swagger UI, đã liên kết ở trên và trong [Docs/API.md](Docs/API.md)). **Nhóm bổ sung các ảnh còn lại:** tự chụp trang chủ, danh mục, chi tiết sản phẩm (đánh giá), checkout, chatbot, dashboard Admin và DevTools Network, lưu vào `Docs/img/` rồi thêm liên kết ảnh thật tại đây. Không dùng ảnh minh họa giả.

<!-- Chỗ giữ cho ảnh: nhóm bổ sung ảnh thật khi có. -->

## Tài liệu

- Chấm điểm và thuyết trình: [lối chấm thử 5–8 phút](Docs/GRADING_DEMO.md), [kịch bản thuyết trình](Docs/KICH_BAN_THUYET_TRINH.md), [minh bạch dùng AI](Docs/AI_USAGE.md)
- [Hướng dẫn triển khai Somee/IIS](Docs/DEPLOY.md), [hướng dẫn triển khai Azure](Docs/DEPLOY_AZURE.md), [biên bản chạy thử](Docs/DEMO_RUN.md), [từ điển dữ liệu](Docs/DATA_DICTIONARY.md), [DFD](Docs/DFD.md), [lịch sử migration](Docs/MIGRATIONS_CHANGELOG.md), [ma trận kiểm tra dữ liệu vào](Docs/VALIDATION_MATRIX.md)
- [Kiến trúc](Docs/ARCHITECTURE.md), [API](Docs/API.md), [hiệu năng](Docs/PERFORMANCE.md), [hệ thống giao diện](Docs/DESIGN_SYSTEM.md), [kế hoạch test](Docs/TESTPLAN.md), [ma trận quyền](Docs/ROLE_MATRIX.md)
- [Phân công](Docs/TASKS.md), [ghi chú họp](Docs/MEETING_NOTES.md), [đánh giá đồng đẳng](Docs/PEER_REVIEW.md), [quyết định](Docs/DECISIONS.md), [đóng góp](Docs/CREDITS.md), [hướng dẫn cộng tác](CONTRIBUTING.md)
- [Checklist nộp bài](Docs/CHECKLIST_NOP_BAI.md), [ứng viên bài học kinh nghiệm để nhóm xác nhận](Docs/BAI_HOC_KINH_NGHIEM.md)

# Sổ tồn kho

Khu vực quản trị có lịch sử biến động tồn, phiếu nhập nhiều dòng, xuất CSV và cảnh báo tồn thấp có thể cấu hình. Dữ liệu cũ được ghi số dư đầu kỳ khi áp dụng migration `AddStockLedgerAndReceipts`.
# Bảo hành điện tử

Khách tra cứu bảo hành tại `/Warranty` bằng mã đơn và số điện thoại nhận hàng (chỉ hiển thị tên túi, số lượng, ngày đặt, hạn bảo hành và thời gian còn lại cho đơn Hoàn tất), hoặc xem bảo hành của đơn mình tại `/Warranty/MyOrder/{id}` sau khi đăng nhập.

Browser E2E: see [Docs/TESTPLAN.md](Docs/TESTPLAN.md#e2e-trình-duyệt) for Chromium, LocalDB and `BASAU_E2E=1` setup.

# [Kết quả kiểm chứng dịch vụ ngoài và thời gian thực](Docs/KIEM_CHUNG_DICH_VU.md)


### StoreSettings

Store details, gift wrap fee, low-stock threshold, warranty duration, and announcement are read from the `StoreSettings` section in `appsettings.json`. VietQR bank account settings remain in `BankTransfer` (`BankTransfer__BankId`, `BankTransfer__AccountNo`, `BankTransfer__AccountName`). Repository values are public placeholders; override them through environment variables and restart the application after changes. Admin settings and shipping-fee pages have been removed. Shipping is free for all new orders (`phiVanChuyen = 0`, no minimum threshold); existing orders retain their stored fee. Before applying the migration that drops the three old tables, copy any DB-edited settings to configuration or environment variables.

Warranty now uses order code and recipient phone at `/Warranty`; signed-in customers can view their own orders. The order slip and customer order card show a server-generated QR linking to `/Warranty?maDon=DH…`; the phone number is still required. BackOffice can scan a QR, upload its image, or enter the code at `/Admin/ScanOrder` to open the admin order detail. Expiry is order date plus `StoreSettings.WarrantyMonths` and shows remaining/expired duration for completed orders. The model has 26 DbSets after `MergeBagSpecsIntoProduct` and `DropAddressBook`.

Vận chuyển bàn giao cho đơn vị bên thứ ba (ví dụ VNPost, Viettel Post); hệ thống chỉ ghi nhận trạng thái đơn, KHÔNG tích hợp API của hãng vận chuyển. Trang theo dõi đơn công khai (`/OrderTracking`) đã gỡ (GET `/OrderTracking` chuyển hướng tới `/Orders/History`) để khách xem lại đơn sau khi đăng nhập. Tra cứu bảo hành công khai tại `/Warranty` giữ nguyên bằng mã đơn + SĐT vì chỉ hiện tên túi, số lượng, hạn và thời gian còn lại.
>>>>>>> c11141e2052227d650714fe0d5d6521c7edba6f7
