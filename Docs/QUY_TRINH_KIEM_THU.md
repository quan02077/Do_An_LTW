# Quy trình kiểm thử phần mềm — BaSau Bags

**Mốc hiện hành:** kết quả kiểm thử gần nhất trên commit `3a7e6aa` (17/12/2026) là 1.523 ca xUnit và 21 ca E2E. Các thống kê 16/12/2026 dưới đây là ảnh chụp lịch sử của commit `4ceff1f`.

Tài liệu mô tả quy trình kiểm thử áp dụng cho đồ án **BaSau Bags** (ASP.NET Core 8 MVC, EF Core 8, SQL Server), đối chiếu giữa lý thuyết kiểm thử phần mềm và thực tế mã nguồn trên nhánh `main` (commit `4ceff1f`, đếm số liệu ngày **16/12/2026**).

**Nguồn lý thuyết tham khảo:**
- Bài viết *"Kiểm thử phần mềm là gì? Quy trình kiểm thử phần mềm"* (Dinh Thi Duyen, Viblo: `https://viblo.asia/p/kiem-thu-phan-mem-la-gi-quy-trinh-kiem-thu-phan-mem-1VgZvayYKAw`) — trình bày 3 phương pháp kiểm thử (hộp trắng, hộp đen, hộp xám) và chu trình kiểm thử phần mềm STLC 6 giai đoạn (*Phân tích yêu cầu → Lập kế hoạch → Thiết kế kiểm thử → Chuẩn bị môi trường → Thực hiện kiểm thử → Kết thúc*).
- 9 mục đích kiểm thử phần mềm theo tài liệu bài giảng của môn học.

---

## 1. Mục đích kiểm thử

Bảng dưới đối chiếu 9 mục đích kiểm thử chuẩn với những gì dự án BaSau Bags đã thực hiện trong repo hiện tại:

| # | Mục đích kiểm thử | Dự án BaSau Bags đáp ứng thế nào | Trạng thái |
| :-: | :--- | :--- | :--- |
| 1 | **Evaluate** (đánh giá yêu cầu, user story, thiết kế, mã nguồn) | Rà soát 14 use case trong `README.md`, kiến trúc/ERD trong `Docs/ARCHITECTURE.md`, ma trận quyền `Docs/ROLE_MATRIX.md`, ma trận validate `Docs/VALIDATION_MATRIX.md` và review PR theo `CONTRIBUTING.md`. | Đã làm một phần (nhiều PR chưa có review người thật trên GitHub) |
| 2 | **Verify** (xác minh yêu cầu được cài đặt đầy đủ) | Kiểm tra logic dịch vụ, controller, validation, phân quyền qua **1.422 ca** xUnit (`DoAnLTW/DoAnLTW.Tests/`) và **16 ca** E2E (`DoAnLTW/DoAnLTW.E2E/BrowserFlows.cs`). | Đã làm cho luồng chính |
| 3 | **Validate** (thẩm định sản phẩm hoạt động đúng nhu cầu thực tế) | Chạy thử ứng dụng thật và ghi biên bản ở `Docs/DEMO_RUN.md`, kiểm chứng dịch vụ ngoài `Docs/KIEM_CHUNG_DICH_VU.md`. | Làm một phần (còn nhiều hạng mục thủ công chưa chạy trên hệ thống sống) |
| 4 | **Tăng độ tin cậy về chất lượng sản phẩm** | Thiết lập CI tự động `.github/workflows/ci.yml` chạy build, toàn bộ xUnit trên LocalDB thật và E2E Playwright trên mọi push vào `main` và mọi PR. | Đã làm |
| 5 | **Ngăn ngừa defects (bugs)** | Áp dụng kiểm tra tĩnh và kiểm tra phản chiếu: `PostAntiforgeryAuditTests.cs` (mọi `[HttpPost]` MVC đều có CSRF), `StaticAssetsNoCdnTests.cs`, `ConcurrencyGuard` + `RowVersion`, kiểm tra biên đầu vào ngay từ model/service. | Đã làm |
| 6 | **Tìm kiếm defects, failures** | Rà soát 3 đợt kiểm tra validate/IDOR/XSS trong `Docs/TESTPLAN.md`, 69 ca kiểm thử đua dữ liệu/toàn vẹn trên SQL Server thật và các ca kiểm thử biên (`AdminOverflowBoundaryTests.cs`, `P32ValidationAuditFixTests.cs`, `ChatAbuseBoundaryTests.cs`). | Đã làm |
| 7 | **Cung cấp thông tin chất lượng cho các bên liên quan** | Lưu kết quả test (`TestResults/*.trx` trên CI), biên bản `Docs/TESTPLAN.md`, `Docs/DEMO_RUN.md`, `Docs/PERFORMANCE.md`, `Docs/KIEM_CHUNG_DICH_VU.md`, ảnh minh chứng `Docs/minh-chung/` và mục *Phạm vi và giới hạn* trong `README.md`. | Đã làm |
| 8 | **Hạn chế rủi ro do thiếu sót chất lượng phần mềm** | Khóa giao dịch `Serializable` chống bán quá tồn kho, khóa chống đặt trùng (`KhoaDatHang`), thu hồi phiên quyền tức thì (`TaiKhoan.PhienQuyen`), tự hủy đơn chuyển khoản quá hạn, chế độ dự phòng ngoại tuyến (`ExternalApis__OfflineMode`). | Đã làm cho rủi ro chính; chưa kiểm thử tải và chưa chạy trên host thật |
| 9 | **Đảm bảo tuân thủ hợp đồng, quy định, luật pháp, tiêu chuẩn** | Có header bảo mật cơ bản (`X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy`, `Permissions-Policy`) và liệt kê giấy phép thư viện ở `Docs/CREDITS.md`. Tuy nhiên **chưa hoàn tất**: chưa xác minh bản quyền `wwwroot/models/model.glb` và một số ảnh/script cũ, chưa cấu hình Content-Security-Policy, chưa kiểm toán trợ năng đầy đủ. | Chưa làm đủ |

