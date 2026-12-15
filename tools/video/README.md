# Video demo BaSau

Đã chạy thật ngày 15/12/2026 trên LocalDB `BaSau_Video`, .NET 8 và Playwright Chromium. `record.py` quay các cảnh: admin tạo mã `DEMO10`, khách tìm túi, so sánh hai mẫu, xem chi tiết và thêm giỏ, đặt COD với mã giảm giá, admin xử lý đơn, xem dashboard doanh thu, form đăng ký báo lỗi và khách bị chặn tại `/Admin`. Kịch bản bám [GRADING_DEMO.md](../../Docs/GRADING_DEMO.md). Kết quả nằm trong `out/demo.mp4` và `out/demo.srt`; thư mục `out/` và `.venv/` không commit.

```powershell
cd tools/video
uv venv --python 3.11 .venv
uv pip install --python .venv/Scripts/python.exe -r requirements.txt
./.venv/Scripts/python.exe -m playwright install chromium
./start-app.ps1 start
# Đọc mật khẩu demo từ Data/DbInitializer.cs vào biến môi trường trong phiên shell;
# không nhập trên màn hình quay hoặc ghi vào repo.
$env:BASAU_VIDEO_CUSTOMER_USER = 'minhquan'
$env:BASAU_VIDEO_ADMIN_USER = 'admin'
$env:BASAU_VIDEO_CUSTOMER_PASSWORD = '<giá trị đọc từ DbInitializer.cs>'
$env:BASAU_VIDEO_ADMIN_PASSWORD = '<giá trị đọc từ DbInitializer.cs>'
./.venv/Scripts/python.exe record.py
./.venv/Scripts/python.exe tts.py --silent
./.venv/Scripts/python.exe build.py
./start-app.ps1 stop
```

`start-app.ps1` dùng `ConnectionStrings__DefaultConnection` cho LocalDB với `Encrypt=True;Trust Server Certificate=True` và `ASPNETCORE_ENVIRONMENT=Development` để migrate và seed. Nó chỉ theo dõi tiến trình app do script mở, và `stop` xóa CSDL `BaSau_Video`. Nếu lỗi Razor lạ, chạy `dotnet build-server shutdown` trước khi khởi động lại. Có thể đặt `BASAU_VIDEO_SQLSERVER_MASTER` cho SQL Server khác, nhưng script chỉ được kiểm chứng với LocalDB.

Máy chạy không có `ffmpeg`/`ffprobe` trên PATH; `imageio-ffmpeg` trong venv đã cung cấp FFmpeg và video ghép thành công. Có thể cài FFmpeg chính thức rồi thêm thư mục `bin` vào PATH để dùng `ffmpeg` và `ffprobe` hệ thống. `edge-tts` với giọng tổng hợp `vi-VN-NamMinhNeural` đã thử nhưng dịch vụ đóng kết nối trước khi trả âm thanh; lần dựng này dùng `tts.py --silent`, có phụ đề tiếng Việt cháy vào MP4 và file SRT riêng. Nếu dịch vụ hoạt động, chạy `tts.py` không có `--silent` để thêm giọng tổng hợp. Nhóm phải xem lại toàn bộ video, xác nhận dữ liệu hiển thị và lời dẫn trước khi chia sẻ.
