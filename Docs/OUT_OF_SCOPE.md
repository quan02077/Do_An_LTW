# Phạm vi ngoài đồ án & Hạn chế đã biết (Out of Scope / Known Issues)

Tài liệu này tổng hợp minh bạch toàn bộ các phần **không nằm trong phạm vi thực hiện**, các tính năng **đã chủ động cắt gọn** để tập trung vào lõi đồ án ASP.NET Core MVC, và các **hạn chế đã biết / chưa kiểm chứng trên môi trường sống** — đối chiếu trực tiếp với mã nguồn `main` hiện tại.

---

## 1. Ngoài phạm vi đồ án (Out of Scope)

Các hạng mục dưới đây **không được cài đặt** trong phạm vi đồ án môn Lập trình Web:

| Hạng mục | Mô tả thực tế trong hệ thống |
| --- | --- |
| **Cổng thanh toán & API ngân hàng thật** | Không tích hợp VNPay, MoMo, PayOS hay Open Banking thật. Hệ thống chỉ tự sinh ảnh VietQR trên server và cung cấp endpoint webhook mô phỏng ký HMAC-SHA256 (`/api/payments/webhook`) hoặc Quản trị viên xác nhận thủ công (`ConfirmPayment`). |
| **Hoàn tiền tự động** | Hệ thống chỉ gắn cờ `DonHang.canHoanTien` và trạng thái đối soát `CanHoanTien`; mọi thao tác hoàn tiền đều thực hiện thủ công ngoài hệ thống. |
| **Tích hợp hãng vận chuyển & tính phí ship động** | Không kết nối API GHN, GHTK, Viettel Post hay VNPost. Cửa hàng chỉ cập nhật trạng thái đơn nội bộ (`Chờ duyệt` → `Đang giao` → `Hoàn tất` / `Đã hủy`). Đơn mới mặc định miễn phí vận chuyển (`phiVanChuyen = 0`). |
| **Triển khai đám mây (Azure) & hạ tầng production sống** | Đã gỡ toàn bộ workflow và tài liệu triển khai Azure khỏi repo. Không triển khai hệ thống sống kèm domain/TLS thật trên máy chủ công khai (tài liệu `DEPLOY.md` / `DEPLOY_SOMEE.md` chỉ dừng ở hướng dẫn cấu hình cho IIS/Somee). |
| **Vai trò Quản lý riêng biệt** | Hệ thống chỉ có đúng **3 vai trò đăng nhập**: `Quản trị viên`, `Nhân viên bán hàng`, `Khách hàng` (kèm cờ `KhachHang.isVip`), không tách thêm vai trò `Quản lý`. |
| **Tự động xác nhận / hẹn giờ bước xác nhận thông tin nhận hàng** | Sau khi đặt hàng, khách chủ động xác nhận tại `/Orders/ConfirmInfo/{id}` (`DonHang.XacNhanThongTinLuc`). Không có tác vụ tự xác nhận hoặc tự hủy theo hẹn giờ cho bước này; nếu khách không xác nhận, đơn ở `Chờ duyệt` để nhân viên liên hệ hoặc hủy thủ công. |
| **Ứng dụng di động native, đa kho, đa ngôn ngữ, đa tiền tệ** | Chỉ xây dựng web responsive (ASP.NET Core 8 MVC), 1 kho hàng duy nhất, ngôn ngữ tiếng Việt và đơn vị tiền tệ VNĐ. |
| **Kiểm thử tải (Load/Stress) & Content-Security-Policy (CSP)** | Chưa thực hiện đo chịu tải đồng thời nhiều người dùng qua mạng thật và chưa cấu hình header `Content-Security-Policy`. |

---

## 2. Tính năng từng có nhưng đã gỡ khỏi phạm vi (Dropped)

Trong quá trình tinh gọn mô hình dữ liệu về đúng trọng tâm cửa hàng túi xách (còn **26 `DbSet` + 1 bảng nối = 27 bảng vật lý**), các tính năng sau đã được gỡ bỏ hoàn toàn bằng migration EF Core:

