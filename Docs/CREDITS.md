# Nguồn mã và tài nguyên

BaSau dùng Bootstrap, Leaflet, model-viewer và các thư viện liệt kê bên dưới. Tài liệu cũng ghi nguồn ý tưởng và phần có AI hỗ trợ. Tác giả và giấy phép gốc của mô hình túi 3D, ảnh sản phẩm cục bộ vẫn cần nhóm xác nhận.

## Tham khảo ý tưởng

- GIBOR Flower Shop (đồ án tham khảo do chủ dự án cung cấp): tham khảo luồng chọn quà, giao hàng và thanh toán để thiết kế lại các tính năng BaSau. Không sử dụng mã, văn bản hay ảnh từ đồ án này.
- Phone Store Web (`huynhquochuy915/phone-store-web`, đồ án tham khảo do chủ dự án cung cấp): chỉ tham khảo ý tưởng luồng sổ tồn kho và phiếu nhập kho (xem thêm mục [Ý tưởng sổ tồn kho và phiếu nhập](#ý-tưởng-sổ-tồn-kho-và-phiếu-nhập) bên dưới). Mã nguồn, giao diện và tài liệu BaSau được thiết kế và viết lại độc lập.

Danh sách dựa trên file đang có trong repo và khai báo dependency. Giấy phép của từng tài nguyên cần được đối chiếu với nguồn gốc trước khi phát hành lại.

## Thư viện giao diện

| Thành phần | Bằng chứng trong repo |
|---|---|
| jQuery, Bootstrap | `wwwroot/lib/jquery`, `wwwroot/lib/bootstrap`; bản JS còn có trong `wwwroot/js` |
| jQuery Validation và Validation Unobtrusive | `wwwroot/lib/jquery-validation`, `wwwroot/lib/jquery-validation-unobtrusive` |
| Leaflet | `wwwroot/lib/leaflet`; thêm local theo commit `2434b32` |
| SignalR client | `wwwroot/lib/signalr/signalr.min.js` |
| Bootstrap Select, ApexCharts | `wwwroot/js/bootstrap-select.min.js`, `wwwroot/js/apexcharts/apexcharts.js`; nạp trong layout Admin |
| Bootstrap 5.3.3 (cục bộ) | `wwwroot/lib/bootstrap/css/bootstrap.min.css`, `wwwroot/lib/bootstrap/js/bootstrap.bundle.min.js`, `wwwroot/lib/bootstrap/LICENSE` (đã thay CDN trong `_Layout_user.cshtml`) |
| Bootstrap Icons 1.11.3 (cục bộ) | `wwwroot/lib/bootstrap-icons/font/bootstrap-icons.min.css`, `fonts/bootstrap-icons.woff2/.woff`, `LICENSE` |
| SweetAlert2 11.14.5 (cục bộ) | `wwwroot/lib/sweetalert2/sweetalert2.all.min.js`, `LICENSE` (dùng trong `_Layout_user.cshtml` và `_Layout_admin.cshtml`; `wwwroot/js/sweetalert.min.js` là bản cũ từ template Admin) |
| `@google/model-viewer` 3.5.0 (cục bộ) | `wwwroot/lib/model-viewer/model-viewer.min.js`, `LICENSE` (nạp từ `Views/Shared/Components/FlashSaleBanner/Default.cshtml`) |
| Google Fonts Josefin Sans, Oswald, Inter (cục bộ) | `wwwroot/font/google-fonts.css`, `wwwroot/font/google/*.woff2`, `wwwroot/font/fonts.css`, `wwwroot/font/inter/*.woff2` (subset `vietnamese`, `latin-ext`, `latin`) |
| `html5-qrcode` 2.3.8 (CDN `unpkg.com`, có SRI) | `Areas/Admin/Views/ScanOrder/Index.cshtml` (ngoại lệ CDN duy nhất cho trang quét mã đơn Admin) |

Bản đồ dùng Leaflet (`wwwroot/lib/leaflet`) với proxy nội bộ `/api/geo/tile/{z}/{x}/{y}.png` (lấy ô nền từ `tile.openstreetmap.org`) và `/api/geo/reverse` (tra địa chỉ ngược qua `nominatim.openstreetmap.org`), lưu đệm trong bộ nhớ (`wwwroot/js/map.js`); dữ liệu © OpenStreetMap contributors.

Các file có giấy phép nằm cạnh thư viện trong `wwwroot/lib` nếu được nhà cung cấp đóng gói. Phiên bản thư viện JS chưa đối chiếu đầy đủ với header/minified source.

## NuGet

Nguồn: `DoAnLTW/DoAnLTW.csproj`.

| Gói | Phiên bản |
|---|---|
| MailKit | 5.0.0 |
| Microsoft.EntityFrameworkCore | 8.0.1 |
| Microsoft.EntityFrameworkCore.SqlServer | 8.0.1 |
| Microsoft.EntityFrameworkCore.Tools | 8.0.1 |
| QRCoder | 1.6.0 (sinh mã PNG VietQR chuẩn EMVCo NAPAS 247 ở server) |
| Swashbuckle.AspNetCore | 6.6.2 (Swagger UI cho `/api/`) |

Gói test (`DoAnLTW.Tests.csproj` và `DoAnLTW.E2E.csproj`): xunit 2.9.3, Moq 4.21.0, Microsoft.EntityFrameworkCore.InMemory 8.0.1, Microsoft.AspNetCore.Mvc.Testing 8.0.11, Microsoft.NET.Test.Sdk 17.14.1, coverlet.collector 6.0.4, Microsoft.Playwright 1.58.0.

## Giấy phép công khai của thư viện

Bảng dưới ghi giấy phép mà dự án gốc công bố công khai theo hiểu biết hiện tại; **cần nhóm xác minh** đúng phiên bản đang dùng trước khi phát hành lại, vì repo không đóng gói đủ file giấy phép.

| Thành phần | Giấy phép công khai (cần xác minh) |
|---|---|
| Bootstrap, Bootstrap Icons, jQuery, jQuery Validation, SweetAlert2, ApexCharts, Bootstrap Select, SignalR client, Swashbuckle, MailKit, EF Core, QRCoder | MIT |
| Leaflet | BSD-2-Clause |
| model-viewer, `html5-qrcode`, Microsoft.Playwright | Apache-2.0 (cần xác minh từng gói) |
| xunit, Microsoft.AspNetCore.Mvc.Testing | Apache-2.0 / MIT (cần xác minh từng gói) |
| Moq | BSD-3-Clause |
| Josefin Sans, Oswald, Inter (Google Fonts, tự host `.woff2`) | SIL Open Font License 1.1 |
| Dữ liệu và ô nền OpenStreetMap | ODbL; cần ghi công © OpenStreetMap contributors và tuân thủ chính sách dùng tile/Nominatim |
| `SweetAlert` bản cũ (`sweetalert.min.js`), một số thư viện trong `wwwroot/js` | **Chưa xác minh** nguồn và phiên bản |

## Dịch vụ bên ngoài

| Dịch vụ | Cách dùng trong mã |
|---|---|
| Tallyfy | Lịch ngày lễ qua `NgayLeSyncService` và `VietnamHolidayService` |
| Pixabay | Tải ảnh banner ngày lễ khi có `Pixabay:ApiKey` (`Program.cs`, `Services/BannerImageService.cs`) |
| VietQR | Tự sinh payload EMVCo NAPAS 247 + ảnh PNG ở server (`Services/VietQrService.cs`, `/Orders/PaymentQr/{maDH}`), không còn gọi `img.vietqr.io` |
| OpenStreetMap / Nominatim | Proxy phía server có lưu đệm bộ nhớ, rate limit và `User-Agent` định danh (`Controllers/GeoController.cs`, `Services/GeoProxyService.cs`) |
| SMTP | Email xác nhận đơn và đặt lại mật khẩu qua `Services/EmailService.cs` |
| Groq, OpenRouter | Chatbot qua `Services/Chatbot/`; chỉ dùng khi cấu hình khóa riêng |

Snapshot `Data/Fallback/ngay-le-2026-2030.json` lấy từ API ngày lễ quốc gia Việt Nam của Tallyfy ngày 16/12/2026; mỗi năm 2026–2030 có 11 mục.

## Ảnh và mô hình

- `wwwroot/models/model.glb`: **CHƯA XÁC MINH** tác giả, nguồn gốc và giấy phép; nhóm cần bổ sung trước khi công bố.
- Ảnh sản phẩm và banner ở `wwwroot`: **CHƯA XÁC MINH** nguồn/giấy phép từng ảnh; nhóm cần lập danh mục.
- `Data/SeedImages/holidays/README.md` ghi ảnh JPEG do **chủ dự án cung cấp** và giới hạn 6 MB mỗi ảnh. Các PR #50, #65 ghi việc thêm banner. Chưa có bằng chứng trong README xác nhận ảnh do AI tạo hoặc giấy phép, nên cần chủ dự án xác nhận.

## Nhóm dùng AI vào việc gì?

Nhóm có dùng AI để viết và sửa một số phần mã, viết unit test và soạn tài liệu. Các ví dụ dưới đây cho thấy AI đã hỗ trợ ở đâu trong đồ án.

| Công cụ | Việc đã hỗ trợ |
| --- | --- |
| Claude Code | Tham gia viết mã ở một số commit ghi Claude Sonnet 5.5 là đồng tác giả. Ví dụ có các PR mở rộng đặt quà, phí giao hàng và bảo hành. [PR #74](https://github.com/quan02077/Do_An_LTW/pull/74) · [PR #75](https://github.com/quan02077/Do_An_LTW/pull/75) |
| Codex | Sửa kiểm tra biểu mẫu, tách phần chuẩn bị dữ liệu banner, soạn lại tài liệu, chạy test và chụp minh chứng trên Chrome. [PR #64](https://github.com/quan02077/Do_An_LTW/pull/64) · [Kết quả kiểm thử](TESTPLAN.md) |
| kami trên Orca | Hỗ trợ review mã theo thay đổi ghi trong PR. [PR #55](https://github.com/quan02077/Do_An_LTW/pull/55) |

AI cũng hỗ trợ viết một phần unit test. Nhóm ghi đây là điểm cần luyện thêm để tự viết test và giải thích được từng ca đang kiểm tra gì. [Bài học nhóm tự rút ra](DECISIONS.md#hai-bài-học-nhóm-tự-rút-ra)

### Ý tưởng sổ tồn kho và phiếu nhập

Nhóm tham khảo luồng quản lý kho từ đồ án bán điện thoại huynhquochuy915/phone-store-web, sau đó thiết kế lại mã, giao diện và dữ liệu cho BaSau Bags. [Repo tham khảo](https://github.com/huynhquochuy915/phone-store-web)
