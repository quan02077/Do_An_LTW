# Kiểm chứng dịch vụ ngoài và thời gian thực

Ngày thử: 15/12/2026. Máy Windows, .NET SDK 11, SQL Server LocalDB. Ứng dụng chạy bằng `dotnet run --no-launch-profile` trên `127.0.0.1:5197` (Development) và `:5198` (Production), dùng CSDL tạm `BaSauServiceVerifyTemp`. Đây là kết quả trên máy thử, không suy ra kết quả trên host.

| Dịch vụ | Cách thử (không chứa khóa) | Kết quả thật | Đã kiểm chứng? | Việc cần làm trên host |
|---|---|---|---|---|
| Nominatim reverse | Đăng nhập demo local, `GET /api/geo/reverse?lat=10.7769&lon=106.7009` hai lần | Cả hai lần 503, 76 ms và 1092 ms; JSON hướng dẫn nhập địa chỉ trực tiếp, không có `X-Cache`. Không có cache thành công để kiểm tra lượt hai. | Đã chạy; upstream không thành công trên máy thử. Chưa thử ngắt mạng riêng. | Cho phép HTTPS ra `nominatim.openstreetmap.org`; đặt `GeoProxy__UserAgent` nhận diện site; thử lại và kiểm tra bảng `ApiCache`. |
| OSM tile | `GET /api/geo/tile/8/207/127.png` | 204, 133 ms; ô thử không có dữ liệu trả về. | Đã chạy; chưa xác nhận tải tile thành công. | Cho phép HTTPS ra `tile.openstreetmap.org`; kiểm tra ô bản đồ đúng tọa độ. |
| Ngày lễ Tallyfy | Khởi động Development, tác vụ nền `NgayLeSyncService` | App khởi động và trang chủ 200; chưa thu được mã HTTP hay số dòng đồng bộ của Tallyfy. | Chưa kiểm chứng đồng bộ ra ngoài. | Cho phép HTTPS ra `tallyfy.com`; kiểm tra log và bảng `NgayLeCache` cho năm 2026–2030. |
| Banner Pixabay | Khởi động không có `Pixabay__ApiKey` | App khởi động, trang chủ 200. Chưa đo lần gọi Pixabay; thiếu khóa thì nhánh ảnh dự phòng. | Chưa kiểm chứng tải ảnh ngoài. | Đặt `Pixabay__ApiKey` nếu muốn ảnh ngoài; cấp quyền ghi `wwwroot/images/holiday-cache/`, kiểm tra log. |
| SignalR support chat và notifications | Cần hai cookie khách và nhân viên, kết nối `/hubs/support-chat`, `/hubs/notifications` | Chưa chạy hai client; chưa có chứng cứ về WebSockets hay long polling. | Không thử được trong lượt này. | Bật WebSocket ở host/proxy; mở hai phiên và xác nhận frame tin nhắn cùng transport trong DevTools. |
| Chatbot không khóa | Đăng nhập demo local, lấy CSRF token từ trang, `POST /api/chat` với câu hỏi mua túi | 200, 85 ms, JSON `source: fallback`, có sản phẩm từ CSDL. | Đã chạy. | Không cần khóa cho nhánh dự phòng; đặt khóa nếu muốn AI. |
| Chatbot khóa giả | `Chatbot__Groq__ApiKey` hoặc `Chatbot__OpenRouter__ApiKey` giả | Chưa chạy. | Chưa kiểm chứng. | Thử khóa giả trên môi trường staging, ghi status/thời gian và kiểm tra không lộ stack. |
| SMTP giả / AppPassword trống | Cấu hình `EmailSettings__SmtpServer=127.0.0.1`, `__Port=2525`, `__SecureSocket=None` rồi đặt đơn thử | Chưa dựng SMTP giả và chưa đặt đơn. | Chưa kiểm chứng. | Dùng SMTP giả riêng trên staging, kiểm tra HTML và `/Admin/EmailLog`; với Gmail thật đặt `EmailSettings__SenderEmail`, `__AppPassword`, `__SmtpServer`, `__Port`, `__SecureSocket`. |
| Webhook thanh toán | `POST /api/payments/webhook`, ký HMAC-SHA256 trên `<timestamp>.<raw-body>` bằng khóa thử trong biến môi trường | Chữ ký đúng với `{}`: 400 `invalid_payload`, 54 ms; sai: 401 `invalid_signature`, 8 ms; thân 65537 byte: 413 `payload_too_large`, 6 ms. | Đã chạy ba trường hợp; chưa thử đơn hợp lệ. | Đặt `Payments__WebhookSecret`; thử payload gắn đơn chuyển khoản trên staging. |
| Production smoke | Chạy Production trên DB LocalDB đã được Development migrate; `GET /`, `/Catalog`, `/swagger`, `/demo`, `/nope` | Lần lượt 200, 200, 404, 404, 404. Có `X-Content-Type-Options: nosniff`, `X-Frame-Options: SAMEORIGIN`, `Referrer-Policy: strict-origin-when-cross-origin`; `/nope` không thấy chuỗi stack `System.`. | Đã chạy các URL; chưa đo ForwardedHeaders/rate limit hay trang lỗi 500. | Migrate DB trước, đặt `ConnectionStrings__DefaultConnection`; chỉ bật `ForwardedHeaders__Enabled` khi có `ForwardedHeaders__KnownProxies__0` tin cậy, rồi thử rate limit qua proxy thật. |

## Chưa kiểm chứng và cần chạy trên host thật

- **Groq/OpenRouter với khóa thật:** nhóm đặt `Chatbot__Groq__ApiKey` hoặc `Chatbot__OpenRouter__ApiKey` trong biến môi trường host, đăng nhập, gửi `POST /api/chat` kèm CSRF; **NHÓM ĐIỀN:** status ___, thời gian ___, `source` ___, lỗi log ___.
- **Gmail SMTP thật:** nhóm đặt `EmailSettings__SenderEmail`, `EmailSettings__AppPassword`, kiểm tra `__SmtpServer`, `__Port`, `__SecureSocket`, đặt đơn thử và xem `/Admin/EmailLog`; **NHÓM ĐIỀN:** mã đơn thử ___, thư nhận ___, log ___, thời gian ___.
- **Somee/Azure:** triển khai theo [DEPLOY.md](DEPLOY.md) hoặc [DEPLOY_AZURE.md](DEPLOY_AZURE.md), chạy checklist và thử lại các dịch vụ qua domain thật; **NHÓM ĐIỀN:** host ___, ngày ___, kết quả ___, log ___.
- **SignalR, SMTP giả, ngắt mạng, khóa AI giả, ForwardedHeaders/rate limit:** cần chạy lại các bước trong bảng; **NHÓM ĐIỀN:** kết quả và transport/status ___, ngày ___, người thử ___.

## Lỗi phát hiện

Reverse geocoding trả 503 trong cả hai lần thử local. Endpoint xử lý lỗi bằng JSON thân thiện và không làm app dừng; nguyên nhân upstream cần xem log mạng trên host. Tile thử trả 204; chưa đủ bằng chứng kết luận dịch vụ tile hỏng.