---

## 2. Quy trình kiểm thử của dự án

Dựa trên chu trình STLC (bài tham khảo Viblo) và quy ước làm việc trong `CONTRIBUTING.md`, quy trình kiểm thử của BaSau Bags gồm 5 bước chính khép kín qua kiểm thử hồi quy:

```mermaid
flowchart TD
    A["1. Lập kế hoạch (TESTPLAN, VALIDATION_MATRIX)"] --> B["2. Thiết kế ca kiểm thử (xUnit, E2E, kịch bản tay)"]
    B --> C["3. Thực hiện kiểm thử (Local, CI, chạy tay trên web)"]
    C --> D{"Phát hiện lỗi?"}
    D -- "Có" --> E["4. Báo cáo lỗi và phân mức (Issue, PR, DEMO_RUN)"]
    E --> F["5. Sửa trên nhánh riêng + thêm test hồi quy"]
    F --> C
    D -- "Không" --> G["Duyệt PR, cập nhật minh chứng và merge vào main"]
```

Ánh xạ từng giai đoạn vào hiện vật thật trong repo:

| Giai đoạn | Mục tiêu & phương pháp | Hiện vật / công cụ thật trong repo |
| :--- | :--- | :--- |
| **1. Lập kế hoạch** | Xác định phạm vi theo 14 use case, mức ưu tiên rủi ro (đồng thời, phân quyền, validate, thanh toán, ngoại tuyến) và môi trường chạy. | `Docs/TESTPLAN.md`, `Docs/VALIDATION_MATRIX.md`, `Docs/ROLE_MATRIX.md` |
| **2. Thiết kế ca kiểm thử** | Kết hợp **hộp trắng** (nhánh logic, điều kiện biên, race condition), **hộp đen** (luồng người dùng, form, status code) và **hộp xám** (HTTP kèm kiểm tra trạng thái SQL). | `DoAnLTW/DoAnLTW.Tests/` (105 tệp `.cs`), `DoAnLTW/DoAnLTW.E2E/BrowserFlows.cs`, bảng ca `WEB-01`..`WEB-13` và `DB-01` trong `Docs/TESTPLAN.md` |
| **3. Thực hiện kiểm thử** | Chạy tự động trên máy phát triển và GitHub Actions; chạy thử tay trên Chrome/LAN với ứng dụng thật và đối chiếu log/CSDL. | `dotnet test`, `.github/workflows/ci.yml`, `Docs/DEMO_RUN.md`, `Docs/KIEM_CHUNG_DICH_VU.md`, `Docs/PERFORMANCE.md` |
| **4. Báo cáo lỗi** | Ghi rõ bước tái hiện, môi trường, mã trạng thái/log và ảnh chụp minh chứng; phân mức Nghiêm trọng / Trung bình / Nhẹ. | GitHub Issues / bình luận PR, mục lỗi trong `Docs/TESTPLAN.md`, `Docs/DEMO_RUN.md`, `Docs/KIEM_CHUNG_DICH_VU.md` |
| **5. Kiểm thử hồi quy** | Mỗi lỗi sửa trên nhánh riêng phải đi kèm test hồi quy và chạy lại toàn bộ bộ test tự động qua CI trước khi merge vào `main`. | `CONTRIBUTING.md`, `.github/workflows/ci.yml`, lịch sử commit `fix(...)` kèm tệp trong `DoAnLTW.Tests/` |

---

## 3. Các tầng kiểm thử tự động hiện có

Số liệu dưới đây được đếm trực tiếp từ mã nguồn trên nhánh `main` (commit `4ceff1f`) vào ngày **16/12/2026** bằng lệnh `dotnet build DoAnLTW/DoAnLTW.sln --nologo -v quiet` và `dotnet test ... --no-build --list-tests --nologo` kết hợp quét mã nguồn (không chạy test SQL lên CSDL phát triển `QL_TuiXach`):

- **Tổng số ca kiểm thử phát hiện trong toàn solution (`DoAnLTW/DoAnLTW.sln`):** **1.438 ca** (gồm **1.422 ca** trong `DoAnLTW.Tests` và **16 ca** trong `DoAnLTW.E2E`).
- **Thuộc tính xUnit trong `DoAnLTW.Tests` (105 tệp `.cs`, gồm 4 tệp tiện ích `TestHelpers/`):** 330 `[Fact]`, 107 `[Theory]` (mở rộng bởi **516 thuộc tính `[InlineData]`** trên **504 dòng mã** — do 4 dòng đặt nhiều `[InlineData]` cùng dòng tại `Services/BagFinderTests.cs:47` và `Services/CartOrderServiceTests.cs:86, 97, 140` — cùng 9 `[MemberData]`, 0 `[ClassData]`), 73 `[SqlServerFact]`.

### Phân bổ theo tầng kiểm thử

