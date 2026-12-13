using DoAnLTW.Models;
using DoAnLTW.Services;
using DoAnLTW.Tests.TestHelpers;
using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace DoAnLTW.Tests.Services;

public class AddressBookTests
{
    [Theory]
    [InlineData("   ", "1 Lê Lợi")]
    [InlineData("An", " \t ")]
    public async Task WhitespaceFieldsAreRejectedBeforeWriting(string name, string address)
    {
        using var db = TestDbContextFactory.Create();
        var input = Input(address);
        input.TenNguoiNhan = name;
        Assert.False(Validator.TryValidateObject(input, new ValidationContext(input), new List<ValidationResult>(), true));
        Assert.False((await new AddressBookService(db).AddAsync(1, input)).Success);
        Assert.Empty(db.DiaChiGiaoHangs);
    }

    private static AddressInput Input(string diaChi = "1 Lê Lợi", bool def = false) =>
        new() { Nhan = "Nhà", TenNguoiNhan = "An", Sdt = "0901234567", DiaChi = diaChi, MacDinh = def };

    [Fact]
    public async Task FirstAddressBecomesDefault_AndSwitchingKeepsExactlyOne()
    {
        using var db = TestDbContextFactory.Create();
        var book = new AddressBookService(db);
        Assert.True((await book.AddAsync(1, Input("A"))).Success);
        Assert.True((await book.AddAsync(1, Input("B", def: true))).Success);
        var list = await book.ListAsync(1);
        Assert.Single(list, x => x.MacDinh);
        Assert.Equal("B", list.Single(x => x.MacDinh).DiaChi);
        Assert.True(await book.SetDefaultAsync(1, list.Single(x => x.DiaChi == "A").Id));
        Assert.Equal("A", (await book.GetDefaultAsync(1))!.DiaChi);
    }

    [Fact]
    public async Task LimitIsTen_AndOtherCustomerCannotTouchAddress()
    {
        using var db = TestDbContextFactory.Create();
        var book = new AddressBookService(db);
        for (var i = 0; i < DiaChiGiaoHang.MaxPerCustomer; i++) Assert.True((await book.AddAsync(1, Input("Đ" + i))).Success);
        Assert.False((await book.AddAsync(1, Input("Thừa"))).Success);
        var id = (await book.ListAsync(1)).First().Id;
        Assert.False(await book.DeleteAsync(2, id));
        Assert.False(await book.SetDefaultAsync(2, id));
        Assert.False((await book.UpdateAsync(2, id, Input("Hack"))).Success);
        Assert.Equal(10, (await book.ListAsync(1)).Count);
    }

    [Fact]
    public async Task DeletingDefault_PromotesAnotherAddress()
    {
        using var db = TestDbContextFactory.Create();
        var book = new AddressBookService(db);
        await book.AddAsync(1, Input("A")); await book.AddAsync(1, Input("B"));
        var def = (await book.GetDefaultAsync(1))!;
        Assert.True(await book.DeleteAsync(1, def.Id));
        Assert.Equal("B", (await book.GetDefaultAsync(1))!.DiaChi);
    }

    [SqlServerFact]
    public async Task ConcurrentAddsAndDefaultSwitches_KeepLimitAndSingleDefault()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();
        var customer = await env.AddCustomerAsync();
        var tasks = Enumerable.Range(0, 14).Select(async i =>
        {
            await using var db = env.NewContext();
            return await new AddressBookService(db).AddAsync(customer, Input("Đ" + i, def: i % 2 == 0));
        });
        var results = await Task.WhenAll(tasks);
        Assert.Equal(DiaChiGiaoHang.MaxPerCustomer, results.Count(x => x.Success));
        await using var verify = env.NewContext();
        var all = await verify.DiaChiGiaoHangs.Where(x => x.MaKH == customer).ToListAsync();
        Assert.Equal(10, all.Count);
        Assert.Single(all, x => x.MacDinh);
        var switches = await Task.WhenAll(all.Select(async a =>
        {
            await using var db = env.NewContext();
            return await new AddressBookService(db).SetDefaultAsync(customer, a.Id);
        }));
        Assert.All(switches, Assert.True);
        await using var after = env.NewContext();
        Assert.Single(await after.DiaChiGiaoHangs.Where(x => x.MaKH == customer && x.MacDinh).ToListAsync());
    }
}
