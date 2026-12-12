namespace DoAnLTW.ViewModels;

public record PagerViewModel(int Page, int TotalPages, string UrlTemplate)
{
    public string UrlFor(int page) => UrlTemplate.Replace("__PAGE__", page.ToString(System.Globalization.CultureInfo.InvariantCulture));
}
