# Nguồn mã và tài nguyên

Danh sách dựa trên file đang có trong repo và khai báo dependency. Giấy phép của từng tài nguyên cần được đối chiếu với nguồn gốc trước khi phát hành lại.

## Thư viện giao diện

| Thành phần | Bằng chứng trong repo |
|---|---|
| jQuery, Bootstrap | `wwwroot/lib/jquery`, `wwwroot/lib/bootstrap`; bản JS còn có trong `wwwroot/js` |
| jQuery Validation và Validation Unobtrusive | `wwwroot/lib/jquery-validation`, `wwwroot/lib/jquery-validation-unobtrusive` |
| Leaflet | `wwwroot/lib/leaflet`; thêm local theo commit `2434b32` |
| SignalR client | `wwwroot/lib/signalr/signalr.min.js` |
| Bootstrap Select, ApexCharts | `wwwroot/js/bootstrap-select.min.js`, `wwwroot/js/apexcharts/apexcharts.js`; nạp trong layout Admin |
| SweetAlert, SweetAlert2 | `wwwroot/js/sweetalert.min.js`; SweetAlert2 v11 nạp từ jsDelivr trong `_Layout_user.cshtml` |
| model-viewer 3.5.0 | CDN jsDelivr trong `Views/Shared/Components/FlashSaleBanner/Default.cshtml` |
| Google Fonts Josefin Sans và Oswald | `Views/Shared/_Layout_user.cshtml` |

Các file có giấy phép nằm cạnh thư viện trong `wwwroot/lib` nếu được nhà cung cấp đóng gói. Phiên bản thư viện JS chưa đối chiếu đầy đủ với header/minified source.

## NuGet

Nguồn: `DoAnLTW/DoAnLTW.csproj`.

| Gói | Phiên bản |
|---|---|
| MailKit | 5.0.0 |
| Microsoft.EntityFrameworkCore | 8.0.1 |
| Microsoft.EntityFrameworkCore.SqlServer | 8.0.1 |
| Microsoft.EntityFrameworkCore.Tools | 8.0.1 |

## Dịch vụ bên ngoài

| Dịch vụ | Cách dùng trong mã |
|---|---|
| Tallyfy | Lịch ngày lễ qua `NgayLeSyncService` và `VietnamHolidayService` |
| VietQR | Ảnh QR từ `img.vietqr.io` trong `Views/Orders/Payment.cshtml` |
| SMTP | Email xác nhận đơn và đặt lại mật khẩu qua `Services/EmailService.cs` |
| Groq, OpenRouter | Chatbot qua `Services/Chatbot/`; chỉ dùng khi cấu hình khóa riêng |

## Ảnh và mô hình

- `wwwroot/models/model.glb`: **CHƯA XÁC MINH** tác giả, nguồn gốc và giấy phép; nhóm cần bổ sung trước khi công bố.
- Ảnh sản phẩm và banner ở `wwwroot`: **CHƯA XÁC MINH** nguồn/giấy phép từng ảnh; nhóm cần lập danh mục.
- `Data/SeedImages/holidays/README.md` ghi ảnh JPEG do **chủ dự án cung cấp** và giới hạn 6 MB mỗi ảnh. Các PR #50, #65 ghi việc thêm banner. Chưa có bằng chứng trong README xác nhận ảnh do AI tạo hoặc giấy phép, nên cần chủ dự án xác nhận.

## Công cụ AI hỗ trợ

Lịch sử commit có `Co-Authored-By: Claude Sonnet 5.5`, nhiều mô tả PR (ví dụ #41, #55, #59, #60) có dòng `Generated with Claude Code`; commit `cd06940` thêm `GEMINI.md` làm ngữ cảnh agent. PR #55 mô tả kami review trên Orca, nhưng trạng thái hoạt động thực tế chưa được kiểm tra. **CHƯA XÁC MINH:** mức sử dụng Codex, Gemini và Orca để tạo từng phần mã/tài liệu; nhóm cần tự khai báo. Nội dung PR và test là dấu vết kiểm tra được, không đủ để kết luận mọi mã do người viết rà soát.

## Nguồn tham khảo bổ sung

<!-- TODO: nhóm điền nguồn, tác giả, URL và giấy phép cho ảnh, mô hình, đoạn mã tham khảo -->

| Tài nguyên | Nguồn / tác giả | Giấy phép | Vị trí sử dụng |
|---|---|---|---|
|  |  |  |  |
