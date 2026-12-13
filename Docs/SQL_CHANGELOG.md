# SQL_CHANGELOG – thay đổi CSDL theo migration

Script đầy đủ: [`quan_ly_tui_xach.sql`](quan_ly_tui_xach.sql) (đánh dấu `[MỚI]` / `[ĐỔI]` ngay trên từng bảng/cột/index).
Nguồn sự thật: `DoAnLTW/DoAnLTW/Models`, `DbContext_TuiXach`, `Migrations/`.

**Khi cập nhật CSDL đã có dữ liệu** (không chạy lại script .sql):

```bash
cd DoAnLTW/DoAnLTW
dotnet ef database update
```

Cột "Cần làm" bên dưới đều là `dotnet ef database update` trừ khi ghi khác. Migration có bước kiểm tra dữ liệu sẽ báo lỗi
và dừng nếu dữ liệu cũ vi phạm (ghi ở cột tương ứng) – xử lý dữ liệu rồi chạy lại.

Bản cũ của script (11 bảng chữ thường `taikhoan … chitietdonhang`) lệch hoàn toàn với EF: tên bảng/cột, VARCHAR→nvarchar,
DATE/DATETIME→datetime2, bỏ DEFAULT GETDATE(), đổi tên CHECK; bỏ `CK_taikhoan_vaitro`, `CK_khuyenmai_phantram`,
`CK_khuyenmai_ngay`, `CK_hinhanhtui_thutu`, `UQ_hinhanhtui_thutu`. Đây là bước `[ĐỔI]` nằm ở `InitialCreate`.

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
| 20261213000849_AddStoreSettings | PR #74 | Bảng mới CauHinhCuaHang, NhatKyCauHinh | Cấu hình cửa hàng + nhật ký sửa | — |
| 20261213001210_AddGiftAndScheduledDelivery | PR #74 | DonHangs: +laQuaTang, goiQua, phiGoiQua, anGiaTrenPhieu, loiNhanThiep, ngayHenGiao, khungGioGiao; CK_DonHang_khungGioGiao/phiGoiQua | Đặt quà tặng, hẹn giờ giao | — |
| 20261213001559_AddRegionalShippingFees | PR #74 | DonHangs: +phiVanChuyen, khuVucGiao, thoiGianGiaoDuKien; CK_DonHang_phiVanChuyen; bảng mới PhiVanChuyenKhuVuc | Phí ship theo khu vực | — |
| 20261213001903_AddBankWebhookTransactions | PR #74 | DonHangs: +canHoanTien, canXuLyThanhToan; bảng mới GiaoDichNganHang | Webhook giao dịch ngân hàng | — |
| 20261213002321_AddGiftOccasions | PR #74 | Bảng mới DipTangs, TuiXachDipTang | Dịp tặng quà | — |
| 20261213002907_AddComputedProductBadges | PR #74 | TuiXachs: +NgayTao (default 0001-01-01) | Badge tính tự động (hàng mới…) | Dòng cũ có NgayTao = 0001-01-01 |
| 20261213003332_AddProductSpecifications | PR #74 | Bảng mới ThongSoTuis | Thông số túi | — |
| 20261213003836_AddCustomDesignRequests | PR #74 | Bảng mới YeuCauThietKes, AnhThamKhaoThietKes | Yêu cầu thiết kế riêng | — |
| 20261213010438_AddStockLedgerAndReceipts | PR #74 | Bảng mới LichSuTonKhos, PhieuNhapKhos, DongPhieuNhapKhos | Sổ kho + phiếu nhập | Migration nạp bút toán "Đầu kỳ" từ TuiXachs.soLuong |
| 20261213011453_AddBagWarrantySerials | PR #75 | Bảng mới SerialTuis | Serial bảo hành | — |
| 20261213021239_AddTradeInRequests | PR #75 | Bảng mới BangGiaThuCus, YeuCauThuCus, AnhThuCus | Thu cũ đổi mới | — |
| 20261213021423_AddPromotionUsageLimits | PR #75 | KhuyenMais: +GioiHanMoiNguoi (default 0), TongLuotToiDa, DonToiThieu; bảng mới KhuyenMaiSuDungs | Giới hạn lượt dùng mã | Migration backfill KhuyenMaiSuDungs từ đơn đã dùng mã |
| 20261213021630_AddAddressBook | PR #75 | Bảng mới DiaChiGiaoHangs (unique lọc địa chỉ mặc định) | Sổ địa chỉ | — |
| 20261213021822_AddOrderTimeline | PR #75 | Bảng mới DonHangLichSus | Timeline đơn hàng | Migration backfill timeline từ DonHangs |
| 20261213022247_AddInstallmentPlans | PR #75 | Bảng mới GoiTraGops | Trả góp | — |
| 20261213022512_AddEmailVerification | PR #75 | TaiKhoans: +EmailDaXacMinh (default 1); bảng mới MaXacMinhEmails, NhatKyEmails | Xác minh email OTP | Tài khoản cũ mặc định đã xác minh |

## Kết quả đối chiếu script với `dotnet ef database update`

Thực hiện ngày 2026-12-13 trên `(localdb)\MSSQLLocalDB` bằng hai DB tạm (đã DROP, không động tới `QL_TuiXach`):

1. DB A: `dotnet ef database update` (32 migration).
2. DB B: DB trống chạy `quan_ly_tui_xach.sql` (`sqlcmd -f 65001`) → **thành công, 0 lỗi**; nạp 15 túi, 45 ảnh, 32 dòng `__EFMigrationsHistory`.
3. So sánh qua `sys.*` (cột: kiểu/độ dài/null/identity/default; PK; index kèm unique+filter+cột; CHECK; FK + ON DELETE): **460/460 dòng giống hệt, không còn khác biệt**.
4. `dotnet ef database update` chạy trên DB B → "No migrations were applied. The database is already up to date."

Ghi chú lệch giữa **snapshot model** và **DB thật** (script theo DB thật do migration sinh):
- `IX_DonHangs_maKH` còn trong DB do InitialCreate nhưng snapshot/`dbcontext script` không liệt kê (migration AddBirthdayDiscount không DROP). Script vẫn tạo để khớp DB migrate.
- Cột thêm bằng migration có `DEFAULT` (vd. `isVip`, `PhienQuyen`, `NgayTao`) còn `dbcontext script` thì không; script theo bản migration.
- Dữ liệu mẫu: `matKhau` chỉ là giá trị giữ chỗ (app băm khi khởi động); nên để app tự seed (bảng TuiXachs trống) hoặc đặt lại mật khẩu.
