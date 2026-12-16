# Hiệu năng và cách đo

Ở lượt nhóm chụp trên Chrome, **Catalog tải trong 415 ms**, còn **trang chủ tải trong 720 ms**. Mốc của đề là dưới 500 ms. Hai ảnh và các lượt đo localhost được ghi ngay bên dưới.

## Ảnh Chrome DevTools do nhóm chụp

Hai ảnh dưới đây được chụp ở localhost:7258 bằng Chrome, bật Disable cache và để No throttling. Các số đọc trực tiếp từ thanh tổng kết Network.

| Trang | Request | DOMContentLoaded | Load | Finish | So với mốc Load dưới 500 ms |
| --- | ---: | ---: | ---: | ---: | --- |
| Catalog | 101 | 351 ms | **415 ms** | 1,98 giây | Đạt ở lượt chụp |
| Trang chủ | 116 | 693 ms | **720 ms** | 2,57 giây | Cao hơn 220 ms ở lượt chụp |

![Trang Catalog với tab Network và Load 415 ms](minh-chung/network-catalog-chrome.png)

[Ảnh lượt đo trang chủ](minh-chung/network-trang-chu-chrome.png). Finish tính tới request cuối trong bảng. Hai ảnh ghi lại phép đo trên trình duyệt của nhóm và được trình bày riêng với các lượt đo tự động ở dưới.

## Minh chứng trên bản local 64aae8d

Đo ngày 13/12/2026 trên Chrome qua Chrome DevTools Protocol, localhost, SQL Server demo. Tắt cache trình duyệt khi đo, mỗi trang một lượt. Thời gian đọc từ Navigation Timing.

| Trang | TTFB (ms) | DOMContentLoaded (ms) | Tải hoàn tất (ms) |
| --- | ---: | ---: | ---: |
| Trang chủ | 32 | 252 | 262 |
| Danh mục | 72 | 131 | 161 |
| Flash Sale | 143 | 237 | 241 |
| Đăng nhập | 10 | 55 | 74 |

Sau khi bật lại cache, URL jQuery có tham số phiên bản và phản hồi HTTP 200 với Cache-Control: public,max-age=31536000. Đây là một lượt đo local cho mỗi trang. [Bảng số liệu và header](minh-chung/network-local.png) · [Tab Network khi mở Catalog](minh-chung/devtools-network-catalog.png)

Log EF Core ở Development cho thấy Catalog phân trang bằng OFFSET và FETCH NEXT trên SQL Server. Ảnh trích các dòng liên quan và giữ tham số ở dạng ?. Ca này minh chứng truy vấn phân trang, còn kiểm tra N+1 của từng luồng và kết quả dưới 500 ms trên host nộp bài cần đo riêng. [Ảnh trích log SQL](minh-chung/sql-catalog-local.png)

## Nhóm đã làm gì để tải nhanh hơn?

| Vị trí | Cơ chế | Tác dụng dự kiến |
| --- | --- | --- |
| `Program.cs` | ResponseCompression Brotli/Gzip cho HTML, CSS, JS, JSON, SVG, GLB/GLTF | Giảm dung lượng truyền |
| `Middleware/WebpNegotiationMiddleware.cs` | Dùng bản WebP tương ứng khi trình duyệt gửi `Accept: image/webp` | Giảm dung lượng ảnh khi có file WebP |
| `Services/CachedHomeRender.cs` | `IMemoryCache` lưu view model trang chủ ẩn danh không cookie, TTL mặc định 45 giây | Giảm truy vấn và dựng dữ liệu lặp lại |
| `Services/StartupWarmup.cs` | Gọi GET trang chủ sau khi ứng dụng sẵn sàng và DB kết nối được | Làm nóng JIT/MVC/cache |
| `Program.cs` | Cache-Control file tĩnh: có `?v=` một năm; `/lib` 30 ngày; còn lại 1 ngày | Giảm tải lại tài nguyên |
| Layout/view có `asp-append-version` | Gắn version theo nội dung vào URL tài nguyên tĩnh | Cho phép cache lâu mà cập nhật khi file đổi |
| `DbContext_TuiXach.cs` | Index và CHECK constraint | Hỗ trợ truy vấn, bảo vệ dữ liệu |
| Truy vấn đọc trong service/controller | `AsNoTracking` ở các đường đọc được áp dụng | Giảm tracking của EF Core |
| `Services/ApiCacheService.cs`, `wwwroot/lib`, `wwwroot/font` | Bộ nhớ có giới hạn 128 MB (single-flight, stale-while-error, quota nguồn) + tự sinh VietQR ở server + proxy OSM/Nominatim + tệp cục bộ thay toàn bộ CDN | 0 request ra ngoài origin ở trình duyệt; giảm độ trễ lặp lại và chạy được khi mất mạng |

