# Sơ đồ luồng dữ liệu

Bắt đầu từ sơ đồ toàn hệ thống để thấy khách, nhân viên và dịch vụ ngoài gửi dữ liệu gì. Các sơ đồ tiếp theo đi vào từng luồng, từ đặt hàng và thanh toán đến nhập kho và tra bảo hành.

## Toàn hệ thống (cấp 0)

```mermaid
flowchart LR
    K[Khách hàng] -->|tìm túi, đặt hàng, yêu cầu thiết kế, hỏi đáp| B((BaSau Bags))
    B -->|danh mục, trạng thái đơn, báo giá, câu trả lời| K
    A[Nhân viên và Admin] -->|cập nhật sản phẩm, phí, đơn, báo giá| B
    B -->|danh sách xử lý, thống kê| A
    N[Ngân hàng hoặc công cụ giả lập] -->|webhook giao dịch có chữ ký| B
    B -->|kết quả tiếp nhận| N
    B <--> D[(SQL Server QL_TuiXach)]
    B -->|thư xác nhận| E[Dịch vụ email]
```

## Cấp 1: đặt hàng và thanh toán

```mermaid
flowchart LR
    K[Khách] -->|giỏ, người nhận, quà tặng, khu vực| C((Checkout))
    C -->|đọc giá, khuyến mãi, tồn| P[(TuiXach, KhuyenMai)]
    C -->|đọc giới hạn lượt và ghi lượt dùng trong giao dịch| U[(KhuyenMaiSuDung)]
    C -->|đọc địa chỉ đã lưu| D[(DiaChiGiaoHang)]
    C -->|đọc phí ship, phí gói quà| S[(PhiVanChuyenKhuVuc, CauHinhCuaHang)]
    C -->|ghi đơn, chi tiết, trừ tồn nguyên tử| O[(DonHang, ChiTietDonHang)]
    C -->|ghi thay đổi trạng thái| L[(DonHangLichSu)]
    O --> Q((VietQR))
    Q -->|mã thanh toán| K
    N[Ngân hàng] -->|timestamp, chữ ký, mã giao dịch, số tiền| W((Kiểm webhook))
    W -->|kiểm replay và mã duy nhất| T[(GiaoDichNganHang)]
    W -->|claim trạng thái, đối soát tiền| O
    O -->|polling trạng thái chỉ chủ đơn| K
    O -->|cần hoàn hoặc xử lý tay| A[Admin]
```

## Cấp 1: yêu cầu thiết kế

```mermaid
flowchart LR
    K[Khách] -->|loại, màu, chất liệu, ngân sách, ảnh| F((Kiểm và tạo yêu cầu))
    F -->|kiểm magic bytes, lưu tên GUID| I[(App_Data/DesignRequests)]
    F -->|lưu trạng thái Mới| R[(YeuCauThietKe, AnhThamKhaoThietKe)]
    A[Nhân viên] -->|báo giá và phản hồi| U((Claim Mới → Đã báo giá))
    U --> R
    R -->|thông báo trạng thái| K
    K -->|chấp nhận hoặc từ chối| V((Claim Đã báo giá → quyết định))
    V --> R
    A -->|hoàn tất| H((Claim Chấp nhận → Hoàn tất))
    H --> R
```

## Cấp 1: chatbot

```mermaid
flowchart LR
    K[Khách đăng nhập] -->|câu hỏi| G((ScopeGuard))
    G --> R((ChatBusinessRouter))
    R -->|đơn, phí ship, cấu hình| D[(DonHang, PhiVanChuyenKhuVuc, CauHinhCuaHang)]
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
  H[Hoàn tất đơn] --> S[(SerialTui)]
  K[Khách tra cứu] --> T[Kiểm mã và giới hạn tốc độ]
  T --> S
  S --> R[Tình trạng và hạn bảo hành]
```
