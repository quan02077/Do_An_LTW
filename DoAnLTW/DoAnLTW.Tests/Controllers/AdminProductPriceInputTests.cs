using System.Text.RegularExpressions;

namespace DoAnLTW.Tests.Controllers;

public class AdminProductPriceInputTests
{
    [Fact]
    public void EditView_PriceInput_AcceptsAnyIntegerAndHasNoDecimalPart()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "DoAnLTW", "DoAnLTW", "DoAnLTW.csproj")))
            dir = dir.Parent;
        Assert.NotNull(dir);
        var view = File.ReadAllText(Path.Combine(dir!.FullName, "DoAnLTW", "DoAnLTW", "Areas", "Admin", "Views", "Product", "Edit.cshtml"));
        var input = Regex.Match(view, "<input[^>]*asp-for=\"DonGia\"[^>]*/>").Value;
        Assert.NotEmpty(input);
        // step=1000 làm trình duyệt chặn giá hợp lệ như 349500; value phải bỏ phần thập phân (1599000.00).
        Assert.Contains("step=\"1\"", input);
        Assert.DoesNotContain("step=\"1000\"", input);
        Assert.Contains("ToString(\"0\"", input);
    }
}