Index khai báo tường minh bằng `HasIndex`: `BannerAnh.Khoa` (unique, lọc null), `DonHang(maKH, maGiamGia, ngayDat)`, `KhuyenMai.maGiamGia` (unique, lọc null), `TinNhan(maCTC, guiLuc)`, `DanhGia(maKH, maTui)` (unique, mỗi khách một đánh giá cho mỗi sản phẩm), `DanhGia.maTui` (tra đánh giá theo sản phẩm). `YeuThich` dùng khóa chính ghép `(maKH, maTui)` nên không cần index riêng cho tra cứu theo khách. Cache API và ngày lễ không tạo index SQL. Thống kê Admin (`AdminStatsService`) và phân trang Catalog/Admin tổng hợp và `Skip/Take` ngay trong SQL; xem số đo phân trang ở cuối tài liệu.

<<<<<<< HEAD
## Kết quả khi lưu lại dữ liệu từ API ngoài (13/12/2026)
=======
## Số đo lịch sử khi cache còn ở SQL Server (13/12/2026)
>>>>>>> c11141e2052227d650714fe0d5d6521c7edba6f7

Kiểm chứng trên ứng dụng chạy cổng `5470` với LocalDB `QL_TuiXach` và trình duyệt Orca (1280px & 390px):
- Kiểm tra `performance.getEntriesByType('resource')` sau khi đưa Bootstrap 5.3.3, Bootstrap Icons 1.11.3, SweetAlert2 11.14.5, `@google/model-viewer` 3.5.0, Google Fonts (Josefin Sans, Oswald) và Inter về tệp cục bộ:
  - `/` (Trang chủ): 55 tài nguyên, **0 request ngoài origin**
  - `/Catalog`: 42 tài nguyên, **0 request ngoài origin**
  - `/Catalog/Detail?id=1`: 37 tài nguyên, **0 request ngoài origin**
  - `/Orders/Checkout?selected=1`: 44 tài nguyên, **0 request ngoài origin**
  - `/Orders/Payment/1006`: 31 tài nguyên, **0 request ngoài origin** (ảnh QR từ `/Orders/PaymentQr/1006`, không gọi `img.vietqr.io`)
  - `/Admin`: 32 tài nguyên, **0 request ngoài origin**
- Độ trễ lần đầu (MISS) so với lần sau (HIT), đo trên phiên bản cũ dùng SQL Server:
  - `GET /Orders/PaymentQr/1006`: 73 ms → 12 ms (626 byte PNG)
  - `GET /api/geo/tile/14/13050/7699.png` (upstream giả lập 60 ms): 204 ms (`X-Cache: MISS`) → 14 ms (`X-Cache: HIT`)
  - `GET /api/geo/reverse?lat=10.7769&lon=106.7009` (upstream giả lập 60 ms): 130 ms (`X-Cache: MISS`) → 11 ms (`X-Cache: HIT`, làm tròn 4 chữ số thập phân)

## Số đo được ghi trong các PR

