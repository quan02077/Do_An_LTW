# Lối chấm thử nhanh (5–8 phút)

## Đăng nhập nhanh qua `/demo`

Trên máy và cơ sở dữ liệu demo, đặt `Demo__QuickLogin__Enabled=true` trước khi khởi động ứng dụng. Mặc định `/demo` chỉ hiện vai Khách hàng (`minhquan`). Để chấm vai Quản trị viên trên DB demo, đặt thêm `Demo__QuickLogin__Accounts__1=admin` một cách tường minh. Tính năng chỉ chạy ở môi trường `Development`; ngoài Development cần thêm `Demo__QuickLogin__AllowOutsideDevelopment=true` và trang sẽ hiện cảnh báo đỏ. Mặc định tính năng tắt và `/demo` trả 404.

1. Mở `/demo`, bấm **Vào với vai Khách hàng** để xem cửa hàng và tạo đơn mẫu.
2. Sau khi đã cấu hình tường minh tên `admin`, mở lại `/demo`, bấm **Vào với vai Quản trị viên** để xem dashboard và xử lý đơn.
3. Dùng **Đổi vai** hoặc **Đăng xuất** trên trang để chuyển phiên. Sau khi chấm, bỏ biến môi trường bật tính năng.

Chỉ các tên trong `Demo:QuickLogin:Accounts` và có sẵn trong CSDL được phép đăng nhập nhanh; mặc định chỉ có `minhquan`. Không đưa `admin` vào allowlist trên site công khai.

Dành cho giảng viên chấm thử BaSau. Mỗi bước nêu URL và kết quả mong đợi. Nhãn đối chiếu:

