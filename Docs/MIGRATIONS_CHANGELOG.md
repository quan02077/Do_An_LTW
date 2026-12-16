# MIGRATIONS_CHANGELOG – thay đổi CSDL theo migration EF Core

Dự án quản lý schema bằng **EF Core migration** (không còn file `.sql` dựng schema). Nguồn sự thật:
`DoAnLTW/DoAnLTW/Models`, `DbContext_TuiXach` (OnModelCreating) và thư mục `DoAnLTW/DoAnLTW/Migrations/`.

Bản tài liệu SQL cũ (11 bảng chữ thường `taikhoan … chitietdonhang`) đã bị xóa vì lệch hoàn toàn với EF:
tên bảng/cột PascalCase/camelCase, VARCHAR→nvarchar, DATE/DATETIME→datetime2, bỏ DEFAULT GETDATE(), đổi tên CHECK.

## Cách cập nhật DB cho thành viên

1. `git pull` (lấy migration mới).
2. Cập nhật CSDL bằng một trong hai cách:
   - `cd DoAnLTW/DoAnLTW` rồi `dotnet ef database update`
   - hoặc (chỉ ở môi trường Development) chạy app: `DbInitializer` gọi `Database.MigrateAsync()` khi khởi động nên tự áp migration còn thiếu. **Production không tự migrate**: phải chạy `dotnet ef database update` hoặc `dotnet ef migrations script --idempotent` rồi chạy script, xem [DEPLOY.md](DEPLOY.md).
3. CSDL mới hoàn toàn: tạo DB trống (tên khớp `ConnectionStrings:DefaultConnection`) rồi làm bước 2; app tự seed dữ liệu mẫu khi bảng `TuiXachs` trống.
4. Nếu migration báo lỗi dữ liệu (xem cột "Cần làm", ví dụ `AddRaceSafetyConstraints` dừng khi trùng tên đăng nhập/email/tên loại/thương hiệu): xử lý dữ liệu rồi chạy lại.

## Cách xem schema

- Sinh SQL từ toàn bộ migration: `dotnet ef migrations script --idempotent -o schema.sql` (chạy trong `DoAnLTW/DoAnLTW`; chỉ để xem, không commit).
- Sinh SQL theo model hiện tại: `dotnet ef dbcontext script`.
- Đọc trực tiếp: các class trong `Models/` và `OnModelCreating` của `DbContext_TuiXach`; từng thay đổi nằm trong file migration tương ứng.
- Từ điển dữ liệu: `Docs/DATA_DICTIONARY.md`.

## Thay đổi theo từng migration

Mọi migration đều áp bằng `dotnet ef database update` (hoặc khởi động app ở Development). Lưu ý: 2 migration viết tay `20261130120000_SplitBackOfficeRoles` và `20261130150000_AddBirthdayDiscount` không có tệp `.Designer.cs` kèm theo nhưng vẫn có đủ thuộc tính `[DbContext]` và `[Migration]` để chạy `database update` tiến lên bình thường. Tổng số hiện tại trên `main`: **41 migration** (không tính `.Designer.cs` và `ModelSnapshot`).

