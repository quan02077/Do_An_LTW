# Ngữ cảnh dự án cho Antigravity (đọc file này, KHÔNG quét lại toàn repo)

Shop túi xách BaSau: ASP.NET Core 8 MVC + EF Core 8 + SQL Server. Giao diện và comment tiếng Việt. Trả lời bằng tiếng Việt.

## Bố cục (solution tại `DoAnLTW/DoAnLTW.sln`, có thêm `.slnx` nên luôn chỉ rõ `.sln` khi chạy dotnet)
- `DoAnLTW/DoAnLTW/` app chính (net8.0): `Controllers/`, `Areas/Admin/Controllers/`, `Services/`, `Models/`, `ViewModels/`, `ViewComponents/`, `Views/`, `Migrations/`, `wwwroot/js`, `Hubs/` (SignalR chat).
- `DoAnLTW/DoAnLTW.Tests/` xUnit + Moq + EF InMemory (net10.0). Test nằm ở `Services/`, `Controllers/`, `Admin/`, `ViewComponents/`.
- `Docs/ROLE_MATRIX.md` (phân quyền), `Docs/TESTPLAN.md`. Bỏ qua `DoAnWeb/`, `admin4/` (mã cũ).
- DI đăng ký trong `Program.cs`. `TimeProvider` đã đăng ký singleton.

## Miền nghiệp vụ cần biết
- Giá: `Services/ProductPricingService.cs` (`GetPrice`). Khuyến mãi `KhuyenMai` (tenKM, phanTramGiam, ngayBatDau/ngayKetThuc tính theo NGÀY nguyên, ngayKetThuc bao gồm cả ngày đó, trangThai, maGiamGia).
- Flash sale: `Services/CatalogService.cs` (`GetFlashSaleAsync`), `Controllers/FlashSaleController.cs`.
- Banner khuyến mãi: `Services/PromotionBannerService.cs`; lịch sale: `Services/SaleCalendarService.cs`.
- Ngày lễ: `VietnamHolidayService.cs` + cache DB `Models/NgayLe.cs` + tác vụ nền `NgayLeSyncService.cs` (migration `AddNgayLeCache`).
- Đặt hàng: `OrderService.cs`. Chatbot: `Services/Chatbot/`. Chat hỗ trợ: `SupportChatService.cs`.
- Quy ước thời gian: dùng giờ Việt Nam = `timeProvider.GetUtcNow().ToOffset(TimeSpan.FromHours(7))`. KHÔNG dùng `DateTime.Now`/`DateTime.Today` trong code mới.

## Lệnh
- Test (app thường đang chạy và khoá `bin/`, nên build ra thư mục tạm):
  `dotnet test DoAnLTW/DoAnLTW.Tests/DoAnLTW.Tests.csproj -p:UseAppHost=false -o %TEMP%\qa-out`
  Hiện tại: 214 test, tất cả pass. Không để test hỏng sau khi sửa.
- Không chạy `dotnet ef database update` khi chưa được yêu cầu.

## Luật làm việc
1. Mặc định chỉ đọc/review. Chỉ sửa file khi task nói rõ, và chỉ trong phạm vi file task nêu.
2. Không commit, không push, không đổi nhánh. Không đụng `DoAnLTW/DoAnLTW/appsettings.json` (chứa chuỗi kết nối LocalDB riêng của máy chưa commit) và không in/ghi bí mật (AppPassword, ApiKey nằm ở user-secrets/.env).
3. Không tắt tiến trình `DoAnLTW.exe` đang chạy.
4. Báo cáo ngắn: `file:dòng`, kịch bản lỗi cụ thể, mức độ. Không liệt kê điều chưa kiểm chứng.

## Phân công model/hạn mức
- Codex: model `gpt-6-sol`.
- Claude: Sonnet 5.5 trở xuống.
- Antigravity: tuỳ chọn, ưu tiên tiết kiệm hạn mức (đọc file trong danh sách này trước, không quét cả repo).