| Tầng kiểm thử | Số ca (16/12/2026) | Phạm vi & công nghệ thật trong repo | Phụ thuộc môi trường |
| :--- | ---: | :--- | :--- |
| **1. Unit test (InMemory & Mock)** | **1.303** | Kiểm tra service, controller, admin, middleware (`WebP`, `ForwardedHeaders`), `ViewComponents`, `ViewModels`, guard chatbot, VietQR, tính giá/khuyến mãi bằng xUnit, Moq và EF Core InMemory. | Chỉ cần .NET SDK 10 (ứng dụng nhắm `net8.0`, dự án test nhắm `net10.0`) |
| **2. Integration test HTTP (`WebApplicationFactory`)** | **44** | 29 phương thức test trong 8 tệp (`DemoQuickLoginTests.cs`, `HttpPagesTests.cs`, `OrderTrackingRedirectTests.cs`, `PermissionRevocationTests.cs`, `WarrantyPageTests.cs`, `GeoProxyTests.cs`, `PendingPaymentExpiryTests.cs`, `P32ValidationAuditFixTests.cs`). Kiểm tra pipeline HTTP thật (routing, cookie auth, thu hồi quyền, antiforgery, rate limit, trang lỗi 400/404/405). **Lưu ý sau khi grep:** cả 8 tệp đều thay `DbContext_TuiXach` sang **EF Core InMemory**, chưa dùng SQL Server LocalDB. | Không cần SQL Server; chạy trong bộ nhớ cùng `DoAnLTW.Tests` |
| **3. Integration & Concurrency test trên SQL Server thật** | **75** | 21 tệp trong `DoAnLTW.Tests/` dùng `SqlServerRaceDb` tạo DB tạm `BaSau_Race_*` hoặc `BaSau_StockTest_*` rồi tự xóa (73 `[SqlServerFact]` + 2 `[Fact]` trong `StockLedgerSqlServerTests.cs`). Gồm **69 ca đồng thời / sổ tồn kho / toàn vẹn dữ liệu** (`ConcurrentCheckoutSqlServerTests`, `OrderRaceSqlServerTests`, `ExpiryRaceSqlServerTests`, `ClassicConcurrencySqlServerTests`, `DataIntegrityRaceSqlServerTests`, `BankWebhookSqlServerRaceTests`, `StockLedgerCancelSqlServerTests`, `StockLedgerSqlServerTests`, `StockLedgerTwoOrdersSqlServerTests`, `AccountProfileRaceSqlServerTests`, `PromotionLimitTests`, `ResetTokenRaceTests`, `EmailVerificationTests`, `OrderTimelineTests`, `P32ValidationAuditFixTests`) và **6 ca migration Up/Down thật** (`DropAddressBookMigrationTests`, `DropApiCacheAndNgayLeMigrationTests`, `DropCustomDesignMigrationTests`, `DropTradeInMigrationTests`, `MaXacThucMigrationTests`, `MergeBagSpecsMigrationTests`). | Cần SQL Server / LocalDB và biến `BASAU_TEST_SQLSERVER_MASTER`; nếu thiếu, 73 ca `[SqlServerFact]` bị bỏ qua (`skipped`) và 2 ca `StockLedgerSqlServerTests` thoát sớm |
| **4. E2E trình duyệt (Playwright)** | **16** | `DoAnLTW/DoAnLTW.E2E/BrowserFlows.cs` (16 `[E2EFact]`) + `AppFixture.cs`. Khởi chạy `DoAnLTW.dll` trên Kestrel cục bộ, dùng LocalDB tạm `BaSau_E2E_<guid>` và Chromium headless; tự chụp ảnh lỗi vào `TestResults/e2e/`. | Cần Chromium (`playwright.ps1 install chromium`), `BASAU_TEST_SQLSERVER_MASTER`, `BASAU_E2E=1` (và `BASAU_E2E_REQUIRED=1` để cấm skip) |
| **5. Pipeline CI (`.github/workflows/ci.yml`)** | **2 job** | Chạy trên `windows-2022` khi `push` vào `main`, `pull_request` hoặc `workflow_dispatch`. Job `build-and-test`: tạo LocalDB tạm `BaSauCI<run_id>`, restore, build Release, chạy `dotnet test DoAnLTW/DoAnLTW.sln`, tải artifact `TestResults/ci.trx`. Job `e2e`: đặt `BASAU_E2E=1`, `BASAU_E2E_REQUIRED=1`, tạo LocalDB `BaSauE2E<run_id>`, cài Chromium, chạy `DoAnLTW.E2E`, **bắt buộc `executed >= 10` và `skipped == 0`** từ `TestResults/e2e.trx`, tải ảnh nếu lỗi. | Tự động trên GitHub Actions |

### Phân bổ số tệp và số ca trong `DoAnLTW/DoAnLTW.Tests/` (16/12/2026)

| Thư mục | Số tệp `.cs` | Số ca test | Nội dung chính |
| :--- | ---: | ---: | :--- |
| `Services/` | 69 | 1.225 | Nghiệp vụ đơn hàng, giỏ, giá, khuyến mãi, tồn kho, bảo hành, chatbot, cache, VietQR, geo, validate, đồng thời và migration SQL Server |
| `Controllers/` | 17 | 84 | Validation tài khoản, auth boundary, antiforgery, trang lỗi HTTP, QR/quét đơn (`ScanOrderTests.cs`), thu hồi quyền, `/demo`, `/Warranty` |
| `Admin/` | 10 | 59 | CRUD danh mục, sản phẩm, đơn hàng, thống kê/CSV, phân quyền nhân viên/VIP, rà soát tràn số/đầu vào |
| `ViewModels/` | 1 | 31 | Ràng buộc DataAnnotations trên ViewModel |
| `Middleware/` | 2 | 15 | Đàm phán ảnh WebP và cấu hình `ForwardedHeaders` |
| `ViewComponents/` | 1 | 5 | Thành phần giao diện dùng lại |
| Thư mục gốc `DoAnLTW.Tests/` | 1 | 3 | `StockLedgerTwoOrdersSqlServerTests.cs` (hai đơn cùng túi trong một lượt `SaveChanges`) |
| `TestHelpers/` | 4 | 0 | Tiện ích tạo DB tạm SQL Server (`SqlServerRaceDb.cs`) và đồng hồ giả (`MutableClock.cs`) |
| **Tổng `DoAnLTW.Tests`** | **105** | **1.422** | Cộng thêm **16 ca** ở `DoAnLTW.E2E` = **1.438 ca toàn solution** |

### Cách chạy từng tầng (PowerShell tại thư mục gốc repo)

