# Quay demo BaSau

Yêu cầu: Python 3.11+, PowerShell, .NET 8 SDK, SQL Server, Playwright Chromium hoặc Microsoft Edge. Ưu tiên `ffmpeg`/`ffprobe` trên PATH; nếu thiếu, `imageio-ffmpeg` trong venv cung cấp FFmpeg. Âm thanh dùng `edge-tts` qua mạng; `--silent` tạo video và phụ đề không có giọng đọc. Pillow được cài để hỗ trợ tạo hình minh họa sau này. Toàn bộ đầu ra và môi trường Python nằm trong `out/`, `.venv/` và không được commit.

```powershell
cd tools/video
py -3.11 -m venv .venv
.\.venv\Scripts\python -m pip install -r requirements.txt
.\.venv\Scripts\python -m playwright install chromium
$env:BASAU_VIDEO_SQLSERVER_MASTER = '<SQL Server connection string to master>'
.\start-app.ps1 start
.\.venv\Scripts\python record.py
.\.venv\Scripts\python tts.py
.\.venv\Scripts\python build.py
.\start-app.ps1 stop
```

`BASAU_VIDEO_SQLSERVER_MASTER` phải trỏ đến SQL Server có quyền tạo/xóa database. Script chỉ tạo và xóa `BaSau_Video`; luôn chạy `stop` sau khi quay. App chạy bản Release, môi trường Development để seed và cổng 5088. Không dùng DB đang chứa dữ liệu thật. Nếu lỗi Razor bất thường, chạy `dotnet build-server shutdown` rồi chạy lại.

Kịch bản gồm khách xem sản phẩm/giỏ hàng, admin xem đơn/báo cáo, và phân quyền/validation. Để đăng nhập ở cảnh tương ứng, đặt `BASAU_VIDEO_CUSTOMER_USER`, `BASAU_VIDEO_CUSTOMER_PASSWORD`, `BASAU_VIDEO_ADMIN_USER`, `BASAU_VIDEO_ADMIN_PASSWORD` trong môi trường hoặc nhập khi được hỏi. Màn hình đăng nhập không được đưa vào clip. Nếu bỏ trống tài khoản, cảnh vẫn quay nhưng không chứng minh được thao tác cần đăng nhập; hãy dùng tài khoản demo và xem lại video trước khi chia sẻ. Chỉ thử một cảnh: `python record.py --scene access`. Có thể dùng Edge: `python record.py --browser msedge`.

Không có mạng: `python tts.py --silent`. Để xuất phụ đề `.srt` riêng thay vì cháy cứng: `python build.py --soft-subs`. Kết quả: `out/demo.mp4`, `out/demo.srt`. Giọng đọc là giọng tổng hợp. Nhóm cần xem lại video, kiểm tra dữ liệu hiển thị và ghi nhận việc dùng AI trong `Docs/AI_USAGE.md` nếu có.

Kiểm tra pipeline khi chưa có SQL Server: `python record.py --smoke; python tts.py --silent; python build.py`. Cảnh thử chỉ xác minh công cụ, không thay thế việc xem lại ba luồng thật.