## Backlog đã được Claude duyệt (đối chiếu code ngày 2026-12-03)
Làm theo thứ tự. Mỗi mục kèm test.
1. [Cao] Múi giờ không nhất quán. `CatalogService.cs:241` (`DateTime.Now`) và `ProductPricingService.cs:20-23` dùng giờ máy chủ; `PromotionBannerService`, `SaleCalendarService`, `OrderService.cs:105` dùng UTC+7. Sửa: `ProductPricingService` và `CatalogService` nhận `TimeProvider` (tham số tuỳ chọn, mặc định `TimeProvider.System`, để test cũ `new ProductPricingService()` vẫn biên dịch) và quy về UTC+7.
2. [Cao] `CatalogService.GetFlashSaleAsync` (dòng ~243-266): chiến dịch chỉ lọc `trangThai` nên hết hạn vẫn hiện; sản phẩm lấy mọi `maKM != null`. Sửa: chỉ giữ chiến dịch trangThai và ngayKetThuc >= hôm nay; sản phẩm chỉ lấy của chiến dịch đang diễn ra (ngayBatDau <= hôm nay).
3. [Trung bình] Sản phẩm `soLuong == 0` vẫn nằm trong Flash Sale (dòng ~255, 287). Quyết định: ẩn khỏi danh sách (hoặc hiện nhãn hết hàng nếu giao diện đã có).
4. [Trung bình] `SaleCalendarService.cs:52-62` cắt `Take(6)` trước khi ghép chiến dịch nên ưu đãi ở ngày sự kiện thứ 7+ bị ẩn. Sửa: chọn sự kiện có chiến dịch trước rồi mới cắt, hoặc nêu rõ quy tắc chọn.
5. [Thấp] Banner so sánh theo ngày nguyên (`PromotionBannerService.cs:59-69`) là CHỦ ĐÍCH, khớp `ProductPricingService`. Không đổi trừ khi chủ dự án yêu cầu giờ chính xác.
6. [Test thiếu] `GetFlashSaleAsync` (đang diễn ra/sắp tới/hết hạn/tắt, tồn 0, `kmId` không tồn tại, dữ liệu rỗng), biên ngày + UTC+7 (23:59/00:00), `PromotionBannerService.GetAsync`/`SaleCalendarService.GetAsync` tích hợp, chiết khấu 0/100 và làm tròn.

## Quy trình nối tiếp (một nhánh duy nhất `fix/flashsale-ngayle`, làm tuần tự, không làm song song)
1. Codex (`gpt-6-sol`) làm: mục 1, 2, 3, 4, 6, A9, A8. Commit trên nhánh khi test xanh. File: `CatalogService.cs`, `ProductPricingService.cs`, `SaleCalendarService.cs`, `PromotionBannerService.cs`, `VietnamHolidayService.cs` + test.
2. Antigravity làm SAU KHI Codex xong: A1, A2, A3, A4, A5, A6, A7. Làm tiếp trên cùng worktree/nhánh, `git pull`/`git log` xem commit của Codex trước, KHÔNG sửa lại file của Codex. File: `NgayLeSyncService.cs`, `promotion-banner.js`, `sale-calendar.js`, `Views/FlashSale/Index.cshtml`, `Views/Home/Partials/_FlashSaleBanner.cshtml`, `Areas/Admin/Views/Promotion/Add.cshtml`, `NgayLeCacheTests.cs`.
3. Claude subagent duyệt diff cuối, sửa lỗi nhỏ nếu có. Không ai tự merge vào `main`.
Mỗi agent: commit riêng, thông điệp tiếng Việt kiểu `fix(flashsale): ...`, KHÔNG push. Sau cùng chạy lại toàn bộ test.

