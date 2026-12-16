# Cài đặt và chạy thử BaSau trên máy mới

Áp dụng cho máy Windows cá nhân hoặc máy trường có quyền cài phần mềm. Dùng **.NET 8 SDK** và **SQL Server hoặc SQL Server Express LocalDB**. Kiểm tra bằng `dotnet --version` và `sqllocaldb info` (nếu dùng LocalDB). Chỉ chạy web thì không cần bộ test .NET 10.

## Chạy lần đầu với LocalDB

Mở PowerShell, thay URL repo bằng URL được nhóm cung cấp nếu cần:

```powershell
git clone https://github.com/quan02077/Do_An_LTW.git
cd Do_An_LTW
sqllocaldb create BaSauInstall -s
```

Tạo file `DoAnLTW/DoAnLTW/appsettings.Local.json` (file này đã được bỏ qua bởi Git). Dùng **tên database riêng**, không dùng `QL_TuiXach`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\BaSauInstall;Database=BaSau_Install;Trusted_Connection=True;TrustServerCertificate=True;"
  }
}
```

Nếu dùng SQL Server thay LocalDB, đổi `Server`, `Database` và cách xác thực trong chuỗi kết nối theo máy của bạn. Không commit file chứa thông tin đăng nhập thật.

Trong **cùng cửa sổ PowerShell**, đặt thêm biến môi trường cho phiên chạy rồi khởi động từ thư mục gốc repo:

```powershell
$env:ConnectionStrings__DefaultConnection = "Server=(localdb)\BaSauInstall;Database=BaSau_Install;Trusted_Connection=True;TrustServerCertificate=True;"
dotnet run --project DoAnLTW/DoAnLTW/DoAnLTW.csproj --launch-profile http
```

Hiện tại cần bước biến môi trường này dù đã tạo `appsettings.Local.json`: thứ tự nạp cấu hình trong `Program.cs`/`LocalSettingsConfiguration.cs` khiến chuỗi kết nối trong file Local bị giá trị `localhost/QL_TuiXach` ở `appsettings.json` ghi đè. Biến môi trường chỉ có hiệu lực trong cửa sổ PowerShell đó và bảo đảm app dùng DB riêng. Nếu dùng SQL Server khác, đặt cùng chuỗi kết nối đã ghi trong file Local.

Profile `http` đặt môi trường **Development** và URL `http://localhost:5226`. Mở URL được terminal in ra; lần đầu có thể lâu vì ứng dụng tự áp dụng EF Core migrations và nạp dữ liệu mẫu vào DB trống. Hai bước này do `Database:MigrateOnStartup` và `Database:SeedDemoData` điều khiển; trong Development chúng mặc định bật. Chờ log báo migration/seed hoàn tất rồi tải trang chủ.

| Vai | Tài khoản | Mật khẩu khi dùng cấu hình mặc định |
| --- | --- | --- |
| Quản trị viên | `admin` | `123456` |
| Khách hàng | `minhquan` | `123456` |

Mật khẩu trên là giá trị **demo** từ `DbInitializer.DemoPassword`, chỉ dùng trong Development. Nếu đặt `Demo:AdminPassword` hoặc `Demo:CustomerPassword` (và `Demo:StaffPassword` cho nhân viên) trong cấu hình, giá trị hợp lệ từ 6 ký tự sẽ thay mật khẩu mặc định tương ứng. Tài khoản `nhanvien` chỉ được seed khi có `Demo:StaffPassword` riêng; cấu hình Development mặc định không tạo tài khoản này.

Nên xem trang chủ `/`, danh mục `/Catalog`, đăng nhập ở `/Account/Login`, giỏ hàng và lịch sử đơn `/Orders/History` bằng `minhquan`; sau đó dùng cửa sổ riêng đăng nhập `admin` để xem `/Admin` và quản lý sản phẩm, đơn hàng. Kịch bản ngắn hơn có trong [hướng dẫn chấm thử](GRADING_DEMO.md).

## Khi gặp lỗi

- **`sqllocaldb` không nhận lệnh:** cài SQL Server Express LocalDB, hoặc dùng SQL Server đang có và sửa chuỗi kết nối. Tạo/chạy instance riêng bằng `sqllocaldb create BaSauInstall -s`.
- **`dotnet` không nhận lệnh hoặc thiếu SDK:** cài .NET **8 SDK**, mở terminal mới và kiểm tra `dotnet --list-sdks`. ASP.NET Core Runtime riêng lẻ không đủ để dùng `dotnet run`.
- **Không kết nối được CSDL:** kiểm tra instance bằng `sqllocaldb info BaSauInstall`, tên `Server` trong file Local, quyền tài khoản Windows và log `MIGRATE THẤT BẠI`. SQL Server phải cho phép tạo/sửa schema ở lần đầu.
- **Cổng 5226 bị chiếm:** dừng ứng dụng đang dùng cổng hoặc chạy `dotnet run --project DoAnLTW/DoAnLTW/DoAnLTW.csproj --launch-profile http --urls http://localhost:5230`, rồi mở URL mới được in ra.
- **Trang lên nhưng thiếu sản phẩm/tài khoản:** xem log migration/seed, bảo đảm đang chạy Development và trỏ tới đúng DB riêng còn trống. Ứng dụng có thể vẫn lên khi migration/seed lỗi; lỗi thật nằm trong log.
