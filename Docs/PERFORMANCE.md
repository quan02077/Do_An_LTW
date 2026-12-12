# Hiệu năng và cách đo

## Tối ưu đã có trong mã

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

Index khai báo tường minh bằng `HasIndex`: `BannerAnh.Khoa` (unique, lọc null), `DonHang(maKH, maGiamGia, ngayDat)`, `KhuyenMai.maGiamGia` (unique, lọc null), `TinNhan(maCTC, guiLuc)`, `NgayLe(Ngay, Ten)` (unique), `NgayLe.Nam`. `NgayLe` ánh xạ bảng `NgayLeCache`.

## Số đo có nguồn

[PR #56](https://github.com/quan02077/Do_An_LTW/pull/56) ghi 22,6 MB xuống 10,4 MB cho nhóm PNG được nén. [PR #58](https://github.com/quan02077/Do_An_LTW/pull/58) ghi request đầu tiên tới trang chủ trên bản publish Release với DB thật từ khoảng 0,27–0,32 giây xuống 0,014–0,044 giây sau warmup, đo bốn lần khởi động mỗi bên. [PR #59](https://github.com/quan02077/Do_An_LTW/pull/59) ghi 49 ảnh WebP tổng 1,20 MB so với PNG 7,56 MB và lượng ảnh tải trong trình duyệt: Home 176 KB, Catalog 211 KB, Detail 80 KB, FlashSale 52 KB. Đây là số đo được tác giả PR công bố trên môi trường local/Release, không phải kiểm chứng độc lập trong worktree này. **Chưa có số đo trên host Somee được xác minh.** Các mốc thời gian tổng trang Home 330–480 ms, Catalog 280–310 ms, Detail 280 ms, FlashSale 190–280 ms chưa tìm thấy trong bốn PR #56, #58, #59, #60 nên không đưa vào kết quả đo.

## Cách nhóm đo lại

Dùng Chrome DevTools → Network, bật Disable cache cho lần cache lạnh; ghi rõ URL, thiết bị, mạng, thời điểm, TTFB, DOMContentLoaded và tải hoàn tất. Lặp lại với cache ấm, chụp ảnh màn hình cùng thông số. Khi phát triển, có thể bật `EnableSensitiveDataLogging` và log SQL **chỉ ở môi trường local**, tránh ghi dữ liệu nhạy cảm vào log công khai.

<!-- TODO: nhóm chụp màn hình DevTools và lưu tại docs/img/performance-*.png, rồi thay chú thích bằng liên kết ảnh thật. -->