## Backlog của Antigravity (Claude đã duyệt, đối chiếu code 2026-12-03)
Làm theo thứ tự, mỗi mục kèm test nếu là C#.
A1. [Cao] `NgayLeSyncService.UpsertAsync` (~dòng 125-169) không xoá dòng cũ của năm khi API đổi tên/dời ngày, gây trùng thẻ lịch và dropdown. Sửa: sau khi upsert, xoá các dòng `existing` của năm đó mà không còn trong danh sách API (chỉ khi API trả về danh sách không rỗng, tránh xoá sạch khi API lỗi). Test: đổi tên ngày lễ giữa hai lần sync, kiểm tra không còn bản cũ.
A2. [Cao] `ExecuteAsync` (dòng 30): `SyncCurrentAndNextYearAsync` lần đầu nằm ngoài try/catch OperationCanceledException. Đưa vào cùng khối try. Nếu bảng cache trống và lần đầu lỗi thì thử lại sau ~5 phút thay vì chờ 24 giờ. Test dừng host giữa lần sync đầu.
A3. [Trung bình] Parse JSON (dòng ~102-110): dùng `TryGetProperty` cho "date", kiểm tra `ValueKind == String`, bỏ qua từng phần tử lỗi thay vì huỷ cả năm. Dùng `CultureInfo.InvariantCulture` cho `DateOnly.TryParseExact` và `DateOnly.Parse(...).ToString("dd/MM")` ở `Views/FlashSale/Index.cshtml:44`. Test: JSON thiếu field, sai kiểu, ngày sai định dạng.
A4. [Cao-nhẹ] `promotion-banner.js`: dữ liệu đến từ API của chính app nên rủi ro thấp, nhưng gia cố rẻ: kiểm tra `data && typeof data === 'object'`; chỉ nhận `url` bắt đầu bằng `/` và không bắt đầu bằng `//` hay `/\`; `imageCreditUrl` chỉ nhận `https://`; `imageUrl` chỉ nhận `/images/` và không chứa `"`, `)`, `\`; không ghi `undefined` vào `textContent` (giữ nội dung cũ nếu thiếu field).
A5. [Trung bình] `sale-calendar.js`: kiểm tra `Array.isArray`, hiện trạng thái rỗng khi `[]`, bỏ thẻ có `date` sai định dạng hoặc `daysUntil < 0`, cùng quy tắc URL như A4, thêm cờ `refreshing` như `promotion-banner.js`.
A6. [Trung bình] `promotion-banner.js` countdown: đừng khoá `refreshedUntil` trước khi `refresh()` chạy thật; chỉ khoá sau khi fetch thành công.
A7. [Trung bình] `Areas/Admin/Views/Promotion/Add.cshtml`: dropdown 2026-2030 nhưng chỉ có dữ liệu cho năm hiện tại và năm sau. Giới hạn dropdown ở hai năm đó (tính theo giờ VN) và hiện thông báo khi không có dữ liệu; thêm `AbortController` khi đổi năm nhanh (dòng ~106-122). Thay `DateTime.Today` (dòng 22) và `Views/FlashSale/Index.cshtml:80` bằng giờ VN qua `TimeProvider` (inject trong view hoặc truyền từ controller).
A8. [Thấp] `VietnamHolidayService.GetAsync`: bắt lỗi DB và trả danh sách rỗng, không để trang trả 500 khi bảng chưa migrate.
A9. [Codex] `SaleCalendarService.cs:25-27` thiếu lọc `(x.TuiXachs.Any() || x.maGiamGia != null)` như `PromotionBannerService`; `PromotionBannerService.cs:53,69,79` dựng `DateTimeOffset` từ `DateTime` có `Kind` khác Unspecified sẽ ném ArgumentException, dùng `DateTime.SpecifyKind(..., DateTimeKind.Unspecified)` trước khi dựng.
Bỏ qua: CHECK constraint `Nam = YEAR(Ngay)` và NFC/NFD (rủi ro thấp, không đáng đổi migration).

## ĐỢT 3: Lưu sẵn dữ liệu API vào DB để demo không phụ thuộc mạng (cùng nhánh `fix/flashsale-ngayle`, nối tiếp)
Mục tiêu của chủ dự án: ngay khi ứng dụng khởi động, tải sẵn mọi dữ liệu từ API ngoài và lưu vào DB; sau đó nếu API lỗi lúc demo thì đọc từ DB. API ngoài hiện có: Tallyfy (ngày lễ, đã cache DB nhưng mới sync 2 năm), Pixabay (ảnh banner, hiện chỉ cache file `wwwroot/images/holiday-cache/` mà thư mục này bị .gitignore, tải lười khi có người truy cập). Chatbot Groq/OpenRouter không cache được (đã tự fallback gợi ý từ DB). Bản đồ OSM/Nominatim chạy trên trình duyệt, không lưu DB được.