```powershell
# 1. Tầng Unit + WebApplicationFactory (bỏ qua 73 ca [SqlServerFact] và 16 ca E2E)
dotnet test DoAnLTW/DoAnLTW.Tests/DoAnLTW.Tests.csproj --nologo

# 2. Tầng SQL Server thật (đồng thời + sổ kho + migration, tạo/xóa DB tạm trên LocalDB)
$env:BASAU_TEST_SQLSERVER_MASTER = 'Server=(localdb)\MSSQLLocalDB;Database=master;Integrated Security=true;TrustServerCertificate=true'
dotnet test DoAnLTW/DoAnLTW.Tests/DoAnLTW.Tests.csproj --nologo

# Chỉ lọc các ca đồng thời/migration SQL Server
dotnet test DoAnLTW/DoAnLTW.Tests/DoAnLTW.Tests.csproj --filter "FullyQualifiedName~SqlServer|FullyQualifiedName~MigrationTests|FullyQualifiedName~PromotionLimitTests|FullyQualifiedName~ResetTokenRaceTests" --nologo

# 3. Tầng E2E Playwright (chỉ cần cài Chromium một lần sau khi build)
dotnet build DoAnLTW/DoAnLTW.sln --configuration Release --nologo
./DoAnLTW/DoAnLTW.E2E/bin/Release/net10.0/playwright.ps1 install chromium
$env:BASAU_TEST_SQLSERVER_MASTER = 'Server=(localdb)\MSSQLLocalDB;Database=master;Integrated Security=true;TrustServerCertificate=true'
$env:BASAU_E2E = '1'
$env:BASAU_E2E_REQUIRED = '1'
dotnet test DoAnLTW/DoAnLTW.E2E/DoAnLTW.E2E.csproj --configuration Release --no-build --nologo

# 4. Đếm lại danh sách ca kiểm thử và thuộc tính xUnit mà không chạy SQL Server thật
dotnet build DoAnLTW/DoAnLTW.sln --nologo -v quiet
dotnet test DoAnLTW/DoAnLTW.Tests/DoAnLTW.Tests.csproj --no-build --list-tests --nologo
dotnet test DoAnLTW/DoAnLTW.E2E/DoAnLTW.E2E.csproj --no-build --list-tests --nologo

# Đếm thuộc tính xUnit (dùng -AllMatches để không sót dòng có nhiều [InlineData])
$f = Get-ChildItem -Recurse DoAnLTW\DoAnLTW.Tests -Filter *.cs | Where-Object { $_.FullName -notmatch '\\(bin|obj)\\' }
'Fact','Theory','SqlServerFact','InlineData','MemberData','ClassData' | ForEach-Object {
  $m = Select-String -Path $f -Pattern "\[$_\b" -AllMatches
  "{0}: {1} thuộc tính ({2} dòng)" -f $_, (($m | ForEach-Object { $_.Matches.Count } | Measure-Object -Sum).Sum), $m.Count
}
```

---

## 4. Giới hạn của unit test

Unit test phản hồi nhanh nhưng có các giới hạn bản chất mà nhóm phải nắm rõ khi đánh giá chất lượng:

- **Không chứng minh phần mềm hết lỗi:** nguyên tắc cơ bản của kiểm thử là chỉ chứng minh được sự tồn tại của lỗi trong các ca đã kiểm, không bao giờ chứng minh phần mềm hoàn toàn không còn lỗi.
- **Không thay thế môi trường thật:** EF Core InMemory (dùng trong 1.303 unit test và 44 test `WebApplicationFactory`) không thi hành khóa giao dịch `Serializable`, `RowVersion`, `CHECK constraint`, chỉ mục lọc duy nhất hay hành vi khóa trang như SQL Server thật.
- **Phụ thuộc giả định của người viết test:** nếu lập trình viên (hoặc công cụ AI hỗ trợ viết test) hiểu lệch yêu cầu nghiệp vụ, cả mã và test đều khớp cùng giả định sai nên test vẫn xanh.
- **Mock/stub khác hành vi thật:** đối tượng giả thường trả phản hồi sạch, không phản ánh timeout mạng, giới hạn tốc độ thực, chứng chỉ TLS lỗi hay thay đổi cấu trúc JSON từ bên thứ ba.
- **Không bắt được lỗi giao diện, cảm nhận và thiết bị:** không phát hiện chữ tràn, lệch nút trên màn hình cảm ứng, luồng khó hiểu hay xung đột CSS/JS trên trình duyệt di động.
- **Dữ liệu test khác dữ liệu thật:** dữ liệu mẫu nhỏ, sạch; chưa phản ánh tên dài, ký tự lạ, ảnh lớn, lịch sử hàng nghìn đơn hay thao tác bất thường của người dùng.
- **Số lượng test không đồng nghĩa chất lượng:** 1.422 ca test vẫn có thể lọt lỗi nếu phủ trùng lặp hoặc chỉ kiểm nhánh thuận mà bỏ sót biên nghiệp vụ.

### Ví dụ cụ thể trong repo đang giả lập thay cho hệ thống thật

