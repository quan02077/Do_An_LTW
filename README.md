# BaSau Bags

Đồ án Lập trình Web mô phỏng cửa hàng túi xách và balo. Khách xem sản phẩm, đặt hàng và theo dõi đơn. Nhân viên quản lý hàng hóa, xử lý đơn và hỗ trợ khách. Quản trị viên có thêm quyền cấp vai trò và hạng VIP.

## Chạy đồ án

1. Cài .NET SDK 8 và SQL Server hoặc LocalDB. Nếu chạy test, cài thêm .NET SDK 10.
2. Đặt chuỗi kết nối qua biến môi trường `ConnectionStrings__DefaultConnection` hoặc user secrets. Khi chạy ở Development, ứng dụng áp dụng migration và nạp dữ liệu mẫu nếu cần.
3. Mở [run.bat](run.bat) hoặc chạy lệnh dưới đây từ thư mục gốc. Vào `http://localhost:5226` hoặc địa chỉ được in ở terminal.

```powershell
dotnet run --project DoAnLTW/DoAnLTW/DoAnLTW.csproj
```

Để thử trên điện thoại, mở [chay-lan.bat](chay-lan.bat) rồi vào địa chỉ IP mà script in ra. Máy tính và điện thoại cần cùng Wi-Fi. Cấu hình SMTP, chatbot và ảnh ngoài theo [.env.example](DoAnLTW/DoAnLTW/.env.example) trên máy phát triển.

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
