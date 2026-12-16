using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using DoAnLTW.Models;
using DoAnLTW.Services;
using DoAnLTW.Constants;

namespace DoAnLTW.Data;

public static class DbInitializer
{
    public const string DemoPassword = "123456";
    // Hành vi Development cũ: migrate + seed với mật khẩu demo mặc định.
    public static Task InitializeAsync(IServiceProvider serviceProvider) =>
        InitializeAsync(serviceProvider, new DatabaseStartupOptions(true, true, null, null, null, true));

    /// <summary>
    /// Khởi tạo CSDL theo cờ cấu hình. Không bao giờ ném lỗi ra ngoài: lỗi được ghi log rõ để app vẫn lên được và
    /// người vận hành đọc log thay vì gặp trang trắng. Trả về true nếu các bước được yêu cầu đều chạy xong.
    /// </summary>
    public static async Task<bool> InitializeAsync(IServiceProvider serviceProvider, DatabaseStartupOptions options)
    {
        using var scope = serviceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DbContext_TuiXach>();
        var passwordService = scope.ServiceProvider.GetRequiredService<IPasswordService>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(DbInitializer));

        if (options.MigrateOnStartup)
        {
            try
            {
                logger.LogInformation("Database:MigrateOnStartup=true: đang áp dụng migration (MigrateAsync)...");
                await db.Database.MigrateAsync();
                logger.LogInformation("Migration hoàn tất.");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "MIGRATE THẤT BẠI: kiểm tra chuỗi kết nối ConnectionStrings:DefaultConnection và quyền DDL của tài khoản DB. " +
                    "Có thể tạo schema bằng script SQL idempotent (xem Docs/DEPLOY.md mục 2). Các bước seed bị bỏ qua.");
                return false;
            }
        }

        if (!options.SeedDemoData) return true;

        var adminPw = options.Resolve(options.AdminPassword);
        var customerPw = options.Resolve(options.CustomerPassword);
        var staffPw = options.Resolve(options.StaffPassword);
        if (adminPw is null || customerPw is null)
        {
            logger.LogError("Database:SeedDemoData=true nhưng thiếu Demo:AdminPassword hoặc Demo:CustomerPassword (tối thiểu {Min} ký tự, không được là placeholder). " +
                "Bỏ qua seed: repo không chứa mật khẩu demo cho môi trường ngoài Development.", DatabaseStartupOptions.MinPasswordLength);
            return false;
        }
        if (!options.IsDevelopment)
            logger.LogWarning("!!!! SEED DỮ LIỆU DEMO ĐANG CHẠY NGOÀI DEVELOPMENT (Database:SeedDemoData=true). Tài khoản admin/khách demo sẽ được tạo với mật khẩu từ cấu hình. " +
                "Chỉ dùng cho buổi demo; tắt cờ này và đổi mật khẩu sau khi xong. !!!!");

        try
        {
            // chạy cả khi CSDL đã có dữ liệu: chuyển mật khẩu plaintext cũ sang dạng hash.
            await HashLegacyPasswordsAsync(db, passwordService);
            await SeedOccasionsAsync(db);
            await SeedInstallmentPlansAsync(db);
            await SeedProductSpecsAsync(db);
            await SeedInstallmentDemoPriceAsync(db);
            await SeedStaffAccountAsync(db, passwordService, staffPw, options.IsDevelopment, logger);

            if (await db.TuiXachs.AnyAsync())
            {
                await SeedReviewDemoAsync(db);
                Console.WriteLine("[DbInitializer] CSDL đã có sẵn dữ liệu, bỏ qua bước Seed.");
                return true;
            }

            Console.WriteLine("[DbInitializer] Bắt đầu nạp dữ liệu mẫu (Seeder)...");

            // nạp tài khoản (1 quản trị viên, 5 khách hàng)
            var admin = new TaiKhoan { tenDangNhap = "admin", vaiTro = Roles.Admin };
            var tk1 = new TaiKhoan { tenDangNhap = "minhquan", vaiTro = Roles.Customer };
            var tk2 = new TaiKhoan { tenDangNhap = "ngocanh", vaiTro = Roles.Customer };
            var tk3 = new TaiKhoan { tenDangNhap = "thanhhoa", vaiTro = Roles.Customer };
            var tk4 = new TaiKhoan { tenDangNhap = "quanghuy", vaiTro = Roles.Customer };
            var tk5 = new TaiKhoan { tenDangNhap = "thimai", vaiTro = Roles.Customer };

            // mật khẩu demo vẫn là 123456 nhưng được lưu dưới dạng hash
            foreach (var tk in new[] { admin, tk1, tk2, tk3, tk4, tk5 })
            {
                tk.matKhau = passwordService.Hash(tk, ReferenceEquals(tk, admin) ? adminPw : customerPw);
            }

            db.TaiKhoans.AddRange(admin, tk1, tk2, tk3, tk4, tk5);
            await db.SaveChangesAsync();

            // nạp thông tin khách hàng liên kết với từng tài khoản
            db.KhachHangs.AddRange(
                new KhachHang { maTK = tk1.maTK, hoTen = "Nguyễn Nhật Minh Quân", email = "minhquan@gmail.com", sdt = "0901234567", diaChi = "TP. Hồ Chí Minh" },
                new KhachHang { maTK = tk2.maTK, hoTen = "Trần Ngọc Anh", email = "ngocanh@gmail.com", sdt = "0912345678", diaChi = "Bình Dương" },
                new KhachHang { maTK = tk3.maTK, hoTen = "Lê Thanh Hòa", email = "thanhhoa@gmail.com", sdt = "0923456789", diaChi = "Đồng Nai" },
                new KhachHang { maTK = tk4.maTK, hoTen = "Phạm Quang Huy", email = "quanghuy@gmail.com", sdt = "0934567890", diaChi = "Long An" },
                new KhachHang { maTK = tk5.maTK, hoTen = "Võ Thị Mai", email = "thimai@gmail.com", sdt = "0945678901", diaChi = "TP. Hồ Chí Minh" }
            );
            await db.SaveChangesAsync();

            // nạp 5 thương hiệu
            var thCK = new ThuongHieu { tenThuongHieu = "CHARLES & KEITH" };
            var thNatoli = new ThuongHieu { tenThuongHieu = "Natoli" };
            var thPedro = new ThuongHieu { tenThuongHieu = "Pedro" };
            var thElly = new ThuongHieu { tenThuongHieu = "ELLY" };
            var thJamlos = new ThuongHieu { tenThuongHieu = "Jamlos" };

            db.ThuongHieus.AddRange(thCK, thNatoli, thPedro, thElly, thJamlos);
            await db.SaveChangesAsync();

            // nạp 6 loại túi
            var ltBalo = new LoaiTui { tenLoai = "Balo" };
            var ltDeoCheo = new LoaiTui { tenLoai = "Túi đeo chéo" };
            var ltTote = new LoaiTui { tenLoai = "Túi tote" };
            var ltTiec = new LoaiTui { tenLoai = "Túi dự tiệc" };
            var ltDeoVai = new LoaiTui { tenLoai = "Túi đeo vai" };
            var ltClutch = new LoaiTui { tenLoai = "Clutch" };

            db.LoaiTuis.AddRange(ltBalo, ltDeoCheo, ltTote, ltTiec, ltDeoVai, ltClutch);
            await db.SaveChangesAsync();

            // nạp 5 chương trình khuyến mãi
            var seedStart = VietnamTime.Now.Date.AddDays(-30);
            var seedEnd = VietnamTime.Now.Date.AddDays(90);
            var km1 = new KhuyenMai { tenKM = "Khuyến mãi tháng 9", phanTramGiam = 10, ngayBatDau = seedStart, ngayKetThuc = seedEnd, trangThai = true };
            var km2 = new KhuyenMai { tenKM = "Sale cuối tuần", phanTramGiam = 15, ngayBatDau = seedStart, ngayKetThuc = seedEnd, trangThai = true };
            var km3 = new KhuyenMai { tenKM = "Ưu đãi khách hàng mới", phanTramGiam = 20, ngayBatDau = seedStart, ngayKetThuc = seedEnd, trangThai = true };
            var km4 = new KhuyenMai { tenKM = "Sale mùa thu", phanTramGiam = 25, ngayBatDau = seedStart, ngayKetThuc = seedEnd, trangThai = true };
            var km5 = new KhuyenMai { tenKM = "Siêu sale cuối năm", phanTramGiam = 30, ngayBatDau = seedStart, ngayKetThuc = seedEnd, trangThai = true };

            db.KhuyenMais.AddRange(km1, km2, km3, km4, km5);
            await db.SaveChangesAsync();

            // nạp 15 túi xách kèm badge và mã khuyến mãi
            var t1 = new TuiXach { tenTui = "Túi đeo chéo nữ CHARLES & KEITH", maThuongHieu = thCK.maThuongHieu, maLoai = ltDeoCheo.maLoai, donGia = 1599000, soLuong = 10, moTa = "Túi đeo chéo thiết kế hiện đại, phù hợp sử dụng hằng ngày.", badge = null, maKM = km1.maKM };
            var t2 = new TuiXach { tenTui = "Túi đeo vai nữ CHARLES & KEITH", maThuongHieu = thCK.maThuongHieu, maLoai = ltDeoVai.maLoai, donGia = 1899000, soLuong = 8, moTa = "Túi đeo vai phong cách thanh lịch, phù hợp đi làm và đi chơi.", badge = "VIP", maKM = km2.maKM };
            var t3 = new TuiXach { tenTui = "Clutch dự tiệc nữ CHARLES & KEITH", maThuongHieu = thCK.maThuongHieu, maLoai = ltClutch.maLoai, donGia = 1999000, soLuong = 6, moTa = "Clutch thiết kế sang trọng, phù hợp các buổi tiệc và sự kiện.", badge = null, maKM = km3.maKM };
            var t4 = new TuiXach { tenTui = "Túi đeo chéo nữ Natoli", maThuongHieu = thNatoli.maThuongHieu, maLoai = ltDeoCheo.maLoai, donGia = 599000, soLuong = 15, moTa = "Túi đeo chéo nữ thiết kế trẻ trung, phù hợp sử dụng hằng ngày.", badge = "VIP", maKM = km1.maKM };
            var t5 = new TuiXach { tenTui = "Túi tote nam nữ Natoli", maThuongHieu = thNatoli.maThuongHieu, maLoai = ltTote.maLoai, donGia = 699000, soLuong = 12, moTa = "Túi tote thiết kế đơn giản, phù hợp cho cả nam và nữ.", badge = null, maKM = km2.maKM };
            var t6 = new TuiXach { tenTui = "Balo nam Natoli", maThuongHieu = thNatoli.maThuongHieu, maLoai = ltBalo.maLoai, donGia = 799000, soLuong = 10, moTa = "Balo nam kiểu dáng năng động, phù hợp đi học và đi làm.", badge = null, maKM = km3.maKM };
            var t7 = new TuiXach { tenTui = "Túi đeo chéo nam nữ Pedro", maThuongHieu = thPedro.maThuongHieu, maLoai = ltDeoCheo.maLoai, donGia = 799000, soLuong = 12, moTa = "Túi đeo chéo thiết kế hiện đại, phù hợp cho cả nam và nữ.", badge = "VIP", maKM = km1.maKM };
            var t8 = new TuiXach { tenTui = "Túi đeo vai nam Pedro", maThuongHieu = thPedro.maThuongHieu, maLoai = ltDeoVai.maLoai, donGia = 899000, soLuong = 10, moTa = "Túi đeo vai nam thiết kế thanh lịch, phù hợp đi làm và đi chơi.", badge = null, maKM = km2.maKM };
            var t9 = new TuiXach { tenTui = "Clutch dự tiệc nữ Pedro", maThuongHieu = thPedro.maThuongHieu, maLoai = ltClutch.maLoai, donGia = 999000, soLuong = 8, moTa = "Clutch thiết kế sang trọng, phù hợp các sự kiện.", badge = null, maKM = km4.maKM };
            var t10 = new TuiXach { tenTui = "Túi đeo chéo nữ ELLY", maThuongHieu = thElly.maThuongHieu, maLoai = ltDeoCheo.maLoai, donGia = 899000, soLuong = 10, moTa = "Túi đeo chéo nữ thiết kế sang trọng, phù hợp nhiều dịp.", badge = "VIP", maKM = km1.maKM };
            var t11 = new TuiXach { tenTui = "Túi đeo vai nữ ELLY", maThuongHieu = thElly.maThuongHieu, maLoai = ltDeoVai.maLoai, donGia = 1099000, soLuong = 8, moTa = "Túi đeo vai phong cách thanh lịch, phù hợp đi làm và dự tiệc.", badge = null, maKM = km3.maKM };
            var t12 = new TuiXach { tenTui = "Balo nam nữ ELLY", maThuongHieu = thElly.maThuongHieu, maLoai = ltBalo.maLoai, donGia = 1199000, soLuong = 7, moTa = "Balo thiết kế hiện đại, phù hợp cho cả nam và nữ.", badge = null, maKM = km4.maKM };
            var t13 = new TuiXach { tenTui = "Balo nam Jamlos", maThuongHieu = thJamlos.maThuongHieu, maLoai = ltBalo.maLoai, donGia = 699000, soLuong = 15, moTa = "Balo nam phong cách năng động, phù hợp đi học và đi làm.", badge = "Cao cấp", maKM = null };
            var t14 = new TuiXach { tenTui = "Túi đeo chéo nam nữ Jamlos", maThuongHieu = thJamlos.maThuongHieu, maLoai = ltDeoCheo.maLoai, donGia = 499000, soLuong = 18, moTa = "Túi đeo chéo thiết kế nhỏ gọn, phù hợp cho cả nam và nữ.", badge = null, maKM = km2.maKM };
            var t15 = new TuiXach { tenTui = "Túi tote nam nữ Jamlos", maThuongHieu = thJamlos.maThuongHieu, maLoai = ltTote.maLoai, donGia = 599000, soLuong = 12, moTa = "Túi tote thiết kế đơn giản, tiện dụng và năng động.", badge = "VIP", maKM = null };

            var allTuis = new[] { t1, t2, t3, t4, t5, t6, t7, t8, t9, t10, t11, t12, t13, t14, t15 };
            db.TuiXachs.AddRange(allTuis);
            await db.SaveChangesAsync();
            await SeedOccasionsAsync(db);
            await SeedInstallmentPlansAsync(db);
            await SeedProductSpecsAsync(db);
            await SeedInstallmentDemoPriceAsync(db);

            // nạp 45 hình ảnh túi (3 góc ảnh / túi)
            var hinhAnhs = new List<HinhAnhTui>();
            for (int i = 0; i < allTuis.Length; i++)
            {
                int tuiNum = i + 1;
                int maTuiId = allTuis[i].maTui;
                hinhAnhs.Add(new HinhAnhTui { maTui = maTuiId, tenHinhAnh = $"tui{tuiNum}_1.png", laAnhChinh = true, thuTu = 1 });
                hinhAnhs.Add(new HinhAnhTui { maTui = maTuiId, tenHinhAnh = $"tui{tuiNum}_2.png", laAnhChinh = false, thuTu = 2 });
                hinhAnhs.Add(new HinhAnhTui { maTui = maTuiId, tenHinhAnh = $"tui{tuiNum}_3.png", laAnhChinh = false, thuTu = 3 });
            }
            db.HinhAnhTuis.AddRange(hinhAnhs);
            await db.SaveChangesAsync();

            await SeedReviewDemoAsync(db);

            Console.WriteLine("[DbInitializer] Nạp dữ liệu mẫu Seeder thành công!");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Không thể nạp dữ liệu mẫu.");
            return false;
        }
        return true;
    }

    // Tài khoản nhân viên demo (chat hỗ trợ, quét QR): chỉ tạo khi có mật khẩu cấu hình; Development không tự thêm để giữ nguyên dữ liệu cũ.
    private static async Task SeedStaffAccountAsync(DbContext_TuiXach db, IPasswordService passwordService, string? password, bool isDevelopment, ILogger logger)
    {
        if (password is null || (isDevelopment && password == DemoPassword)) return;
        if (await db.TaiKhoans.AnyAsync(x => x.tenDangNhap == "nhanvien")) return;
        var staff = new TaiKhoan { tenDangNhap = "nhanvien", vaiTro = Roles.Staff };
        staff.matKhau = passwordService.Hash(staff, password);
        db.TaiKhoans.Add(staff);
        await db.SaveChangesAsync();
        logger.LogInformation("Đã tạo tài khoản nhân viên demo 'nhanvien'.");
    }

    // Đơn demo riêng để thử đánh giá; không thay đổi tồn kho hay đơn thật.
    // gói trả góp tham khảo mặc định (idempotent: không ghi đè gói Admin đã chỉnh)
    private static async Task SeedInstallmentPlansAsync(DbContext_TuiXach db)
    {
        var defaults = new (int Thang, decimal Lai, decimal Phi)[] { (3, 0m, 0m), (6, 0m, 1.5m), (12, 12m, 0m) };
        var existing = await db.GoiTraGops.Select(x => x.SoThang).ToListAsync();
        foreach (var d in defaults.Where(x => !existing.Contains(x.Thang)))
            db.GoiTraGops.Add(new GoiTraGop { SoThang = d.Thang, LaiSuatNamPhanTram = d.Lai, PhiPhanTram = d.Phi });
        await db.SaveChangesAsync();
    }

    private static async Task SeedOccasionsAsync(DbContext_TuiXach db)
    {
        var defaults = new (string Slug, string Ten)[]
        {
            ("sinh-nhat", "Sinh nhật"), ("tot-nghiep", "Tốt nghiệp"),
            ("cong-so", "Quà công sở"), ("ky-niem", "Kỷ niệm"),
            ("tan-gia", "Tân gia"), ("tang-me", "Quà tặng mẹ")
        };
        var existing = await db.DipTangs.Select(x => x.Slug).ToListAsync();
        foreach (var item in defaults.Where(x => !existing.Contains(x.Slug)))
            db.DipTangs.Add(new DipTang { Slug = item.Slug, Ten = item.Ten });
        await db.SaveChangesAsync();
        // FEAT-DEMO: chỉ gắn dịp cho mẫu seed nhận diện bằng tên, không thay đổi sản phẩm người dùng tạo.
        var demoNames = new[] { "Túi đeo chéo nữ CHARLES & KEITH", "Túi đeo vai nữ CHARLES & KEITH", "Balo nam Natoli" };
        var demoProducts = await db.TuiXachs.Include(x => x.DipTangs).Where(x => demoNames.Contains(x.tenTui)).ToListAsync();
        var occasions = await db.DipTangs.ToListAsync();
        foreach (var product in demoProducts)
        {
            var slugs = product.tenTui.Contains("Balo", StringComparison.Ordinal) ? new[] { "tot-nghiep", "cong-so" }
                : new[] { "sinh-nhat", "tang-me", "ky-niem" };
            foreach (var occasion in occasions.Where(x => slugs.Contains(x.Slug) && product.DipTangs.All(d => d.Id != x.Id)))
                product.DipTangs.Add(occasion);
        }
        await db.SaveChangesAsync();
    }

    private static async Task SeedProductSpecsAsync(DbContext_TuiXach db)
    {
        // FEAT-DEMO: chỉ bổ sung thông số cho ba sản phẩm mẫu khi chưa có bản ghi.
        var specs = new (string Name, string Material, string Color, decimal Width, decimal Height, decimal Depth, int Weight)[]
        {
            ("Túi đeo chéo nữ CHARLES & KEITH", "Da tổng hợp", "Đen", 24, 16, 8, 420),
            ("Túi đeo vai nữ CHARLES & KEITH", "Da tổng hợp", "Nâu", 30, 22, 11, 610),
            ("Balo nam Natoli", "Vải polyester", "Xám", 32, 44, 15, 820)
        };
        foreach (var item in specs)
        {
            var product = await db.TuiXachs.FirstOrDefaultAsync(x => x.tenTui == item.Name);
            if (product is null || product.ChatLieu is not null || product.MauSac is not null ||
                product.RongCm is not null || product.CaoCm is not null || product.SauCm is not null || product.TrongLuongGram is not null) continue;
            product.ChatLieu = item.Material; product.MauSac = item.Color;
            product.RongCm = item.Width; product.CaoCm = item.Height; product.SauCm = item.Depth; product.TrongLuongGram = item.Weight;
        }
        await db.SaveChangesAsync();
    }

    // Chỉ nâng giá mẫu gốc; giữ nguyên nếu quản trị viên đã chỉnh giá.
    public static async Task SeedInstallmentDemoPriceAsync(DbContext_TuiXach db)
    {
        var product = await db.TuiXachs.FirstOrDefaultAsync(x => x.tenTui == "Túi đeo vai nữ CHARLES & KEITH");
        if (product is null || product.donGia != 1899000m) return;
        product.donGia = 3500000m;
        await db.SaveChangesAsync();
    }

    // Đơn demo riêng để thử đánh giá; không thay đổi tồn kho hay đơn thật.
    private static async Task SeedReviewDemoAsync(DbContext_TuiXach db)
    {
        const string marker = "SEED-DEMO-REVIEW";
        if (await db.DonHangs.AnyAsync(x => x.ghiChu == marker)) return;

        var names = new[] { "thanhhoa", "quanghuy", "thimai" };
        var customers = await db.KhachHangs.Include(x => x.TaiKhoan)
            .Where(x => x.TaiKhoan != null && names.Contains(x.TaiKhoan.tenDangNhap))
            .ToDictionaryAsync(x => x.TaiKhoan!.tenDangNhap);
        var bags = await db.TuiXachs.Where(x => x.tenTui == "Túi đeo chéo nữ CHARLES & KEITH" || x.tenTui == "Túi đeo vai nữ CHARLES & KEITH")
            .ToDictionaryAsync(x => x.tenTui);
        if (customers.Count != 3 || bags.Count != 2) return;

        var first = bags["Túi đeo chéo nữ CHARLES & KEITH"];
        var second = bags["Túi đeo vai nữ CHARLES & KEITH"];
        var samples = new[]
        {
            (User: "thanhhoa", FirstStars: 5, FirstText: "Túi gọn đẹp, đường may chắc chắn. Mình dùng đi làm rất tiện.", SecondStars: 4, SecondText: "Màu sắc dễ phối đồ, quai đeo hơi dài với mình."),
            (User: "quanghuy", FirstStars: 4, FirstText: "Chất liệu ổn, ngăn túi đủ rộng cho đồ dùng hằng ngày.", SecondStars: 5, SecondText: "Đóng gói cẩn thận, túi giống ảnh và mang rất thoải mái."),
            (User: "thimai", FirstStars: 3, FirstText: "Kiểu dáng đẹp nhưng kích thước nhỏ hơn mình tưởng.", SecondStars: 5, SecondText: "Túi thanh lịch, chất liệu mềm và rất hợp đi chơi.")
        };

        await using var transaction = await db.Database.BeginTransactionAsync();
        foreach (var sample in samples)
        {
            var customer = customers[sample.User];
            var order = new DonHang
            {
                maKH = customer.maKH, ngayDat = VietnamTime.Now.AddDays(-10), ngayThanhToan = VietnamTime.Now.AddDays(-9),
                trangThai = OrderStatus.HoanTat, trangThaiThanhToan = PaymentStatus.DaThanhToan,
                phuongThucThanhToan = PaymentMethod.COD, tongTien = first.donGia + second.donGia,
                diaChiNhan = customer.diaChi ?? "TP. Hồ Chí Minh", tenNguoiNhan = customer.hoTen,
                sdtNguoiNhan = customer.sdt ?? "0900000000", ghiChu = marker,
                ChiTietDonHangs = new List<ChiTietDonHang>
                {
                    new() { maTui = first.maTui, soLuong = 1, donGia = first.donGia, thanhTien = first.donGia },
                    new() { maTui = second.maTui, soLuong = 1, donGia = second.donGia, thanhTien = second.donGia }
                }
            };
            db.DonHangs.Add(order);
            if (!await db.DanhGias.AnyAsync(x => x.maKH == customer.maKH && x.maTui == first.maTui))
                db.DanhGias.Add(new DanhGia { maKH = customer.maKH, maTui = first.maTui, soSao = sample.FirstStars, noiDung = sample.FirstText, ngayTao = VietnamTime.Now.AddDays(-8) });
            if (!await db.DanhGias.AnyAsync(x => x.maKH == customer.maKH && x.maTui == second.maTui))
                db.DanhGias.Add(new DanhGia { maKH = customer.maKH, maTui = second.maTui, soSao = sample.SecondStars, noiDung = sample.SecondText, ngayTao = VietnamTime.Now.AddDays(-7) });
        }
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        Console.WriteLine("[DbInitializer] Đã nạp đơn và đánh giá demo.");
    }

    // tương thích dữ liệu cũ: tài khoản nào còn lưu mật khẩu plaintext thì hash lại chính giá trị đó,
    // người dùng vẫn đăng nhập bằng mật khẩu cũ nhưng CSDL không còn lưu bản rõ.
    private static async Task HashLegacyPasswordsAsync(DbContext_TuiXach db, IPasswordService passwordService)
    {
        var accounts = await db.TaiKhoans.ToListAsync();
        var legacy = accounts.Where(tk => !passwordService.IsHashed(tk.matKhau)).ToList();
        if (legacy.Count == 0) return;

        foreach (var tk in legacy)
        {
            tk.matKhau = passwordService.Hash(tk, tk.matKhau);
        }

        await db.SaveChangesAsync();
        Console.WriteLine($"[DbInitializer] Đã chuyển {legacy.Count} mật khẩu plaintext sang dạng hash.");
    }

}
