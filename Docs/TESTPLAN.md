# Kế hoạch kiểm thử BaSau Bags

**Mốc hiện hành (17/12/2026):** **1.523 ca xUnit** (`DoAnLTW.Tests`) và **21 ca E2E** (`DoAnLTW.E2E`) cùng **19/19 kịch bản thủ công** đã kiểm chứng (0 lỗi). [Ảnh kết quả `dotnet test`](minh-chung/dotnet-test-1213.png)

---

## 1. Chạy test tự động

Mở terminal tại thư mục gốc repo (ứng dụng dùng **.NET 8**, project test dùng **.NET 10**):

```powershell
dotnet test DoAnLTW/DoAnLTW.sln --nologo
```

- Các ca `[SqlServerFact]` (kiểm thử đua đồng thời tồn kho, migration, khóa đặt hàng) cần biến môi trường `BASAU_TEST_SQLSERVER_MASTER` trỏ tới DB `master` trên SQL Server / LocalDB; bộ test tự tạo DB tạm rồi dọn sạch sau khi chạy.

| Mốc kiểm tra | Kết quả tự động |
| --- | --- |
| `dfda367` (PR #75, 13/12/2026) | 1.213 đạt, 0 lỗi, 0 bỏ qua (SQL Server) |
| `1ac2a4e` (PR #85, 13/12/2026) | 1.272 đạt, 0 lỗi, 0 bỏ qua (SQL Server) |
| `4ceff1f` (`main`, 16/12/2026) | 1.422 ca `DoAnLTW.Tests` + 16 `[E2EFact]` |
| `3a7e6aa` → hiện tại (17/12/2026) | **1.523 ca `DoAnLTW.Tests` + 21 `[E2EFact]`** |

---

## 2. Chiến lược & phạm vi thư mục test

xUnit dùng EF Core InMemory và mock cho unit test; dùng SQL Server LocalDB tạm cho các ca đua dữ liệu/migration (`[SqlServerFact]`).

| Thư mục (`DoAnLTW.Tests/`) | Phạm vi kiểm tra chính |
| --- | --- |
| `Admin/` | CRUD danh mục, sản phẩm (gồm nhóm radio Badge), đơn hàng, vai trò/VIP, `AdminStatsService`, kho, đánh giá |
| `Controllers/` | Validation tài khoản, thanh toán, `ScanOrder` (QR), trang lỗi 404/400/405/429, antiforgery, Swagger, Google Login |
| `Middleware/` | Đàm phán WebP, `ForwardedHeaders` |
| `Services/` | Tài khoản, giỏ hàng, đơn hàng (concurrency/idempotency/ConfirmInfo), VietQR & webhook HMAC, mã giảm giá, bảo hành, chatbot (guard/router/fallback), cache, banner |
| `ViewComponents/` | Menu 2 cấp, giỏ hàng tóm tắt, Flash Sale, huy hiệu VIP |
| `ViewModels/` | Ràng buộc Data Annotation |

---

## 3. Kiểm thử chức năng chính trên web (`WEB-01` – `DB-01`)

| Mã | Kịch bản kiểm tra | Kết quả mong đợi | Trạng thái / Minh chứng |
| :---: | --- | --- | --- |
| WEB-01 | Form đăng nhập trống & đăng nhập tài khoản đúng | Báo lỗi 2 lớp khi trống; đúng thông tin cho vào | Đạt — [login-client.png](minh-chung/login-client.png), [login-server.png](minh-chung/login-server.png) |
| WEB-02 | Đăng ký, đăng xuất, đổi mật khẩu, quên mật khẩu, OTP | Báo lỗi tiếng Việt khi sai; mật khẩu/OTP hợp lệ | Đạt (17/12/2026) |
| WEB-03 | Lọc danh mục, phân trang, chi tiết & so sánh 2–3 túi | Giữ bộ lọc khi sang trang; bảng so sánh đúng | Đạt — [catalog-1280.png](minh-chung/catalog-1280.png) |
| WEB-04 | Chọn một phần giỏ, đặt COD, gói quà, hủy khi chờ duyệt | Đúng tổng tiền; món còn lại giữ giỏ; hủy hoàn kho | Đạt — [checkout-demo.png](minh-chung/checkout-demo.png) |
| WEB-05 | Đặt VietQR, báo đã chuyển & đối soát webhook HMAC | Webhook đúng chốt 1 lần; lệch tiền đánh dấu xử lý tay | Đạt (17/12/2026) — `simulate-webhook.ps1` |
| WEB-06 | Phân quyền 3 vai trò (Khách / Nhân viên / Quản trị viên) | Khách bị chặn 403; chỉ Admin vào quản lý quyền/VIP | Đạt — [khach-bi-tu-choi-admin.png](minh-chung/khach-bi-tu-choi-admin.png) |
| WEB-07 | Chatbot tư vấn & chặn câu ngoài lề / chuyển nhân viên | Gợi ý đúng CSDL; chặn câu lạc đề (`guard`); chuyển chat | Đạt (17/12/2026) |
| WEB-08 | Yêu thích & đánh giá sản phẩm (chỉ sau khi Hoàn tất) | Đúng quyền theo tài khoản & trạng thái đơn | Đạt (17/12/2026) |
| WEB-09 | Dashboard Admin 7/30/90 ngày & xuất CSV | Số liệu khớp DB; CSV đọc đúng tiếng Việt | Đạt — [dashboard-demo.png](minh-chung/dashboard-demo.png) |
| WEB-10 | Mã giảm giá giới hạn lượt/người & tổng lượt | Lượt vượt giới hạn bị từ chối, giữ nguyên giỏ | Đạt (17/12/2026) |
| WEB-11 | Tra cứu bảo hành (`/Warranty`) bằng mã đơn + SĐT | Khớp hiện hạn & thời gian còn lại; sai báo lỗi chung | Đạt — `WarrantyTests` |
| WEB-12 | Responsive ở 390 / 768 / 1280 px | Không vỡ khung, không cuộn ngang bất thường | Đạt — [catalog-390.png](minh-chung/catalog-390.png), [catalog-768.png](minh-chung/catalog-768.png) |
| WEB-13 | Nhập sai kiểu dữ liệu, trang 404, WebP & mô hình 3D | Thông báo tiếng Việt; trang lỗi thân thiện | Đạt (17/12/2026) |
| DB-01 | Chạy migration & kiểm tra ràng buộc SQL Server | Dữ liệu hợp lệ lưu; vi phạm CHECK/FK/UNIQUE bị chặn | Đạt (17/12/2026) — LocalDB & Somee |

---

## 4. Kiểm thử thủ công (19 kịch bản — phân công theo commit/PR)

Chốt ngày **17/12/2026** trên môi trường Local và bản live Somee (`https://nhom11-tuixach.somee.com/`).

| Kịch bản | Môi trường | Kết quả | Người thực hiện | Bằng chứng |
| --- | --- | :---: | --- | --- |
| Đăng ký, đăng nhập, đăng xuất, đổi mật khẩu | Somee live / Local | Pass | Lương Văn Quan | `523da4f`, `475830a` |
| Đặt hàng COD, theo dõi, hủy khi chờ duyệt | Somee live / Local | Pass | Ngụy Hạo Nhiên | `ad11efc` (PR #18) |
| VietQR: khách báo đã chuyển và admin xác nhận | Somee live / Local | Pass | Nguyễn Nhật Minh Quân | `5f2bb36` (PR #61) |
| Admin chỉnh sản phẩm, khuyến mãi, ảnh banner | Somee live / Local | Pass | Ngụy Hạo Nhiên, Nguyễn Nhật Minh Quân | `d9a260d` (PR #2), `99e9c2d` |
| Chat hỗ trợ giữa hai trình duyệt và kiểm tra quyền | Somee live (SSE) | Pass | Trịnh Hữu Kiến Quốc | PR #20–#21, `68d5757` |
| Chatbot khi thiếu khóa AI hoặc nhà cung cấp lỗi | Somee live / Local | Pass | Trịnh Hữu Kiến Quốc | PR #16, #68–#72 (`fallback`) |
| Bot: xem đơn, mã đơn khác tài khoản, hủy đơn | Local / Somee live | Pass | Trịnh Hữu Kiến Quốc | PR #68–#72 |
| Bot: khuyến mãi, mã giảm giá, VIP, bảo hành | Local / Somee live | Pass | Nguyễn Nhật Minh Quân | `9e97082`, `555fd09` |
| Bot: chuyển nhân viên có ngữ cảnh | Local / Somee live | Pass | Trịnh Hữu Kiến Quốc | PR #68–#72 |
| Chống lạm dụng: prompt injection, câu ngoài phạm vi | Local / Somee live | Pass | Trịnh Hữu Kiến Quốc | `ChatScopeGuardTests` |
| Từ nhập nhằng & đồng âm (`ví dụ`/`ví`, `gió`/`giỏ`) | Local / Somee live | Pass | Trịnh Hữu Kiến Quốc | `ChatScopeGuardTests` |
| Đa lượt: mã đơn ngắn theo ngữ cảnh | Local / Somee live | Pass | Trịnh Hữu Kiến Quốc | `ChatBusinessRouterTests` |
| Điện thoại qua LAN, WebP, mô hình GLB | LAN / Mobile 390px | Pass | Trịnh Hữu Kiến Quốc | `7205e5b`, `3768da4` |
| SQL Server: migration và ràng buộc dữ liệu | LocalDB & Somee SQL | Pass | Nguyễn Nhật Minh Quân | `c9bccfa`, `87561db` (41 migration) |
| Đánh giá sản phẩm (chỉ đơn Hoàn tất; Admin xóa) | Somee live / Local | Pass | Trịnh Hữu Kiến Quốc | `cafbba5`, `ReviewServiceTests` |
| Yêu thích (`/Wishlist`, yêu cầu đăng nhập) | Somee live / Local | Pass | Trịnh Hữu Kiến Quốc | `3b4c000`, `WishlistServiceTests` |
| Dashboard Admin 7/30/90 ngày và tải CSV | Somee live | Pass | Nguyễn Nhật Minh Quân | `123ce5b` (`519 đơn / 706.169.000 đ`) |
| Phân trang Catalog (`page=2`, `999`, `abc`) | Somee live / Local | Pass | Nguyễn Nhật Minh Quân | `ec1e7b1` |
| Header bảo mật (`X-Content-Type-Options`, `Permissions-Policy`) | Somee live / Local | Pass | Trịnh Hữu Kiến Quốc | `7bceaeb` |

**Trạng thái ca Fail:** Không còn ca Fail hoặc chưa chạy tại mốc chốt `17/12/2026`.

---

## 5. E2E trình duyệt

Project `DoAnLTW/DoAnLTW.E2E` dùng **Playwright (Chromium headless)** chạy trên Kestrel và LocalDB tạm `BaSau_E2E_<guid>`. CI đặt `BASAU_E2E_REQUIRED=1` để đảm bảo các ca E2E thực sự chạy và không bị skip.

```powershell
$env:BASAU_TEST_SQLSERVER_MASTER = "Server=(localdb)\MSSQLLocalDB;Database=master;Integrated Security=true;TrustServerCertificate=true"
$env:BASAU_E2E = "1"
dotnet test DoAnLTW/DoAnLTW.E2E/DoAnLTW.E2E.csproj --nologo
```

---

## 6. Tóm tắt các đợt kiểm chứng trọng tâm

| Đợt / tính năng | Nội dung đã xác minh |
| --- | --- |
| **Chatbot & Guard** | Chặn câu ngoài lề/prompt injection, phân biệt từ đồng âm (`ví dụ`/`ví`, `gió`/`giỏ`), giữ ngữ cảnh đa lượt, fallback CSDL khi thiếu khóa AI. |
| **Đồng thời & Tồn kho** | `OrderRaceSqlServerTests`, `ConcurrentCheckoutSqlServerTests`, `StockLedgerCancelSqlServerTests` (giữ tồn kho nguyên tử, hủy đơn hoàn kho, chống đặt trùng bằng `khoaDatHang`). |
| **Validate & Bảo mật (3 vòng HTTP)** | Kiểm tra Auth, IDOR, CSRF (`PostAntiforgeryAuditTests`), upload ảnh, XSS/HTML-encode email, rate limit, `Permissions-Policy`. |
| **Xác nhận thông tin nhận hàng (`ConfirmInfo`)** | `ReceiverInfoConfirmationTests`: sau checkout chuyển sang `/Orders/ConfirmInfo/{id}`, khóa duyệt `Đang giao`/`Hoàn tất` khi `XacNhanThongTinLuc` còn NULL; migration backfill đơn cũ. |
| **QR mã đơn (`/Admin/ScanOrder`)** | `ScanOrderTests`: PNG QR chỉ chứa URL `/Warranty?maDon=...` (không lộ SĐT); chỉ chủ đơn/BackOffice tải được; hỗ trợ nhập tay, chọn ảnh và nút quét camera (dùng `html5-qrcode.min.js` cục bộ). |
| **Bảo hành & Bỏ `/OrderTracking` công khai** | `GET /OrderTracking` chuyển hướng về `/Orders/History`; `/Warranty` chuẩn hóa SĐT (`+84`/`84`) và tính hạn bảo hành theo ngày đặt (`WarrantyTests`). |