[PR #56](https://github.com/quan02077/Do_An_LTW/pull/56) ghi 22,6 MB xuống 10,4 MB cho nhóm PNG được nén. [PR #58](https://github.com/quan02077/Do_An_LTW/pull/58) ghi request đầu tiên tới trang chủ trên bản publish Release với DB thật từ khoảng 0,27–0,32 giây xuống 0,014–0,044 giây sau warmup, đo bốn lần khởi động mỗi bên. [PR #59](https://github.com/quan02077/Do_An_LTW/pull/59) ghi 49 ảnh WebP tổng 1,20 MB so với PNG 7,56 MB và lượng ảnh tải trong trình duyệt: Home 176 KB, Catalog 211 KB, Detail 80 KB, FlashSale 52 KB. Đây là số đo được tác giả PR công bố trên môi trường local/Release, không phải kiểm chứng độc lập trong worktree này.

## Số đo trực tiếp của nhóm (phiên làm việc 2026-12-12)

Đo bằng trình duyệt headless của Orca (Chromium) trên localhost, bản Debug `dotnet run` từ main `3ec0271`. Mỗi URL được mở bằng host loopback mới (`127.0.0.11`, `127.0.0.12`) để cache trình duyệt lạnh; máy chủ đã nóng sau `StartupWarmup`. Đơn vị trong bảng là mili giây, theo Navigation Timing của trình duyệt.

| Host loopback | URL | TTFB | DOMContentLoaded | load |
| --- | --- | ---: | ---: | ---: |
| `127.0.0.11` | `/` | 1 | 240 | 243 |
| `127.0.0.11` | `/Catalog` | 1 | 32 | 33 |
| `127.0.0.11` | `/FlashSale` | 1 | 47 | 48 |
| `127.0.0.12` | `/` | 1 | 49 | 50 |
| `127.0.0.12` | `/Catalog` | 1 | 40 | 41 |
| `127.0.0.12` | `/FlashSale` | 1 | 42 | 43 |

Số đo cache lạnh bằng trình duyệt thật từ phiên trước, **không có PR làm nguồn**: Home 330–480 ms, Catalog 280–310 ms, Detail khoảng 280 ms, FlashSale 190–280 ms (tổng thời gian tải). Đây đều là số đo ít lần trên máy local, không phải Somee và không thay thế ảnh chụp DevTools mà nhóm cần tự chụp. Tiêu chí dưới 500 ms đạt trong các lần đo local này; **chưa xác minh trên host triển khai**.

## Cách đo lại bằng Chrome

1. Mở tab Network trong Chrome DevTools, chọn No throttling, bật Disable cache rồi tải lại trang.
2. Ghi URL, thiết bị, mạng và thời điểm đo. `Load` là thời gian tải trang ở lần đó. TTFB là thời gian chờ byte đầu tiên.
3. Tắt Disable cache và tải lại để xem tệp CSS/JS được tải lại hay dùng cache. Mở Headers để xem URL có phiên bản và `Cache-Control`.

Log SQL minh chứng lấy từ Development với dữ liệu demo. Khi cần bật `EnableSensitiveDataLogging` để kiểm tra thêm, chỉ dùng trên máy phát triển với dữ liệu demo.

<<<<<<< HEAD
=======
**NHÓM ĐIỀN:** ảnh chụp trang từ trình duyệt Orca nằm ở `Docs/img/perf/` (xem phần đo lại bên dưới). Nhóm vẫn cần chụp màn hình DevTools Network cho các URL đã đo, lưu vào `Docs/img/perf/` và thêm liên kết ảnh thật tại đây.
>>>>>>> c11141e2052227d650714fe0d5d6521c7edba6f7
## Đo phân trang tại máy phát triển (12/12/2026)

Catalog trả tối đa 12 sản phẩm mỗi trang, Admin trả 15 dòng mỗi trang. Đo trên cùng LocalDB có 15 sản phẩm, hai bản `Release` chạy song song trên localhost: nhánh `main` tại `fd6d0a1` ở port 5413 và bản phân trang tại `2412ad4` ở port 5412. Mỗi URL gọi `Invoke-WebRequest` 11 lần, bỏ lần đầu, lấy trung vị 10 lần tiếp theo; `RawContentLength` là kích thước HTML không nén, không gồm ảnh/CSS/JS.

| Bản / URL | HTML (byte) | Trung vị (ms) | Min–max (ms) |
| --- | ---: | ---: | ---: |
| `main` `/Catalog` | 77.761 | 46,6 | 43,5–63,2 |
| Phân trang `/Catalog` (trang 1) | 66.823 | 42,7 | 41,3–47,6 |
| Phân trang `/Catalog?page=2` | 33.574 | 28,7 | 26,8–32,8 |

So với `main`, trang 1 giảm 10.938 byte (14,1%); trang 2 giảm 44.187 byte (56,8%). Chênh lệch thời gian 3,9 ms và 17,9 ms chỉ phản ánh phép đo localhost nhỏ, không đại diện mạng thật. Kiểm tra trước đó: `GET /Catalog?page=999` mất 36 ms, `?page=abc` 65 ms, `?sort=price-asc&brand=Chanel&page=2` 50 ms; lần tải đầu mất 1.839 ms do khởi động/JIT.

Orca browser ở 390px và 480px: `/Catalog?page=2`, `/Admin/Home?days=30`, `/Admin/AdminOrder`, `/Admin/Product` đều có `document.documentElement.scrollWidth == innerWidth`, không tràn ngang toàn trang. Bảng Admin cuộn ngang trong vùng bảng; màn hình nhỏ có hướng dẫn vuốt. Đã xem ảnh chụp Catalog (gồm pager), dashboard, đơn hàng và sản phẩm ở 390px. Biểu đồ dashboard trước đó có tọa độ SVG dạng dấu phẩy theo locale Việt Nam; đã đổi sang `InvariantCulture`.

## Đo lại bản Release tại máy phát triển (14/12/2026)

Đo bản `dotnet publish -c Release` trên Windows 11, CPU Intel Core i5 thế hệ 13 (10 nhân), RAM khoảng 16 GB, LocalDB trong một cơ sở dữ liệu tạm riêng. Ứng dụng chạy với `ASPNETCORE_ENVIRONMENT=Development` để tự migrate và seed; mã thực thi là bản Release. Đường truyền là HTTP loopback, không giới hạn băng thông hay CPU. Không có tải thử nghiệm song song. Database và phiên đăng nhập chỉ chứa dữ liệu demo.

Script Python `requests` dùng một session HTTP cho từng vai trò (ẩn danh, khách hàng demo, quản trị demo). Với mỗi URL, gọi một lần đầu theo thứ tự trong bảng rồi gọi liên tiếp 20 lần ấm. Đồng hồ monotonic bắt đầu ngay trước `GET`; TTFB là lúc nhận xong response headers, tổng thời gian là lúc đọc hết response body. Header `Accept-Encoding: identity` để đo kích thước HTML/JSON không nén; không tải ảnh, CSS, JavaScript. p95 lấy giá trị thứ 19 khi sắp tăng 20 lần ấm. Tất cả phản hồi trong bảng là HTTP 200, kể cả trang yêu cầu cookie đăng nhập. Lần đầu từng URL diễn ra **sau** khi ứng dụng đã khởi động, seed và `StartupWarmup`; đó là cold theo route, không phải thời gian khởi động tiến trình hay cache lạnh của trình duyệt.

| URL | Loại | Lần đầu TTFB / tổng (ms) | Ấm TTFB trung vị / p95 (ms) | Ấm tổng trung vị / p95 (ms) | HTML/JSON (byte) |
| --- | --- | ---: | ---: | ---: | ---: |
| `/` | HTML | 59,3 / 60,4 | 56,6 / 62,7 | 57,0 / 69,1 | 59.880 |
| `/Catalog` | HTML | 297,7 / 318,1 | 50,9 / 68,5 | 52,4 / 71,5 | 71.357 |
| `/Catalog/Detail?id=1` | HTML | 576,2 / 576,5 | 56,7 / 73,9 | 57,0 / 74,1 | 37.941 |
| `/Catalog/Compare` | HTML | 69,4 / 69,6 | 22,3 / 27,8 | 22,6 / 28,1 | 17.819 |
| `/Cart` | HTML | 713,3 / 714,3 | 45,7 / 57,1 | 46,0 / 57,4 | 22.104 |
| `/Account/Login` | HTML | 23,7 / 24,0 | 23,2 / 42,6 | 23,4 / 47,8 | 21.730 |
| `/Admin` | HTML | 1.122,5 / 1.122,7 | 46,7 / 72,8 | 47,0 / 73,0 | 28.678 |
| `/Admin/AdminOrder` | HTML | 125,6 / 125,8 | 25,9 / 34,1 | 26,2 / 34,4 | 29.359 |
| `/Admin/Product` | HTML | 123,0 / 123,4 | 28,6 / 35,3 | 29,1 / 36,6 | 61.937 |
| `/api/v1/products` | JSON | 175,3 / 175,5 | 19,4 / 24,7 | 19,5 / 24,8 | 2.040 |
| `/api/v1/categories` | JSON | 51,2 / 51,4 | 12,5 / 15,4 | 12,6 / 15,5 | 178 |

**Kết luận:** Trung vị và p95 của 20 lần ấm đều dưới 500 ms trên loopback. Lần đầu của trang chi tiết (576,5 ms), giỏ hàng (714,3 ms) và dashboard Admin (1.122,7 ms) vượt 500 ms, nên không thể khẳng định mọi lần tải đều đạt rubric. Chênh lệch lớn giữa lần đầu và các lần sau phù hợp với chi phí khởi tạo route/view, JIT và truy vấn đầu tiên; phép đo này không tách riêng được từng nguyên nhân. Đây là thời gian phản hồi document, không phải thời gian tải toàn trang trên mạng thật hoặc host triển khai.

Ảnh trình duyệt Orca của [trang chủ](img/perf/home.jpg), [Catalog](img/perf/catalog.jpg) và [chi tiết](img/perf/detail.jpg) (mỗi ảnh dưới 300 KB) xác nhận các trang đã mở. **Các ảnh này không phải ảnh DevTools Network**: trình duyệt nhúng không đưa panel DevTools vào ảnh chụp bằng CLI. Vì vậy bằng chứng ảnh Network theo rubric vẫn cần nhóm chụp trực tiếp bằng DevTools; không được diễn giải ba ảnh này như bằng chứng TTFB hay thời gian tải.