| Tính năng đã gỡ | Migration / Thay đổi | Giải pháp thay thế hiện tại |
| --- | --- | --- |
| **Thu cũ đổi mới (Trade-In)** | `20261216032256_DropTradeIn` (gỡ 3 bảng) | Không triển khai; giữ nguyên khuyến mãi & mã giảm giá chuẩn. |
| **Số serial bảo hành từng chiếc túi** | `20261216034928_DropSerialTui` (gỡ `SerialTuis`) | Tra cứu bảo hành công khai tại `/Warranty` bằng mã đơn (`DHxx`) + SĐT nhận hàng. |
| **Đặt thiết kế túi theo yêu cầu** | `20261216041041_DropCustomDesign` (gỡ 2 bảng) | Không triển khai. |
| **Bảng cache SQL (`ApiCache`, `NgayLeCache`)** | `20261216044011_DropApiCacheAndNgayLe` | Lưu cache API trong `IMemoryCache` (giới hạn 128 MB) và lịch ngày lễ bằng snapshot JSON `ngay-le-2026-2030.json`. |
| **Sổ nhiều địa chỉ giao hàng** | `20261216052027_DropAddressBook` (gỡ `DiaChiGiaoHangs`) | Dùng địa chỉ mặc định trên `KhachHangs` và cho phép chỉnh trực tiếp lúc Checkout / `ConfirmInfo`. |
| **Trang cấu hình cửa hàng trên Admin & bảng phí ship khu vực** | `20261215152829_MoveStoreSettingsToConfiguration` (gỡ 3 bảng) | Đọc `StoreSettings` tập trung từ `appsettings.json` / biến môi trường. |
| **Trang theo dõi đơn công khai không cần đăng nhập** | Gỡ view công khai | `GET /OrderTracking` chuyển hướng về `/Orders/History` (yêu cầu đăng nhập đúng chủ đơn). |
| **Workflow & tài liệu triển khai Azure** | Gỡ `deploy-azure.yml`, `DEPLOY_AZURE.md` | Chỉ giữ hướng dẫn chạy local và Somee/IIS. |

---

## 3. Hạn chế đã biết & Chưa kiểm chứng thực tế (Known Issues / Unverified)

| Hạng mục | Tình trạng hiện tại |
| --- | --- |
| **Gửi email SMTP Gmail thật** | `EmailSettings:AppPassword` mặc định để trống trong repo; đã kiểm chứng gửi thư thử qua Gmail thật ngày 17/12/2026; chưa kiểm chứng SMTP trên Somee/IIS. |
| **Chatbot AI (Groq / OpenRouter) với khóa thật** | Khi không đặt khóa API hoặc ở chế độ offline, chatbot tự chuyển sang nhánh `fallback` gợi ý trực tiếp từ CSDL; chưa kiểm chứng chất lượng sinh câu trả lời với khóa AI thật. |
| **Ảnh Pixabay & bản đồ Nominatim/OSM** | Chưa kiểm chứng gọi Pixabay với khóa thật; proxy Nominatim/OSM phụ thuộc kết nối DNS/HTTPS ra Internet (khi không có mạng trả 503/204 an toàn, khách vẫn nhập địa chỉ tay được). |
| **Quét QR bằng camera thật (`/Admin/ScanOrder`)** | Chưa thử trên điện thoại/webcam thật (mới kiểm tra nhập tay mã `DHxx` qua E2E). Trang nạp thư viện `html5-qrcode@2.3.8` từ tệp cục bộ; vẫn cần HTTPS hoặc localhost để trình duyệt cấp quyền camera. |
| **Mốc tính hạn bảo hành** | Tính theo `DonHang.ngayDat + StoreSettings.WarrantyMonths` (chưa có cột `ngayGiaoThucTe`, nên nếu giao hàng trễ vài ngày sẽ rút ngắn tương ứng thời gian bảo hành thực tế). |
| **Sổ cái tồn kho khi lưu gộp nhiều đơn cùng 1 mã túi** | Hook `AddStockLedgerEntries` trong `DbContext_TuiXach` giả định mỗi lần `SaveChanges` chỉ tác động 1 đơn cho mỗi `maTui` (đúng với toàn bộ luồng hiện tại; nếu lưu 2 đơn cùng chứa 1 mã túi trong 1 lượt `SaveChanges` thì sổ kho sẽ gộp thành 1 dòng gắn đơn đầu — số tồn kho thực tế vẫn đúng). |
| **Bản quyền tài nguyên 3D** | Nguồn gốc và giấy phép của mô hình `wwwroot/models/model.glb` còn cần nhóm xác minh thêm (xem [CREDITS.md](CREDITS.md)). |

---

## 4. Hạng mục nộp bài ngoài mã nguồn (nhóm tự hoàn thiện)

- **Quyển báo cáo tổng hợp (Word/PDF)** trình bày theo thể thức môn học (tổng hợp từ bộ tài liệu trong `Docs/`).
- **Video demo từng luồng nghiệp vụ** theo yêu cầu tiêu chí đánh giá mở rộng.
- **Xác nhận thủ công của nhóm** tại các mục còn để `NHÓM ĐIỀN` / `NHÓM XÁC NHẬN` trong [BAI_HOC_KINH_NGHIEM.md](BAI_HOC_KINH_NGHIEM.md), [TESTPLAN.md](TESTPLAN.md) và [CHECKLIST_NOP_BAI.md](CHECKLIST_NOP_BAI.md).