| Migration | PR / commit | Bảng/cột thêm hoặc đổi | Lý do / tính năng | Cần làm |
|---|---|---|---|---|
| 20261021145911_InitialCreate | commit 87561db | Tạo 11 bảng gốc (PascalCase): TaiKhoans, KhachHangs, ThuongHieus, LoaiTuis, KhuyenMais, TuiXachs, HinhAnhTuis, GioHangs, ChiTietGioHangs, DonHangs, ChiTietDonHangs; index FK | Schema EF ban đầu | `dotnet ef database update` |
| 20261119020807_AddCartOrderCheckConstraints | commit ff59e09 | CHECK: CK_TuiXach_donGia/soLuong, CK_DonHang_tongTien/trangThai, CK_ChiTietGioHang_soLuong, CK_ChiTietDonHang_donGia/soLuong/thanhTien | Chặn dữ liệu âm/sai trạng thái | Migration xoá dòng giỏ có soLuong ≤ 0 trước khi thêm CHECK |
| 20261119023107_AddCheckoutOptionsToDonHang | commit e24b500 | DonHangs: +ghiChu, phuongThucThanhToan, sdtNguoiNhan, tenNguoiNhan; CK_DonHang_phuongThucThanhToan | Tùy chọn khi đặt hàng (COD/chuyển khoản) | Dòng cũ nhận giá trị mặc định/được vá bằng SQL trong migration |
| 20261125051802_ThemTroChuyenNhanVien | commit 11576b1 | Bảng mới CuocTroChuyens, TinNhans (+index) | Chat realtime khách – nhân viên | — |
| 20261128050058_AddIsVip | commit 9e97082 | KhachHangs: +isVip (default 0) | Phân khách VIP | — |
| 20261130120000_SplitBackOfficeRoles | commit 0a6455f | Không đổi cấu trúc; UPDATE TaiKhoans.vaiTro: `Người bán` → `Quản trị viên` (admin) / `Nhân viên bán hàng` | Tách vai trò quản trị/nhân viên | Script/dữ liệu seed phải dùng vai trò mới |
| 20261130150000_AddBirthdayDiscount | commit c63fee9 | KhachHangs: +ngaySinh; KhuyenMais: +maGiamGia (+unique lọc); DonHangs: +maGiamGia, soTienGiamGia; IX_DonHangs_maKH_maGiamGia_ngayDat | Mã giảm giá & ưu đãi sinh nhật | — |
| 20261202162003_AddNgayLeCache | commit 39b05ba | Bảng mới NgayLeCache | Cache ngày lễ | — |
| 20261203022713_AddBannerAnhCache | commit 1baa293 | Bảng mới BannerAnhCache | Cache ảnh banner | — |
| 20261203023148_ExtendBannerAnhCache | commit 732829c | BannerAnhCache: +ContentType (default `image/jpeg`), Khoa (unique lọc), NguonAnh (default `pixabay`) | Cache ảnh theo khóa dịp lễ | — |
| 20261212075154_AddOrderPaymentStatus | commit 5f2bb36 | DonHangs: +trangThaiThanhToan (default `ChuaThanhToan`), ngayThanhToan; CK_DonHang_trangThaiThanhToan | Thanh toán VietQR | — |
| 20261212163016_AddReviewsAndWishlist | PR #68 | Bảng mới DanhGias (unique maKH+maTui, CK soSao 1-5), YeuThichs | Đánh giá & yêu thích | — |
| 20261212202313_AddRaceSafetyConstraints | PR #71 | TuiXachs: +RowVersion (rowversion); DonHangs: +khoaDatHang (unique lọc); unique IX_TaiKhoans_tenDangNhap, IX_ThuongHieus_tenThuongHieu, IX_LoaiTuis_tenLoai, IX_KhachHangs_email; FK TuiXachs→LoaiTuis/ThuongHieus, ChiTietDonHangs→TuiXachs đổi sang NO ACTION | Chống đua dữ liệu / đặt hàng trùng | **Migration dừng (THROW 50001-50004)** nếu trùng tenDangNhap/email/tenLoai/tenThuongHieu: xử lý trùng rồi chạy lại |
| 20261212202754_AddApiCache | PR #71 | Bảng mới ApiCache (3 index) | Lưu cache mọi API ngoài vào DB | — |
| 20261212210247_AddPasswordResetTokens | PR #72 | Bảng mới PasswordResetTokens | Token đặt lại mật khẩu trong DB | — |
| 20261212210506_AddAccountPhienQuyen | PR #72 | TaiKhoans: +PhienQuyen (default 1) | Gỡ quyền có hiệu lực ngay | — |
| 20261213000849_AddStoreSettings | PR #74 | Bảng mới CauHinhCuaHang, NhatKyCauHinh | Cấu hình cửa hàng + nhật ký sửa *(đã gỡ ở PR #108)* | Đã xóa bảng tại `20261215152829_MoveStoreSettingsToConfiguration` |
| 20261213001210_AddGiftAndScheduledDelivery | PR #74 | DonHangs: +laQuaTang, goiQua, phiGoiQua, anGiaTrenPhieu, loiNhanThiep, ngayHenGiao, khungGioGiao; CK_DonHang_khungGioGiao/phiGoiQua | Đặt quà tặng, hẹn giờ giao | — |
| 20261213001559_AddRegionalShippingFees | PR #74 | DonHangs: +phiVanChuyen, khuVucGiao, thoiGianGiaoDuKien; CK_DonHang_phiVanChuyen; bảng mới PhiVanChuyenKhuVuc | Phí ship theo khu vực *(bảng vùng đã gỡ ở PR #108)* | Đã xóa bảng `PhiVanChuyenKhuVuc` tại `20261215152829_MoveStoreSettingsToConfiguration` |
| 20261213001903_AddBankWebhookTransactions | PR #74 | DonHangs: +canHoanTien, canXuLyThanhToan; bảng mới GiaoDichNganHang | Webhook giao dịch ngân hàng | — |
| 20261213002321_AddGiftOccasions | PR #74 | Bảng mới DipTangs, TuiXachDipTang | Dịp tặng quà | — |
| 20261213002907_AddComputedProductBadges | PR #74 | TuiXachs: +NgayTao (default 0001-01-01) | Badge tính tự động (hàng mới…) | Dòng cũ có NgayTao = 0001-01-01 |
| 20261213003332_AddProductSpecifications | PR #74 | Bảng mới ThongSoTuis | Thông số túi | — |
| 20261213003836_AddCustomDesignRequests | PR #74 | Bảng mới YeuCauThietKes, AnhThamKhaoThietKes | Yêu cầu thiết kế riêng | — |
| 20261213010438_AddStockLedgerAndReceipts | PR #74 | Bảng mới LichSuTonKhos, PhieuNhapKhos, DongPhieuNhapKhos | Sổ kho + phiếu nhập | Migration nạp bút toán "Đầu kỳ" từ TuiXachs.soLuong |
| 20261213011453_AddBagWarrantySerials | PR #75 | Bảng mới SerialTuis | Serial bảo hành | — |
| 20261213021239_AddTradeInRequests | PR #75 | Bảng mới BangGiaThuCus, YeuCauThuCus, AnhThuCus | Thu cũ đổi mới *(lịch sử — đã gỡ ở `20261216032256_DropTradeIn`)* | — |
| 20261213021423_AddPromotionUsageLimits | PR #75 | KhuyenMais: +GioiHanMoiNguoi (default 0), TongLuotToiDa, DonToiThieu; bảng mới KhuyenMaiSuDungs | Giới hạn lượt dùng mã | Migration backfill KhuyenMaiSuDungs từ đơn đã dùng mã |
| 20261213021630_AddAddressBook | PR #75 | Bảng mới DiaChiGiaoHangs (unique lọc địa chỉ mặc định) | Sổ địa chỉ *(lịch sử — đã gỡ ở `20261216052027_DropAddressBook`)* | — |
| 20261213021822_AddOrderTimeline | PR #75 | Bảng mới DonHangLichSus | Timeline đơn hàng | Migration backfill timeline từ DonHangs |
| 20261213022247_AddInstallmentPlans | PR #75 | Bảng mới GoiTraGops | Trả góp | — |
| 20261213022512_AddEmailVerification | PR #75 | TaiKhoans: +EmailDaXacMinh (default 1); bảng mới MaXacMinhEmails, NhatKyEmails | Xác minh email OTP | Tài khoản cũ mặc định đã xác minh |
| 20261215145201_MergeVerificationCodes | Gộp bảng mã xác thực | Tạo `MaXacThucs` thay cho `MaXacMinhEmails` và `PasswordResetTokens`; chép dữ liệu ở cả `Up` và `Down` | Còn 39 `DbSet` | Không lưu mã OTP hay token dạng văn bản thuần |
| 20261215152829_MoveStoreSettingsToConfiguration | Chuyển `StoreSettings` sang cấu hình | Bỏ `CauHinhCuaHang`, `NhatKyCauHinh` và `PhiVanChuyenKhuVuc`; `Down` tạo lại ràng buộc và chỉ mục không kèm dữ liệu | Còn 36 `DbSet`; chép cấu hình DB sang biến môi trường trước khi `Up` | `Up` xóa vĩnh viễn dữ liệu ba bảng |
| 20261216032256_DropTradeIn | Gỡ thu cũ đổi mới | Bỏ `AnhThuCus`, `BangGiaThuCus`, `YeuCauThuCus`; `Down` tạo lại bảng, FK và chỉ mục | Còn 33 `DbSet`; khuyến mãi thường giữ nguyên | `Up` xóa vĩnh viễn dữ liệu ba bảng; `Down` không khôi phục dòng |
| 20261216034928_DropSerialTui | Gỡ serial bảo hành | Chỉ bỏ `SerialTuis`; `Down` tạo lại cấu trúc, FK và chỉ mục | Còn 32 `DbSet` | `Up` xóa vĩnh viễn dòng serial; `Down` không khôi phục được |
| 20261216041041_DropCustomDesign | Gỡ thiết kế riêng | Bỏ `AnhThamKhaoThietKes`, sau đó bỏ `YeuCauThietKes` | Còn 30 `DbSet`; `Down` chỉ phục hồi lược đồ, không khôi phục dữ liệu | Ảnh đã tải lên trên máy phát triển vẫn giữ trên đĩa |
| 20261216044011_DropApiCacheAndNgayLe | Gỡ bảng cache API và ngày lễ | Bỏ `ApiCache` và `NgayLeCache`; `Down` tạo lại cột và 5 index, không phục hồi dòng dữ liệu | Còn 28 `DbSet`; cache API dùng bộ nhớ, ngày lễ dùng snapshot Tallyfy 2026–2030 | `Up` xóa vĩnh viễn dữ liệu hai bảng |
| 20261216051508_MergeBagSpecsIntoProduct | Gộp thông số vào `TuiXachs` | Chép 6 cột thông số vào `TuiXachs`, thêm CHECK dương, bỏ `ThongSoTuis`; `Down` chép ngược | Còn 27 `DbSet` | Giữ thông số đã có; `Down` chỉ tái tạo dòng có ít nhất một giá trị |
| 20261216052027_DropAddressBook | Gỡ sổ địa chỉ | Bỏ `DiaChiGiaoHangs`; `Down` tạo lại bảng, FK và chỉ mục lọc duy nhất | Còn **26 `DbSet`** (+ 1 bảng nối `TuiXachDipTang` = 27 bảng vật lý) | `Up` xóa dữ liệu sổ địa chỉ; `Down` không khôi phục dòng |
| 20261216130805_AddReceiverInfoConfirmation | Xác nhận thông tin nhận hàng | `DonHangs`: +`XacNhanThongTinLuc` (`datetime2`, nullable) | Lưu mốc khách xác nhận tên/SĐT/địa chỉ nhận hàng trước khi giao | `Up` backfill `XacNhanThongTinLuc = ngayDat` cho các đơn cũ |