### Codex (`gpt-6-sol`) làm trước: B1
B1. Ảnh banner Pixabay vào DB + tải sẵn khi khởi động.
- Bảng mới `BannerAnhCache` (entity `Models/BannerAnh.cs`, đăng ký trong `DbContext_TuiXach`): `Hash` (PK, 16 ký tự hex như hiện tại), `TuKhoa` (truy vấn Pixabay), `DuLieu` varbinary(max) (JPEG, tối đa 6 MB như code hiện tại), `CreditUrl`, `CapNhatLuc`. Thêm migration EF Core 8 (dùng `dotnet ef migrations add` nếu có công cụ, nếu không thì viết tay kèm Designer và cập nhật ModelSnapshot, và kiểm tra khớp model).
- `BannerImageService.GetAsync` đọc theo thứ tự: file trên đĩa -> DB (nếu có thì ghi lại ra file rồi trả URL) -> gọi Pixabay (thành công thì ghi cả file lẫn DB) -> ảnh fallback. Giữ nguyên các kiểm tra an toàn hiện có (host Pixabay, content-type, kích thước, magic bytes JPEG) và lỗi chỉ ghi log.
- Tác vụ nền mới `BannerImageSyncService` (`AddHostedService` trong `Program.cs`): khi khởi động, với mỗi truy vấn khác nhau mà `QueryFor` có thể trả về (7 truy vấn, hãy tách thành danh sách `AllQueries` dùng chung để không lệch), nếu DB chưa có thì tải và lưu. Chỉ chạy khi có `Pixabay:ApiKey`; tuần tự, tôn trọng timeout 8 giây, không chặn khởi động host, khi dừng host thì thoát gọn.
- Test: ưu tiên đọc DB khi file mất; Pixabay lỗi thì vẫn trả ảnh từ DB; không có key thì không gọi mạng; tải sẵn bỏ qua mục đã có.
- File của Codex: `BannerImageService.cs`, `Models/BannerAnh.cs`, `Data/DbContext_TuiXach.cs`, `Migrations/*`, `Program.cs`, service nền mới, test mới.

### Antigravity làm sau khi Codex xong: B2, B3
B2. `NgayLeSyncService`: khi khởi động đồng bộ TẤT CẢ năm 2026 đến 2030 (`MinYear..MaxYear`) chứ không chỉ năm hiện tại và năm sau; các lần đồng bộ hằng ngày vẫn chỉ cập nhật năm hiện tại và năm sau. Năm đã có dữ liệu trong DB thì bỏ qua lúc khởi động. Điều kiện retry 5 phút đổi thành: còn BẤT KỲ năm nào trong 2026-2030 chưa có dữ liệu thì thử lại. Giữ nguyên các bảo vệ A1-A3. Test mới trong `NgayLeCacheTests.cs`. Sau đó dropdown năm ở `Areas/Admin/Views/Promotion/Add.cshtml` và `VietnamHolidayService` cho phép chọn lại toàn bộ 2026-2030 (bỏ giới hạn hai năm của A7 vì giờ đã có dữ liệu), vẫn giữ thông báo khi một năm chưa có dữ liệu.
B3. Đóng gói Leaflet 1.9.4 về local để trang không phụ thuộc unpkg: tải `leaflet.css`, `leaflet.js` và thư mục `images/` (marker, layers) về `wwwroot/lib/leaflet/`, đổi `Views/Account/Profile.cshtml:304-305` và `Views/Orders/Checkout.cshtml:123-124` sang đường dẫn local. Trong `wwwroot/js/map.js` đảm bảo lỗi Nominatim (mạng/timeout) và lỗi tải tile KHÔNG làm hỏng form (bọc try/catch, người dùng vẫn nhập địa chỉ tay được, thêm timeout bằng AbortController). Không lưu tile/Nominatim vào DB.
- File của Antigravity: `NgayLeSyncService.cs`, `NgayLeCacheTests.cs`, `VietnamHolidayService.cs`, `Add.cshtml`, `Profile.cshtml`, `Checkout.cshtml`, `map.js`, `wwwroot/lib/leaflet/*`.