| Thành phần | Cách mã/test đang giả lập trong repo | Điều chưa kiểm chứng được |
| :--- | :--- | :--- |
| **Webhook ngân hàng** | `DoAnLTW/DoAnLTW/Areas/Admin/Controllers/BankTransactionsController.cs` có action `SimulateDev` (chỉ chạy ở Development) tự dựng JSON và ký HMAC nội bộ gọi `IBankWebhookService.ProcessSignedAsync`; `scripts/simulate-webhook.ps1` và `BankWebhookTests.cs` tự gửi payload giả. | Định dạng payload thật, độ trễ/gửi lặp và cơ chế chữ ký của ngân hàng hoặc cổng thanh toán thật. |
| **Email SMTP** | `AccountTests.cs` dùng `Mock<IEmailService>`; `OrderPaymentTests.cs`, `CartOrderServiceTests.cs`, `EmailVerificationTests.cs`, `BankWebhookTests.cs` dùng `Mock.Of<IOrderEmailQueue>()`. Ở `EmailService.cs`, khi `EmailSettings:AppPassword` rỗng thì hệ thống bỏ qua gửi thư thật. | Xác thực App Password Gmail/SMTP, TLS/STARTTLS, thư rơi vào spam hoặc hiển thị HTML trên ứng dụng mail thật. |
| **API ngoài & Chatbot AI** | `BannerImageApiTests.cs`, `EventPromotionTests.cs`, `GeoProxyTests.cs`, `NgayLeCacheTests.cs` dùng `HttpMessageHandler` giả thay cho Pixabay, Tallyfy, Nominatim/OSM. Các test chatbot (`ChatConstrainedGenerationTests.cs`, `ChatbotLlmCacheTests.cs`) dùng `Mock<IChatModelClient>` thay cho Groq/OpenRouter. | Chất lượng câu trả lời LLM thật, giới hạn hạn mức API thật, DNS và hành vi khi nhà cung cấp đổi schema. |
| **Thời gian hệ thống** | `AdminStatsServiceTests.cs`, `PendingPaymentExpiryTests.cs`, `ReviewServiceTests.cs`, `ApiCacheServiceTests.cs` dùng `MutableClock` / `FixedTimeProvider`. | Lệch đồng hồ máy chủ, múi giờ máy host khác máy phát triển khi chạy dịch vụ nền dài ngày. |
| **Camera quét mã QR** | `Controllers/ScanOrderTests.cs` và `ScanOrderController.ParseOrderId` chỉ kiểm tra sinh ảnh PNG (`/Orders/OrderQr/{id}`) và tách chuỗi `DH...`/URL; `BrowserFlows.OrderAndAdminStatus` chỉ kiểm `typeof Html5QrcodeScanner === 'function'` và gõ tay mã đơn vào `#scan-order-code`. | Cấp quyền camera trình duyệt (yêu cầu HTTPS trừ localhost), lấy nét, ánh sáng thực tế và đọc QR in trên giấy. |

---

## 5. Giới hạn của CI (`.github/workflows/ci.yml`)

Pipeline CI giúp chặn lỗi hồi quy sớm nhưng **không phải bảo chứng toàn diện**:

- **Môi trường runner sạch, khác host triển khai:** chạy trên `windows-2022` với LocalDB tạm (`BaSauCI*`, `BaSauE2E*`), không chạy trên IIS/Somee, không có reverse proxy, DNS công khai hay chứng chỉ HTTPS thật.
- **Thiếu toàn bộ tích hợp ngoài và phần cứng:** không có SMTP thật, không có ngân hàng/VietQR thật, không có khóa AI Groq/OpenRouter thật, không có camera thật và không có thiết bị di động thật (chỉ chạy Chromium headless trên Windows, không có Safari iOS hay Chrome Android).
- **Không kiểm thử tải (load/stress):** CI chạy đơn máy, không đo khả năng chịu tải nhiều phiên đồng thời qua mạng thật.
- **CI xanh không đồng nghĩa đúng nghiệp vụ:** nếu thiếu test cho một quy tắc nghiệp vụ hoặc giao diện xấu/khó dùng, CI vẫn báo xanh.
- **Không thay thế duyệt mã (PR review):** CI không kiểm tra độ dễ đọc, thiết kế hay sai sót logic chưa có test; vẫn cần thành viên review (hoặc kết hợp bot review như kami trên Orca rồi người thật chốt trước khi gộp, xem `CONTRIBUTING.md` và `Docs/CREDITS.md`).
- **Không có chữ ký thời gian chứng minh người thực hiện:** log GitHub Actions là bản ghi tự động của runner (artifact hết hạn theo chu kỳ lưu trữ), không thay thế biên bản xác nhận của thành viên nhóm.

### Danh sách 16 luồng E2E hiện có (`DoAnLTW/DoAnLTW.E2E/BrowserFlows.cs`)

| # | Tên ca E2E | Phạm vi đã phủ |
| :-: | :--- | :--- |
| 1 | `DemoCustomerLogin` | Đăng nhập nhanh khách hàng tại `/demo`, kiểm tra hồ sơ và bị chặn `/Admin` (`AccessDenied`) |
| 2 | `DemoAdminLogin` | Đăng nhập nhanh quản trị viên tại `/demo`, chuyển vào `/Admin` |
| 3 | `AdminOrderCsvButtonAtMobileAndDesktop` | Nút xuất CSV đơn hàng hiển thị ở 390 px & 1280 px, giữ bộ lọc `trangThai`; chặn khách thường |
| 4 | `RemovedCustomDesignCustomerRouteAndHeader` | Route `/CustomDesign` đã gỡ trả 404 và không còn liên kết trên header |
| 5 | `HomeAndCatalog` | Mở `/` và `/Catalog`, kiểm tra tiêu đề và bộ đếm kết quả |
| 6 | `SearchAndFilter` | Tìm kiếm kết hợp lọc loại túi trên `/Catalog?q=ELLY&category=Balo` |
| 7 | `RegistrationValidationAndSuccess` | Kiểm tra lỗi SĐT ở `/Account/Register`, sau đó đăng ký tài khoản mới thành công |
| 8 | `WrongPasswordShowsError` | Nhập sai mật khẩu ở `/Account/Login` hiện đúng thông báo lỗi |
| 9 | `CompareTwoBags` | Thêm hai túi vào `/Catalog/Compare` và hiển thị ảnh so sánh |
| 10 | `CustomerCannotEnterAdmin` | Khách đăng nhập mở `/Admin` bị chuyển tới `AccessDenied` |
| 11 | `OrderAndAdminStatus` | Đặt COD, kiểm tra miễn phí ship, phiếu in `/Orders/PrintSlip`, ảnh PNG `/Orders/OrderQr`, Admin nhập mã tại `/Admin/ScanOrder` và chuyển đơn sang `Đang giao` |
| 12 | `AdminRevenueReport` | Admin mở dashboard doanh thu `/Admin/Home` |
| 13 | `MobileMenuNoHorizontalScroll` | Menu mobile và kiểm tra không cuộn ngang ở 390×844 |
| 14 | `Friendly404` | Trang 404 thân thiện hiển thị nút *Về trang chủ* |
| 15 | `StoreSettingsAndRemovedShippingPages` | Hiển thị cấu hình cửa hàng `StoreSettings` và 404 các trang phí ship cũ |
| 16 | `AdminSupportInboxSearchAndSort` | Gửi tin SignalR từ hai khách, kiểm tra tìm kiếm không dấu/SĐT và sắp xếp tại `/Admin/SupportChat` |

