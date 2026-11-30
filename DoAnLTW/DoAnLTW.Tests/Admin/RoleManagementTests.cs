using DoAnLTW.Areas.Admin.Controllers;
using DoAnLTW.Areas.Admin.Services;
using DoAnLTW.Models;
using DoAnLTW.Tests.TestHelpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace DoAnLTW.Tests.Admin;

public class RoleManagementTests
{
    [Fact]
    public async Task Admin_CanGrantAndRevokeVip()
    {
        using var db = TestDbContextFactory.Create();
        var customer = new TaiKhoan { maTK = 1, tenDangNhap = "buyer", vaiTro = Roles.Customer,
            KhachHang = new KhachHang { maKH = 1, hoTen = "Buyer", isVip = false } };
        db.TaiKhoans.Add(customer);
        await db.SaveChangesAsync();
        var service = new RoleManagementService(db);

        await service.SetVipAsync(customer.maTK, true);
        Assert.True((await db.KhachHangs.SingleAsync()).isVip);
        await service.SetVipAsync(customer.maTK, false);
        Assert.False((await db.KhachHangs.SingleAsync()).isVip);
    }

    [Fact]
    public async Task StaffGrantAndRevocation_PreserveCustomerAccount()
    {
        using var db = TestDbContextFactory.Create();
        db.TaiKhoans.Add(new TaiKhoan { maTK = 2, tenDangNhap = "worker", vaiTro = Roles.Customer,
            KhachHang = new KhachHang { maKH = 2, hoTen = "Worker", isVip = true } });
        await db.SaveChangesAsync();
        var service = new RoleManagementService(db);

        await service.SetStaffAsync(2, true);
        Assert.Equal(Roles.Staff, (await db.TaiKhoans.SingleAsync()).vaiTro);
        Assert.False((await db.KhachHangs.SingleAsync()).isVip);
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.SetVipAsync(2, true));
        await service.SetStaffAsync(2, false);
        Assert.Equal(Roles.Customer, (await db.TaiKhoans.SingleAsync()).vaiTro);
        Assert.Single(db.KhachHangs);
    }

    [Fact]
    public async Task CannotChangeAdminRoleOrGrantAdminVip()
    {
        using var db = TestDbContextFactory.Create();
        db.TaiKhoans.Add(new TaiKhoan { maTK = 3, tenDangNhap = "admin", vaiTro = Roles.Admin });
        await db.SaveChangesAsync();
        var service = new RoleManagementService(db);

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.SetStaffAsync(3, true));
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.SetVipAsync(3, true));
        Assert.Equal(Roles.Admin, (await db.TaiKhoans.SingleAsync()).vaiTro);
    }

    [Fact]
    public async Task RevokingStaffWithoutCustomerProfile_CreatesShoppingProfile()
    {
        using var db = TestDbContextFactory.Create();
        db.TaiKhoans.Add(new TaiKhoan { maTK = 4, tenDangNhap = "formerstaff", vaiTro = Roles.Staff });
        await db.SaveChangesAsync();

        await new RoleManagementService(db).SetStaffAsync(4, false);

        Assert.Equal(Roles.Customer, (await db.TaiKhoans.SingleAsync()).vaiTro);
        Assert.Equal("formerstaff", (await db.KhachHangs.SingleAsync()).hoTen);
        Assert.Single(db.GioHangs);
    }

    [Fact]
    public void ManagementController_RequiresAdminWhileStoreAllowsStaff()
    {
        var management = typeof(RoleManagementController).GetCustomAttributes(typeof(AuthorizeAttribute), true)
            .Cast<AuthorizeAttribute>();
        Assert.Contains(management, x => x.Roles == Roles.Admin);
        var backOffice = typeof(AdminBaseController).GetCustomAttributes(typeof(AuthorizeAttribute), true)
            .Cast<AuthorizeAttribute>();
        Assert.Contains(backOffice, x => x.Roles == Roles.BackOffice);
    }
}