### B4 (Codex làm sau B1, vẫn dùng API Pixabay, KHÔNG dùng ảnh tạo sẵn hay AI sinh ảnh)
Vấn đề: `BannerImageService.QueryFor` chỉ biết 6 nhóm từ khoá; mọi dịp khác (8/3, 30/4, 1/5, 20/10, 20/11, 24/11...) đều dùng chung truy vấn `celebration luxury gift fashion` nên ảnh giống nhau.
Yêu cầu:
- `QueryFor(name)` vẫn ưu tiên 6 nhóm hiện có (giữ nguyên hành vi và test cũ). Bổ sung thêm nhóm cho các dịp VN phổ biến: Quốc tế Phụ nữ 8/3, Giải phóng miền Nam 30/4, Quốc tế Lao động 1/5, Phụ nữ Việt Nam 20/10, Nhà giáo Việt Nam 20/11, Valentine, Trung thu, Halloween, Thanksgiving.
- Với tên không khớp nhóm nào: sinh truy vấn từ chính tên dịp (làm sạch: bỏ ký tự đặc biệt, giới hạn độ dài ~60) cộng hậu tố cố định, ví dụ `"<tên dịp> vietnam celebration"`, thay vì dùng truy vấn chung. Truy vấn chung chỉ còn khi tên rỗng.
- Hash/khoá cache vẫn theo truy vấn cuối cùng, nên hai dịp khác tên ra hai ảnh khác nhau; bảng `BannerAnhCache` (B1) lưu mỗi truy vấn một ảnh.
- Tải sẵn khi khởi động (`BannerImageSyncService`, B1): ngoài danh sách nhóm cố định, tải thêm theo các tên ngày lễ DISTINCT trong `NgayLeCache` của 45 ngày tới tính theo giờ VN (nếu bảng trống thì chỉ danh sách cố định). Giới hạn tổng số ảnh tải mỗi lần khởi động (tối đa ~15) để không vượt hạn mức Pixabay.
- Test: hai tên dịp lạ khác nhau cho hai truy vấn khác nhau; tên rỗng dùng truy vấn chung; tên có ký tự lạ/quá dài được làm sạch; các nhóm cũ không đổi.

### B4 (SỬA ĐỔI, thay cho phần trên): API ảnh nội bộ + ảnh dựng sẵn nạp vào DB (Codex làm sau B1)
Chủ dự án chốt: ứng dụng tự có API ảnh theo dịp lễ, dữ liệu trong DB, nên không phụ thuộc dịch vụ ngoài lúc demo. Pixabay chỉ còn là nguồn bổ sung khi chưa có ảnh dựng sẵn. KHÔNG dùng AI sinh ảnh qua API.
- Mở rộng bảng `BannerAnhCache` (B1) bằng migration mới: thêm `Khoa` (khoá dịp, ví dụ `8-3`, `30-4`, `quoc-khanh`, `tet`, `black-friday`; unique, có thể rỗng cho dòng của Pixabay), `NguonAnh` (`seed`/`pixabay`/`upload`), `ContentType`.
- Ảnh dựng sẵn do chủ dự án cung cấp, để trong repo ở `DoAnLTW/DoAnLTW/Data/SeedImages/holidays/<khoa>.jpg`. Tác vụ khởi động nạp các file này vào bảng nếu chưa có khoá đó (không ghi đè dòng `upload`). Nếu thư mục trống thì bỏ qua, không lỗi.
- API nội bộ (controller mới): `GET /api/banner-images` (danh sách khoá, nguồn, thời điểm cập nhật), `GET /api/banner-images/{khoa}` (trả bytes JPEG từ DB, `Cache-Control: public,max-age=86400`, ETag theo `CapNhatLuc`, 404 khi không có). `POST`/`DELETE` cho quản trị viên (role Quản trị viên, kiểm tra content-type `image/jpeg`, ≤6 MB, magic bytes JPEG, chống CSRF theo quy ước dự án).
- Ánh xạ dịp lễ sang khoá: hàm `KeyFor(name)` (từ khoá không dấu: nguyên đán/tet, 8/3, 30/4, 1/5, hùng vương, quốc khánh/2-9, 20/10, 20/11, black friday, giáng sinh/noel, dương lịch/new year, valentine, trung thu, halloween, thanksgiving). Giữ `QueryFor` cũ cho Pixabay.
- Thứ tự `BannerImageService.GetAsync`: ảnh theo khoá dịp trong DB -> cache file/DB theo truy vấn Pixabay (B1) -> gọi Pixabay (truy vấn sinh từ tên dịp, làm sạch, tối đa ~60 ký tự, hậu tố `vietnam celebration`) -> ảnh fallback. `BannerImage.Url` trỏ `/api/banner-images/{khoa}` cho ảnh dựng sẵn. Credit chỉ có với ảnh Pixabay.
- Test: ưu tiên ảnh dựng sẵn hơn Pixabay; không có ảnh dựng sẵn thì rơi xuống Pixabay rồi fallback; nạp seed không ghi đè `upload`; API trả 404/ETag/304 đúng; POST bị từ chối khi không phải quản trị viên hoặc file không phải JPEG.
- File ảnh seed KHÔNG được commit nếu chưa có; để trống thư mục kèm `README.md` ngắn liệt kê tên file mong đợi.