*Các luồng chính chưa có E2E:* thanh toán chuyển khoản VietQR + xác nhận thanh toán, khách hủy đơn, tra cứu bảo hành `/Warranty`, đánh giá/yêu thích, chatbot trên giao diện, nhập kho `/Admin/Inventory`, cấp quyền nhân viên/VIP, chat realtime hai phía liên tục.

---

## 6. Những chỗ BẮT BUỘC cần con người kiểm thử

Các hạng mục dưới đây **không thể ủy thác hoàn toàn cho test tự động hay CI**. Cột **Người kiểm / Ngày** và **Kết quả** để trống theo quy ước **`NHÓM ĐIỀN`** — tuyệt đối không điền kết quả giả khi chưa chạy thực tế.

| Hạng mục | Vì sao máy không làm được | Cách làm | Người kiểm / Ngày | Kết quả |
| :--- | :--- | :--- | :--- | :--- |
| **Quét QR mã đơn bằng camera thật (điện thoại & máy tính)** | Headless browser không có camera thật, không kiểm được xin quyền camera, lấy nét, ánh sáng và quét QR in trên giấy. | Mở `/Orders/PrintSlip/{id}` (hoặc `/Orders/OrderQr/{id}`), đăng nhập Admin/Nhân viên mở `/Admin/ScanOrder` trên điện thoại (qua `chay-lan.bat` hoặc host HTTPS) và máy tính có webcam, quét QR và thử cả tải ảnh QR. | **NHÓM ĐIỀN** | **NHÓM ĐIỀN** |
| **Gửi email thật qua SMTP** | Test mock `IEmailService`/`IOrderEmailQueue`; CI để trống `EmailSettings:AppPassword`. | Cấu hình `EmailSettings__SenderEmail`, `__AppPassword`, `__SmtpServer`, `__Port`, `__SecureSocket` cục bộ; chạy thật 3 luồng: xác minh email (`/Account/VerifyEmail`), quên mật khẩu (`/Account/ForgotPassword`) và đặt đơn mới; kiểm tra hộp thư đến/spam và `/Admin/EmailLog`. | **NHÓM ĐIỀN** | **NHÓM ĐIỀN** |
| **Thanh toán chuyển khoản VietQR / webhook hoặc đối soát thật** | Không có cổng thanh toán/API ngân hàng thật; chỉ có webhook giả lập HMAC. | Đặt đơn chuyển khoản (`/Orders/Payment/{id}`), quét ảnh VietQR (`/Orders/PaymentQr/{id}`) bằng app ngân hàng thật để kiểm tra đọc đúng STK/số tiền/nội dung (khi ghi đè `BankTransfer__*`), rồi kiểm tra Admin xác nhận thủ công hoặc webhook đúng/lệch tiền tại `/Admin/BankTransactions`. | **NHÓM ĐIỀN** | **NHÓM ĐIỀN** |
| **Giao diện trên điện thoại thật nhiều cỡ màn hình & trình duyệt** | Chromium headless 390 px không mô phỏng được bàn phím ảo, cảm ứng, thanh địa chỉ Safari iOS hay lỗi font/zoom trên máy thật. | Chạy `chay-lan.bat`, mở từ ít nhất 2 điện thoại thật (iOS Safari, Android Chrome) và desktop (Chrome, Edge) qua trang chủ, Catalog, Detail (gồm mô hình 3D `.glb`), Cart, Checkout, Admin. | **NHÓM ĐIỀN** | **NHÓM ĐIỀN** |
| **Kiểm thử khả dụng & độ dễ hiểu luồng** | Máy chỉ kiểm tra tồn tại phần tử DOM, không đánh giá được người dùng thật có hiểu thông báo lỗi và bước thao tác hay không. | Nhờ thành viên chưa viết phần đó đóng vai khách mới: chọn túi → giỏ hàng → điền & rà soát thông tin nhận hàng tại `/Orders/Checkout` → xem lịch sử `/Orders/History` → tra cứu bảo hành `/Warranty`; ghi nhận mọi bước gây bối rối. | **NHÓM ĐIỀN** | **NHÓM ĐIỀN** |
| **Chat realtime SignalR hai tab với hai vai trò** | Cần kiểm tra trải nghiệm gửi/nhận tức thì, cuộn khung chat, đồng bộ danh sách hội thoại và chuyển từ chatbot sang nhân viên giữa hai phiên thật. | Mở 2 trình duyệt (hoặc 1 thường + 1 ẩn danh): khách (`minhquan`) và nhân viên (`admin` tại `/Admin/SupportChat`), trao đổi nhiều lượt liên tiếp, thử chuyển ngữ cảnh từ chatbot, ngắt/nối lại mạng. | **NHÓM ĐIỀN** | **NHÓM ĐIỀN** |
| **In phiếu đơn / hóa đơn thật** | Máy không xem được bản in giấy/PDF thực tế (lề giấy, ngắt trang, độ nét mã QR, ẩn giá khi chọn đơn quà tặng). | Mở `/Orders/PrintSlip/{id}` và `/Admin/AdminOrder/PrintSlip/{id}` (cả đơn thường và đơn quà tặng có `AnGiaTrenPhieu`), bấm `Ctrl+P` xuất PDF hoặc in giấy A4/A5, kiểm tra bố cục và quét thử QR trên bản in. | **NHÓM ĐIỀN** | **NHÓM ĐIỀN** |
| **Triển khai host thật & kiểm tra HTTPS/biến môi trường/bí mật** | CI không tự deploy lên Somee/IIS; nhóm đã triển khai thủ công và kiểm chứng live tại https://nhom11-tuixach.somee.com/ ngày 17/12/2026. | Triển khai theo `Docs/DEPLOY.md`; kiểm tra HTTPS, `ForwardedHeaders`, tạo DB bằng script migration, xác nhận `/swagger` và `/demo` trả 404 ở Production, không lộ bí mật hay stack trace. | **NHÓM ĐIỀN** | **NHÓM ĐIỀN** |
| **Chatbot AI với khóa API thật** | Mọi test và biên bản demo đều chưa cấu hình khóa Groq/OpenRouter nên chỉ chạy nhánh dự phòng CSDL. | Đặt `Chatbot__Groq__ApiKey` hoặc `Chatbot__OpenRouter__ApiKey` trong môi trường cục bộ/staging, hỏi 10–15 câu mua túi, hỏi câu ngoài phạm vi và prompt injection; đánh giá câu trả lời tự nhiên, đúng giá/tồn kho và không bịa thông tin. | **NHÓM ĐIỀN** | **NHÓM ĐIỀN** |
| **Bản quyền ảnh & mô hình 3D** | Công cụ tự động không xác minh được quyền sử dụng pháp lý của tệp nhị phân. | Đối chiếu nguồn gốc và giấy phép của `wwwroot/models/model.glb`, ảnh sản phẩm trong `wwwroot/images/` và banner trong `Data/SeedImages/holidays/`, cập nhật vào `Docs/CREDITS.md` (hoặc thay tài nguyên hợp lệ). | **NHÓM ĐIỀN** | **NHÓM ĐIỀN** |
| **Nội dung pháp lý & chính sách hiển thị đúng** | Máy không đánh giá được tính chính xác, nhất quán về chính sách bán hàng, bảo hành và ghi công giấy phép. | Rà soát thông tin cửa hàng (`StoreSettings`), chính sách miễn phí giao hàng, nội dung thẻ bảo hành điện tử (`DoAnLTW/DoAnLTW/Views/Shared/_OrderCard.cshtml`, `/Warranty`), ghi công OpenStreetMap và danh sách giấy phép trong `Docs/CREDITS.md`. | **NHÓM ĐIỀN** | **NHÓM ĐIỀN** |
| **Kiểm thử thăm dò (exploratory) & kịch bản demo 3 tình huống giao hàng** | Cần tư duy thử nghiệm tự do và kiểm tra cách vận hành xử lý các ngoại lệ ngoài luồng chuẩn. | Thử thao tác bất thường (bấm Back, mở nhiều tab, nhập dữ liệu lạ) và chạy 3 tình huống giao hàng demo: **(1)** giao thành công (`Chờ duyệt → Đang giao → Hoàn tất`, kiểm tra thanh toán COD và mở quyền đánh giá/bảo hành); **(2)** giao thất bại nhiều lần phải hủy đơn hoàn kho (`Đang giao → Đã hủy`, kiểm tra cộng lại tồn kho & sổ kho); **(3)** đối chiếu tình huống hãng vận chuyển làm mất hàng không hoàn kho (*lưu ý trên `main` hiện chỉ có 4 trạng thái và mọi chuyển sang `Đã hủy` đều tự động hoàn tồn kho — cần ghi nhận cách xử lý kho thực tế hoặc kiểm tra lại nếu trạng thái riêng được merge sau này*). | **NHÓM ĐIỀN** | **NHÓM ĐIỀN** |

