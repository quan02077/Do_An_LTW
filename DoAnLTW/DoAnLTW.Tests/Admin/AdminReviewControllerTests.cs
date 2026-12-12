using DoAnLTW.Areas.Admin.Controllers;
using DoAnLTW.Models;
using DoAnLTW.Services;
using DoAnLTW.Tests.TestHelpers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Moq;
using Xunit;

namespace DoAnLTW.Tests.Admin;

public class AdminReviewControllerTests
{
    private static ReviewController CreateController(DoAnLTW.Data.DbContext_TuiXach db)
    {
        var controller = new ReviewController(db, new ReviewService(db))
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() },
            TempData = new TempDataDictionary(new DefaultHttpContext(), Mock.Of<ITempDataProvider>())
        };
        return controller;
    }

    [Fact]
    public async Task Index_ClampsOutOfRangePage_AndOrdersDeterministicallyByMaDG()
    {
        using var db = TestDbContextFactory.Create();
        db.TuiXachs.Add(new TuiXach { maTui = 1, tenTui = "Túi mẫu" });
        var sameTime = new DateTime(2026, 12, 11, 9, 0, 0);
        for (var i = 1; i <= 22; i++)
        {
            db.KhachHangs.Add(new KhachHang { maKH = i, maTK = i, hoTen = $"Khách {i}" });
            db.DanhGias.Add(new DanhGia { maDG = i, maKH = i, maTui = 1, soSao = 5, noiDung = $"Nhận xét {i}", ngayTao = sameTime });
        }
        db.SaveChanges();

        var controller = CreateController(db);

        var highResult = Assert.IsType<ViewResult>(await controller.Index(999));
        var highModel = Assert.IsAssignableFrom<IReadOnlyList<DanhGia>>(highResult.Model);
        Assert.Equal(2, (int)controller.ViewBag.Page);
        Assert.Equal(2, (int)controller.ViewBag.TotalPages);
        Assert.Equal(new[] { 2, 1 }, highModel.Select(x => x.maDG).ToArray());

        var lowResult = Assert.IsType<ViewResult>(await controller.Index(0));
        var lowModel = Assert.IsAssignableFrom<IReadOnlyList<DanhGia>>(lowResult.Model);
        Assert.Equal(1, (int)controller.ViewBag.Page);
        Assert.Equal(20, lowModel.Count);
        Assert.Equal(22, lowModel.First().maDG);
        Assert.Equal(3, lowModel.Last().maDG);
    }

    [Fact]
    public async Task Delete_SetsSuccessOrErrorTempData()
    {
        using var db = TestDbContextFactory.Create();
        db.KhachHangs.Add(new KhachHang { maKH = 1, maTK = 1, hoTen = "Khách 1" });
        db.TuiXachs.Add(new TuiXach { maTui = 1, tenTui = "Túi mẫu" });
        db.DanhGias.Add(new DanhGia { maDG = 5, maKH = 1, maTui = 1, soSao = 4, noiDung = "Tốt", ngayTao = DateTime.UtcNow.AddHours(7) });
        db.SaveChanges();

        var controller = CreateController(db);

        var okRedirect = Assert.IsType<RedirectToActionResult>(await controller.Delete(5, CancellationToken.None));
        Assert.Equal(nameof(ReviewController.Index), okRedirect.ActionName);
        Assert.Equal("Đã xóa đánh giá.", controller.TempData["ReviewSuccess"]);
        Assert.Empty(db.DanhGias);

        controller.TempData.Clear();
        var missingRedirect = Assert.IsType<RedirectToActionResult>(await controller.Delete(999, CancellationToken.None));
        Assert.Equal(nameof(ReviewController.Index), missingRedirect.ActionName);
        Assert.NotNull(controller.TempData["ReviewError"]);
    }
}
