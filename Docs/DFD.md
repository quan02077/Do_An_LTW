# Sơ đồ luồng dữ liệu

Bắt đầu từ sơ đồ toàn hệ thống để thấy khách, nhân viên và dịch vụ ngoài gửi dữ liệu gì. Các sơ đồ tiếp theo đi vào từng luồng, từ đặt hàng và thanh toán đến nhập kho và tra bảo hành.

## Toàn hệ thống (cấp 0)

```mermaid
flowchart LR
    K[Khách hàng] -->|tìm túi, đặt hàng, hỏi đáp| B((BaSau Bags))
    B -->|danh mục, trạng thái đơn, hạn bảo hành, câu trả lời| K
    A[Nhân viên và Admin] -->|cập nhật sản phẩm, khuyến mãi, trạng thái đơn| B
    B -->|danh sách xử lý, thống kê| A
    N[Ngân hàng hoặc công cụ giả lập] -->|webhook giao dịch có chữ ký| B
    B -->|kết quả tiếp nhận| N
    B <--> D[(SQL Server QL_TuiXach)]
    B -->|thư xác nhận| E[Dịch vụ email]
```

## Cấp 1: đặt hàng và thanh toán

```mermaid
flowchart LR
    K[Khách] -->|giỏ, người nhận, quà tặng| C((Checkout))
    C -->|điền sẵn tên, SĐT, địa chỉ| H[(KhachHang)]
    C -->|đọc giá, khuyến mãi, tồn| P[(TuiXach, KhuyenMai)]
    C -->|đọc giới hạn lượt và ghi lượt dùng trong giao dịch| U[(KhuyenMaiSuDung)]
    C -->|đọc phí gói quà| S[(StoreSettings trong appsettings.json)]
    C -->|ghi đơn, chi tiết, phí vận chuyển 0, trừ tồn nguyên tử| O[(DonHang, ChiTietDonHang)]
    C -->|ghi thay đổi trạng thái| L[(DonHangLichSu)]
    K -->|xác nhận tên, SĐT, địa chỉ /Orders/ConfirmInfo| CF((Xác nhận nhận hàng))
    CF -->|cập nhật XacNhanThongTinLuc| O
    O --> Q((VietQR))
    Q -->|mã thanh toán| K
    N[Ngân hàng] -->|timestamp, chữ ký, mã giao dịch, số tiền| W((Kiểm webhook))
    W -->|kiểm replay và mã duy nhất| T[(GiaoDichNganHang)]
    W -->|claim trạng thái, đối soát tiền| O
    O -->|polling trạng thái chỉ chủ đơn| K
    O -->|cần hoàn hoặc xử lý tay| A[Admin]
```

## Cấp 1: chatbot

```mermaid
flowchart LR
    K[Khách đăng nhập] -->|câu hỏi| G((ScopeGuard))
    G --> R((ChatBusinessRouter))
    R -->|đơn| D[(DonHang)]
    R -->|tư vấn túi và dịp tặng| P((ChatProductSearch))
    P --> T[(TuiXach, DipTang, KhuyenMai)]
    D --> A((Câu trả lời theo mẫu))
    T --> A
    A --> K
```
## Nhập kho

```mermaid
flowchart LR
  N[Nhân viên] --> P[Phiếu nhập kho]
  P --> K[(Sản phẩm và tồn hiện tại)]
  P --> L[(Lịch sử tồn kho)]
  D[Đặt hoặc hủy đơn] --> K
  D --> L
```
## Tra cứu bảo hành

```mermaid
flowchart LR
  A[Khách: mã đơn DHxx và SĐT] --> B[Khớp đơn theo mã và SĐT]
  L[Khách đã đăng nhập: Warranty MyOrder] --> M[Đơn của chính khách]
  B --> C[Đơn Hoàn tất: tên túi, số lượng, ngày đặt]
  M --> C
  C --> D[Hạn bảo hành và thời gian còn lại]
```