---

## 7. Mẫu ghi nhận kiểm thử thủ công

Nhóm điền trực tiếp vào bảng trống bên dưới cho mỗi đợt kiểm thử thủ công trước khi chốt bản nộp. Ảnh chụp bằng chứng lưu trong `Docs/minh-chung/` và dẫn liên kết tương đối (ví dụ `minh-chung/ten-anh.png`).

| Mã ca | Mô tả | Các bước thực hiện | Kết quả mong đợi | Kết quả thực tế | Đạt/Không | Người test | Ngày | Ảnh bằng chứng (liên kết) |
| :--- | :--- | :--- | :--- | :--- | :---: | :--- | :--- | :--- |
| TC-01 | | | | | | | | |
| TC-02 | | | | | | | | |
| TC-03 | | | | | | | | |
| TC-04 | | | | | | | | |
| TC-05 | | | | | | | | |
| TC-06 | | | | | | | | |
| TC-07 | | | | | | | | |
| TC-08 | | | | | | | | |

---

## 8. Quy trình xử lý lỗi

Khi phát hiện lỗi trong kiểm thử tự động, kiểm thử thủ công hoặc rà soát mã, nhóm xử lý theo 7 bước:

1. **Ghi nhận lỗi:** mô tả ngắn gọn hiện tượng, đường dẫn/chức năng, dữ liệu đầu vào, các bước tái hiện, kết quả thực tế so với mong đợi, kèm log hoặc ảnh chụp.
2. **Phân loại mức độ:**
   - **Nghiêm trọng (High):** sai tiền/tồn kho, lỗi bảo mật/IDOR/phân quyền, lỗi `500` ở luồng chính, hỏng dữ liệu hoặc chặn đặt hàng.
   - **Trung bình (Medium):** sai thông báo validate, lỗi hiển thị ảnh hưởng thao tác, sai trạng thái phụ, thiếu bảo vệ bấm đúp.
   - **Nhẹ (Low):** lỗi thẩm mỹ nhỏ, tràn chữ nhẹ ở độ rộng hiếm gặp, thông báo chưa mượt nhưng không cản trở nghiệp vụ.
