using Xunit;

namespace DoAnLTW.Tests.Admin;

public class AdminProductRadioViewTests
{
    private static string Root()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d != null && !Directory.Exists(Path.Combine(d.FullName, "DoAnLTW", "Areas"))) d = d.Parent;
        return d?.FullName ?? throw new DirectoryNotFoundException();
    }

    [Theory]
    [InlineData("Add")]
    [InlineData("Edit")]
    public void ProductForm_BadgeIsRadioGroup_NotSelect(string view)
    {
        var html = File.ReadAllText(Path.Combine(Root(), "DoAnLTW", "Areas", "Admin", "Views", "Product", view + ".cshtml"));
        Assert.Contains("type=\"radio\" asp-for=\"Badge\"", html);
        Assert.Contains("\"Cao cấp\"", html);
        Assert.DoesNotContain("<select asp-for=\"Badge\"", html);
        Assert.Contains("asp-validation-for=\"Badge\"", html);
    }
}
