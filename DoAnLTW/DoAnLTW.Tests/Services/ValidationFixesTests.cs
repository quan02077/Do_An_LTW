using System.ComponentModel.DataAnnotations;
using DoAnLTW.Areas.Admin.Services;
using DoAnLTW.Areas.Admin.ViewModels;
using DoAnLTW.Models;
using DoAnLTW.Services;
using DoAnLTW.Tests.TestHelpers;
using DoAnLTW.ViewModels;
using Microsoft.AspNetCore.Hosting;
using Moq;
using Xunit;

namespace DoAnLTW.Tests.Services;

/// <summary>Các lỗi validate tìm thấy khi rà soát toàn web: email lỏng, trùng tên danh mục, mã loại/thương hiệu giả, khuyến mãi, từ khóa dài.</summary>
public class ValidationFixesTests
{
    private static List<ValidationResult> Validate(object model)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true);
        return results;
    }

    private static RegisterViewModel Register(string email) => new()
    {
        TenDangNhap = "nguoidung01", HoTen = "Nguyen Van A", Email = email, SoDienThoai = "0901234567",
        MatKhau = "abc123", XacNhanMatKhau = "abc123"
    };

    // ---------- email ----------
    [Theory]
    [InlineData("a@gmail.com")]
    [InlineData("ten.ho+tag@gmail.com")]
    [InlineData("nguyen_van-a@mail.example.com.vn")]
    [InlineData("A1@b2.co")]
    public void Email_HopLe_DuocChapNhan(string email)
    {
        Assert.DoesNotContain(Validate(Register(email)), r => r.MemberNames.Contains(nameof(RegisterViewModel.Email)));
    }

    [Theory]
    [InlineData("a b@c.com")]
    [InlineData("a@b c.com")]
    [InlineData("a@b")]
    [InlineData("a@b.")]
    [InlineData("a@b..com")]
    [InlineData("a..b@c.com")]
    [InlineData(".a@c.com")]
    [InlineData("a.@c.com")]
    [InlineData("<a>@c.com")]
    [InlineData("a@-b.com")]
    [InlineData("a@b.c")]
    [InlineData("@x.com")]
    [InlineData("a@@b.com")]
    [InlineData("a,b@c.com")]
    [InlineData("a@c.com\n")]
    public void Email_SaiDinhDang_BiTuChoi(string email)
    {
        Assert.Contains(Validate(Register(email)), r => r.MemberNames.Contains(nameof(RegisterViewModel.Email)));
    }

    [Fact]
    public void Email_HoSoVaQuenMatKhau_DungChungQuyTacChat()
    {
        var profile = new ProfileViewModel { HoTen = "A", Email = "a b@c.com", SoDienThoai = "0901234567" };
        Assert.Contains(Validate(profile), r => r.MemberNames.Contains(nameof(ProfileViewModel.Email)));

        var forgot = new ForgotPasswordViewModel { Email = "a@b" };
        Assert.Contains(Validate(forgot), r => r.MemberNames.Contains(nameof(ForgotPasswordViewModel.Email)));
    }

    // ---------- trùng tên danh mục / thương hiệu ----------
    [Fact]
    public async Task ThemLoaiTui_TrungTenKhacChuHoaThuong_BiTuChoiKhongTaoThem()
    {
        using var db = TestDbContextFactory.Create();
        var service = new CategoryService(db);
        Assert.True(await service.AddLoaiTuiAsync(new TypeViewModel { TenLoai = "Balo" }));

        Assert.False(await service.AddLoaiTuiAsync(new TypeViewModel { TenLoai = "balo" }));
        Assert.False(await service.AddLoaiTuiAsync(new TypeViewModel { TenLoai = "  BALO  " }));
        Assert.Equal(1, db.LoaiTuis.Count());
    }

    [Fact]
    public async Task ThemThuongHieu_TrungTen_BiTuChoiKhongTaoThem()
    {
        using var db = TestDbContextFactory.Create();
        var service = new CategoryService(db);
        Assert.True(await service.AddThuongHieuAsync(new BrandViewModel { TenThuongHieu = "Pedro" }));

        Assert.False(await service.AddThuongHieuAsync(new BrandViewModel { TenThuongHieu = "PEDRO" }));
        Assert.Equal(1, db.ThuongHieus.Count());
    }

    [Fact]
    public async Task SuaLoaiTui_DoiSangTenCuaLoaiKhac_BiTuChoi_GiuNguyenTenCuaChinhNoThiDuoc()
    {
        using var db = TestDbContextFactory.Create();
        db.LoaiTuis.AddRange(new LoaiTui { maLoai = 1, tenLoai = "Balo" }, new LoaiTui { maLoai = 2, tenLoai = "Tote" });
        await db.SaveChangesAsync();
        var service = new CategoryService(db);

        Assert.False(await service.UpdateLoaiTuiAsync(2, new TypeViewModel { TenLoai = "balo" }));
        Assert.Equal("Tote", db.LoaiTuis.Single(x => x.maLoai == 2).tenLoai);
        Assert.True(await service.UpdateLoaiTuiAsync(2, new TypeViewModel { TenLoai = "TOTE" }));   // đổi hoa/thường tên của chính nó
        Assert.True(await service.LoaiTuiNameExistsAsync("Balo"));
        Assert.False(await service.LoaiTuiNameExistsAsync("Balo", excludeId: 1));
    }

    // ---------- sản phẩm: mã loại/thương hiệu giả ----------
    [Theory]
    [InlineData(0, 1, "MaLoai")]
    [InlineData(-1, 1, "MaLoai")]
    [InlineData(9999, 1, "MaLoai")]
    [InlineData(1, 0, "MaThuongHieu")]
    [InlineData(1, 9999, "MaThuongHieu")]
    public async Task ThemSanPham_LoaiHoacThuongHieuKhongTonTai_TraLoiThayVi500(int maLoai, int maTh, string truongLoi)
    {
        using var db = TestDbContextFactory.Create();
        db.LoaiTuis.Add(new LoaiTui { maLoai = 1, tenLoai = "Balo" });
        db.ThuongHieus.Add(new ThuongHieu { maThuongHieu = 1, tenThuongHieu = "Pedro" });
        await db.SaveChangesAsync();
        var env = new Mock<IWebHostEnvironment>();
        env.Setup(e => e.WebRootPath).Returns(Path.GetTempPath());
        var service = new ProductService(db, env.Object);

        var result = await service.AddAsync(new ProductFormViewModel { TenTui = "Túi thử", MaLoai = maLoai, MaThuongHieu = maTh, DonGia = 500_000, SoLuong = 3 });

        Assert.False(result.Success);
        Assert.Equal(truongLoi, result.Field);
        Assert.Empty(db.TuiXachs);
    }

    // ---------- khuyến mãi ----------
    private static PromotionFormViewModel Km(Action<PromotionFormViewModel>? edit = null)
    {
        var m = new PromotionFormViewModel { TenKM = "Xả kho", PhanTramGiam = 10, NgayBatDau = new DateTime(2026, 1, 1), NgayKetThuc = new DateTime(2026, 12, 31) };
        edit?.Invoke(m);
        return m;
    }

    [Fact]
    public void KhuyenMai_HopLe_KhongCoLoi() => Assert.Empty(Validate(Km()));

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(101)]
    public void KhuyenMai_PhanTramNgoai1Den100_BiTuChoi(int phanTram)
    {
        Assert.Contains(Validate(Km(m => m.PhanTramGiam = phanTram)), r => r.MemberNames.Contains(nameof(PromotionFormViewModel.PhanTramGiam)));
    }

    [Fact]
    public void KhuyenMai_TenQua100KyTu_BiTuChoiThayVi500()
    {
        Assert.Contains(Validate(Km(m => m.TenKM = new string('a', 101))), r => r.MemberNames.Contains(nameof(PromotionFormViewModel.TenKM)));
        Assert.DoesNotContain(Validate(Km(m => m.TenKM = new string('a', 100))), r => r.MemberNames.Contains(nameof(PromotionFormViewModel.TenKM)));
    }

    [Fact]
    public void KhuyenMai_NgayNamVoLy_BiTuChoi()
    {
        Assert.Contains(Validate(Km(m => m.NgayBatDau = new DateTime(1, 1, 1))), r => r.MemberNames.Contains(nameof(PromotionFormViewModel.NgayBatDau)));
        Assert.Contains(Validate(Km(m => m.NgayBatDau = new DateTime(1, 1, 2))), r => r.MemberNames.Contains(nameof(PromotionFormViewModel.NgayBatDau)));
        Assert.Contains(Validate(Km(m => m.NgayKetThuc = new DateTime(9999, 12, 31))), r => r.MemberNames.Contains(nameof(PromotionFormViewModel.NgayKetThuc)));
        Assert.Contains(Validate(Km(m => m.NgayBatDau = new DateTime(1999, 12, 31))), r => r.MemberNames.Contains(nameof(PromotionFormViewModel.NgayBatDau)));
    }

    // ---------- từ khóa tìm kiếm ----------
    [Fact]
    public void SearchText_CatDo100KyTuVaBoKhoangTrang()
    {
        Assert.Null(SearchText.Clean(null));
        Assert.Null(SearchText.Clean("   "));
        Assert.Equal("balo", SearchText.Clean("  balo "));
        Assert.Equal(100, SearchText.Clean(new string('a', 7000))!.Length);
    }

    [Fact]
    public async Task TimSanPhamAdmin_TuKhoaRatDai_KhongLoi()
    {
        using var db = TestDbContextFactory.Create();
        var env = new Mock<IWebHostEnvironment>();
        env.Setup(e => e.WebRootPath).Returns(Path.GetTempPath());
        var service = new ProductService(db, env.Object);

        var vm = await service.GetAllAsync(new string('a', 7000));

        Assert.Equal(100, vm.Keyword!.Length);
    }
}