3. **Tạo nhánh riêng từ `main`:** đặt tên theo chủ đề (ví dụ `fix/<mo-ta-ngan>` hoặc `<user>/<topic>` theo `CONTRIBUTING.md`).
4. **Sửa lỗi và bổ sung test hồi quy:** sửa đúng nguyên nhân gốc và viết tối thiểu một ca test tự động tái hiện lỗi đó (unit test, SQL Server concurrency test hoặc E2E tùy bản chất lỗi) để lỗi không quay lại.
5. **Đảm bảo CI xanh:** chạy `dotnet test` cục bộ và kiểm tra cả hai job `build-and-test` và `e2e` trên `.github/workflows/ci.yml` đều đạt.
6. **Mở PR và duyệt mã:** mô tả nguyên nhân lỗi, cách sửa, bằng chứng chạy test và các phần chưa kiểm được; thành viên nhóm (và bot review nếu bật) xem lại thay đổi.
7. **Merge vào `main`:** gộp PR sau khi hết xung đột và các kiểm tra bắt buộc đều đạt.

### Ví dụ thực tế gần đây có test hồi quy trong lịch sử Git

| Commit (PR) | Ngày | Lỗi đã sửa | Test hồi quy được thêm |
| :--- | :--- | :--- | :--- |
| `4ceff1f` (PR #122) | 16/12/2026 | Nhiều khe hở validate đầu vào (trả góp, giới hạn 100 dòng nhập kho, `RowVersion` sản phẩm, ngày/giới hạn khuyến mãi, tuổi/ngày sinh, `OccurredAt` webhook, `CatalogService` sort/filter). | Thêm `Services/P32ValidationAuditFixTests.cs` (37 ca xUnit gồm cả `WebApplicationFactory` và `[SqlServerFact]`) và cập nhật `AdminProductTests.cs`. |
| `fbfee71` (PR #120) | 16/12/2026 | Tra cứu bảo hành chưa chuẩn hóa SĐT dạng `+84`/`84` (gồm cả số `0` thừa sau tiền tố) và chưa giải thích rõ điều kiện bảo hành. | Thêm `PhoneNumberTests.cs`, `WarrantyPageTests.cs`, mở rộng `OrderTrackingTests.cs` và `WarrantyTests.cs`. |
| `bb02c17` (PR #78) | 13/12/2026 | Số thập phân quá lớn ở form Admin, ngày lọc cực biên (`0001`/`9999`) và `amount` vượt cột ở webhook gây lỗi `500`; thiếu trần/rate limit ở một số endpoint auth. | Thêm `AdminOverflowBoundaryTests.cs`, `AdminInputBoundaryTests.cs`, `AuthBoundaryTests.cs`, `PostAntiforgeryAuditTests.cs` và mở rộng `BankWebhookTests.cs`. |

### Nguyên tắc ghi nhận trước khi chốt bản nộp

- Không công bố "đã test" cho các ca chưa chạy hoặc bị `skipped` do thiếu `BASAU_TEST_SQLSERVER_MASTER` hoặc thiếu `BASAU_E2E=1`.
- Mọi kết quả thử tay ở mục 6 và mẫu mục 7 phải có tên người thực hiện, ngày chạy và ảnh chụp thật lưu trong `Docs/minh-chung/`; ô chưa chạy giữ nguyên **`NHÓM ĐIỀN`** hoặc để trống.
- Không sửa hoặc chạy test trực tiếp lên cơ sở dữ liệu phát triển `QL_TuiXach`; các bộ test SQL Server và E2E phải luôn chạy qua cơ sở dữ liệu tạm và dọn sạch sau khi kết thúc.

---

## 9. Hạn chế đã biết

Tổng hợp ngắn gọn các điểm chưa kiểm chứng trên hệ thống sống và giới hạn hiện tại (đồng bộ với `README.md` mục *Phạm vi và giới hạn*, `Docs/KIEM_CHUNG_DICH_VU.md`, `Docs/DEMO_RUN.md` và `Docs/TESTPLAN.md`):

- **Trạng thái triển khai và đo trên host thật:** đã deploy live lên https://nhom11-tuixach.somee.com/ ngày 17/12/2026 (trang đăng nhập đo DevTools trên Somee đạt `Finish: 382 ms`); bảng đo chi tiết trong `Docs/PERFORMANCE.md` đo trên localhost bản Release.
- **Thanh toán và vận chuyển là mô phỏng:** không tích hợp cổng thanh toán hay API ngân hàng thật (VietQR sinh ở server, đối soát thủ công hoặc bằng webhook mô phỏng); không tích hợp API đơn vị vận chuyển bên thứ ba.
- **Dịch vụ bên ngoài chưa kiểm chứng đủ khi có mạng/khóa thật:** Gmail SMTP đã gửi thư thử thành công ngày 17/12/2026 nhưng chưa thử trên host; chatbot chưa thử khóa API thật của Groq/OpenRouter (chỉ mới thấy nhánh dự phòng CSDL); ảnh Pixabay có khóa chưa thử; Nominatim/OSM bị chặn DNS trên máy thử trong biên bản `Docs/KIEM_CHUNG_DICH_VU.md`.
- **Thời gian thực & chịu tải:** SignalR mới kiểm qua WebSocket cục bộ và test, chưa thử nhiều người dùng thật qua domain/HTTPS; chưa có kiểm thử tải.
- **Pháp lý & tài nguyên:** nguồn gốc và giấy phép của mô hình 3D `wwwroot/models/model.glb`, một số ảnh trong `wwwroot` và script cũ trong `wwwroot/js` còn cần nhóm xác minh (`Docs/CREDITS.md`).
- **Hạn chế kỹ thuật/giao diện nhỏ còn lại:** chưa cấu hình Content-Security-Policy; chưa tự gắn `aria-invalid`/`aria-describedby` khi form lỗi; `form-guard.js` tự mở khóa nút gửi sau 8 giây; trang `/Admin/ScanOrder` nạp `html5-qrcode` từ tệp cục bộ; camera vẫn cần HTTPS hoặc localhost.