- **[DEMO #n]**: bước đó đã được nhóm chạy thật và ghi PASS ở bước n của [DEMO_RUN.md](DEMO_RUN.md).
- **[CHƯA CHẠY LIỀN MẠCH]**: từng phần đã chạy riêng, nhưng chưa có lần chạy nào nối tất cả trong một đơn duy nhất như dưới đây. Nhóm nên chạy thử một lượt trước giờ chấm.
- **[CHƯA KIỂM CHỨNG SỐNG]**: chỉ có test hoặc mô tả trong mã, chưa thấy qua giao diện.

Biên bản DEMO_RUN chạy trên LocalDB riêng ở `http://localhost:5810`; tài liệu này dùng cổng mặc định của `run.bat` (`http://localhost:5226`).

## 1. Chuẩn bị (khoảng 3 phút, làm trước khi chấm)

1. Cần .NET 8 SDK để chạy ứng dụng (`net8.0`); riêng chạy `dotnet test` cần thêm SDK/runtime .NET 10 vì dự án test nhắm `net10.0` (theo README và các `csproj`). Cần SQL Server hoặc LocalDB, `DefaultConnection` trỏ tới một CSDL **trống riêng** (xem mục "Chuẩn bị môi trường" trong [README](../README.md)). Không dùng CSDL đang có dữ liệu thật.
2. Chạy `run.bat` ở thư mục gốc (hoặc F5 trong Visual Studio). Ở môi trường Development, `DbInitializer` tự áp migration và seed dữ liệu mẫu, nên lần đầu có thể chậm hơn (chưa đo thời gian cụ thể). Mở `http://localhost:5226`.
3. **Tài khoản demo:** tên đăng nhập `admin` (quản trị) và `minhquan` (khách hàng) do `DbInitializer.cs` seed; mật khẩu xem trong chính file đó (tài liệu này không chép mật khẩu). Có thể thay bằng tự đăng ký một khách mới ở `/Account/Register` [DEMO #08]. Không chụp màn hình trang đăng nhập khi nộp báo cáo vì trang này hiển thị mật khẩu mẫu.
4. Mở **hai cửa sổ trình duyệt độc lập** (một thường, một ẩn danh hoặc profile khác): một cho khách, một cho admin, để hai phiên không đè nhau [DEMO #20].
5. Chuẩn bị trước một **mã giảm giá**: seed không có sẵn mã nhập tay. Đăng nhập admin, vào `/Admin/Promotion`, tạo khuyến mãi toàn đơn với mã `DEMO10`, giảm 10% [DEMO #27]. Kiểm tra ngày bắt đầu/kết thúc bao trùm hôm nay (dữ liệu seed dùng ngày cố định).

## 2. Một đơn hàng xuyên suốt (khoảng 5 phút)

Dùng cửa sổ **khách** (đã đăng nhập, ví dụ `minhquan`) cho bước 1–7, cửa sổ **admin** cho bước 8–10. Toàn bộ chuỗi là **[CHƯA CHẠY LIỀN MẠCH]**; từng bước có đối chiếu riêng.

| # | Việc làm | URL | Kết quả mong đợi | Đối chiếu |
|---|---|---|---|---|
| 1 | Tìm túi: gõ vài chữ vào ô tìm kiếm, sau đó lọc giá và sắp xếp | `/` rồi `/Catalog` | Ô tìm kiếm hiện gợi ý; danh mục lọc theo khoảng giá, sắp xếp được, 12 sản phẩm/trang | [DEMO #03, #04] |
| 2 | So sánh 2–3 túi: ở danh mục/chi tiết bấm thêm vào so sánh | `/Catalog/Compare` | Bảng so sánh tối đa 3 túi, có ảnh và thông số | [DEMO #06] |
| 3 | Mở chi tiết một túi | `/Catalog/Detail/{id}` | Ảnh, thông số, đánh giá, sản phẩm liên quan; túi từ 3.000.000 đ trở lên có máy tính trả góp tham khảo (dữ liệu seed có mẫu 3,5 triệu) | [DEMO #05] |
| 4 | Thêm vào giỏ, đổi số lượng | `/Cart` | Giỏ cập nhật số lượng và tổng; xóa một dòng được | [DEMO #10] |
| 5 | Thanh toán: kiểm tra/sửa địa chỉ điền sẵn từ hồ sơ (xóa trống để thấy validate), nhập mã `DEMO10` | `/Orders/Checkout` | Địa chỉ trống/sai bị báo lỗi tại ô; mã sai báo lỗi; mã đúng làm tổng giảm. Chỉ trang checkout cho thấy tổng sau giảm, hãy chỉ rõ dòng này | [DEMO #12, #13] |
| 6 | Chọn **COD** (phí vận chuyển hiển thị Miễn phí), xác nhận hộp thoại | `/Orders/Checkout` | Tạo đơn trạng thái "Chờ duyệt" (DEMO_RUN ghi DH05 trên màn hình 390 px) | [DEMO #14, #34] |
| 7 | Xem đơn của mình | `/Orders/History` (`GET /OrderTracking` chuyển hướng về `/Orders/History`) | Đơn hiện trong lịch sử sau khi đăng nhập; tra cứu công khai chỉ còn cho bảo hành tại `/Warranty` (tên túi, số lượng, hạn, thời gian còn lại) | [DEMO #15] (phần tra cứu đơn công khai trong ảnh cũ mang tính lịch sử) |
| 8 | **Admin** mở đơn vừa tạo | `/Admin/AdminOrder` | Thấy đơn "Chờ duyệt" cùng người nhận và tổng tiền | [DEMO #14, #21] |
| 9 | Admin chuyển `Chờ duyệt → Đang giao → Hoàn tất` | `/Admin/AdminOrder` | Mỗi lần UI báo thành công khi DEMO_RUN chạy; khi Hoàn tất, COD thành "Đã thanh toán"; đơn bị khóa sau Hoàn tất | [DEMO #21] |
| 10 | Quay lại cửa sổ khách, tải lại lịch sử | `/Orders/History` | Timeline 3 bước xanh, "Hoàn tất", "Đã thanh toán" | [DEMO #22] (đã kiểm với một đơn khác của tài khoản khác) |
| 11 | Admin xem doanh thu, xuất CSV | `/Admin` | Dashboard có biểu đồ doanh thu; nút Tải CSV tải `doanh-thu.csv`. Mở file đối chiếu số trước khi khẳng định khớp | [DEMO #29]; khớp số liệu **[CHƯA KIỂM CHỨNG SỐNG]** |

Ghi chú trung thực cho luồng này:

- DEMO_RUN có ví dụ đặt hàng dạng **quà tặng** (người nhận riêng, lời nhắn, gói quà); luồng ở trên là đơn thường để ngắn gọn. Quà tặng chỉ nên nói khi thật sự trình diễn.
- Chuyển khoản dùng VietQR sinh ở server, xác nhận thủ công hoặc webhook; **không có cổng thanh toán thật**. Chỉ trình diễn COD.
- Email xác nhận đơn chỉ gửi khi cấu hình SMTP riêng; Gmail đã gửi thư thử thành công ngày 17/12/2026, còn host thật chưa kiểm chứng (xem README).
- **Vận chuyển:** cửa hàng bàn giao cho đơn vị bên thứ ba (ví dụ VNPost, Viettel Post); hệ thống chỉ ghi nhận trạng thái đơn, **KHÔNG tích hợp API của hãng vận chuyển**. Khách xem lại đơn sau khi đăng nhập tại `/Orders/History`; tra cứu bảo hành công khai tại `/Warranty` giữ nguyên bằng mã đơn + SĐT vì chỉ hiện tên túi, số lượng, hạn và thời gian còn lại.

## 3. Điểm "ăn điểm" theo tiêu chí

Mỗi mục làm được trong 30–60 giây.

| Tiêu chí | Cách chứng minh | Đối chiếu / giới hạn |
|---|---|---|
| **Menu 2 cấp** | Ở trang chủ, mở menu "loại túi" (hamburger trên mobile) để thấy cấp con. Mã: `Views/Shared/Components/Menu` | [DEMO #02] |
| **Validate hai lớp (client + server)** | (a) `/Account/Register`: nhập sai tên/SĐT/mật khẩu, thấy lỗi gắn từng ô. (b) `/Admin/Product`: nhập giá âm, form được giữ lại và báo "Đơn giá phải từ 1.000đ đến 1.000.000.000đ." Bảng luật từng form: [VALIDATION_MATRIX.md](VALIDATION_MATRIX.md) | [DEMO #08, #24]. DEMO_RUN không tách riêng lỗi do trình duyệt hay do server; muốn chỉ rõ lớp server, tắt JavaScript hoặc gửi request trực tiếp rồi ghi lại, **[CHƯA KIỂM CHỨNG SỐNG]** theo cách đó |
| **Phân quyền** | Cửa sổ khách mở `/Admin`: bị chuyển tới `AccessDenied`. Đăng nhập khách khác rồi mở `/Orders/PrintSlip/{id}` của đơn người khác: "Không tìm thấy"; đơn của chính mình thì xem được. Ma trận: [ROLE_MATRIX.md](ROLE_MATRIX.md) | [DEMO #31, #32] |
| **Responsive 390 px** | DevTools → thiết bị 390×844: trang chủ có hamburger, luồng chi tiết → giỏ → thanh toán COD chạy được | [DEMO #33, #34]; đo cuộn ngang ở một số trang trong [PERFORMANCE.md](PERFORMANCE.md) |
| **API + Swagger** | Mở `http://localhost:5226/swagger` (có ở Development). Gọi thử `GET /api/v1/products`, `GET /api/v1/categories`. Chi tiết: [API.md](API.md) | Ảnh `Docs/img/swagger-ui.png` có trong repo; các lệnh gọi trong Swagger UI trực tiếp **[CHƯA KIỂM CHỨNG SỐNG]** trong DEMO_RUN. Production mặc định tắt Swagger |
| **Đồng thời (concurrency)** | Không trình diễn bằng tay được. Chạy test đua với SQL Server thật: đặt biến môi trường `BASAU_TEST_SQLSERVER_MASTER` (chuỗi kết nối tới `master` của máy chấm, không ghi vào repo) rồi `dotnet test DoAnLTW/DoAnLTW.sln`. Ma trận 17 kịch bản đua: [ARCHITECTURE.md](ARCHITECTURE.md) mục "Chiến lược xử lý đồng thời" | Không đặt biến thì các ca cần SQL Server thật bị **bỏ qua**, không phải thất bại. DEMO_RUN không chạy nhóm test này |
| **Hiệu năng < 500 ms** | Xem bảng đo trong [PERFORMANCE.md](PERFORMANCE.md): trung vị và p95 lần ấm đều dưới 500 ms | Lần đầu `/Catalog/Detail` (576 ms), `/Cart` (714 ms), `/Admin` (1.122 ms) **vượt 500 ms**; chưa đo trên host thật; chưa có ảnh DevTools Network |

## 4. Những điều nên nói thẳng nếu bị hỏi

- Chưa deploy lên Somee/IIS; [DEPLOY.md](DEPLOY.md) viết từ mã, chưa chạy thử trên host.
- Chatbot AI chưa cấu hình khóa nên chỉ thấy đường gợi ý dự phòng từ CSDL [DEMO #17].
- Gửi form đăng ký quá 10 lần/10 phút từ một IP bị giới hạn tốc độ và trả JSON thô (hạn chế đã ghi trong DEMO_RUN).
- Trang Lịch sử tồn kho: mã tham chiếu dài đè lên cột "Lúc" ở 1280 px (lỗi giao diện nhẹ, chưa sửa).
- Dữ liệu và nhật ký chạy thử nằm ở [DEMO_RUN.md](DEMO_RUN.md), kịch bản thuyết trình ở [KICH_BAN_THUYET_TRINH.md](KICH_BAN_THUYET_TRINH.md), minh bạch về trợ lý AI ở [CREDITS.md](CREDITS.md#nhóm-dùng-ai-vào-việc-gì).

## Xác nhận thông tin nhận hàng

Bước demo: đặt hàng, trang xác nhận thông tin nhận hàng hiện banner nhắc kiểm tra; ở admin đơn chưa xác nhận có badge vàng và không chọn được Đang giao hoặc Hoàn tất; khách xác nhận xong badge chuyển xanh và admin duyệt được; hủy đơn không bị chặn. Hạn chế đã biết: nếu khách không xác nhận thì đơn đứng yên ở Chờ duyệt; nhân viên liên hệ khách hoặc hủy đơn và hoàn tiền thủ công. Hệ thống không có hẹn giờ hay tự xác nhận, đây là lựa chọn có chủ đích.
