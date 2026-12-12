namespace DoAnLTW.ViewModels;

// ---- yêu cầu từ trình duyệt (không tin, server tự kiểm tra lại) ----
public class ChatRequest
{
    public string? Message { get; set; }
    public List<ChatHistoryItem>? History { get; set; }
}

public class ChatHandoffRequest
{
    public List<ChatHistoryItem>? History { get; set; }
}

public class ChatHistoryItem
{
    public string? Role { get; set; }
    public string? Content { get; set; }
}

// ---- phản hồi gửi xuống trình duyệt (camelCase theo mặc định của ASP.NET Core) ----
// thẻ sản phẩm lấy từ CSDL, không do AI sinh ra, nên không thể bị AI bịa tên/giá/đường dẫn.
public record ChatProductDto(
    int MaTui,
    string TenTui,
    decimal DonGia,
    decimal GiaGoc,
    bool DangGiam,
    int PhanTramGiam,
    string? AnhUrl,
    string LinkChiTiet,
    bool ConHang);

public record ChatLink(string Label, string Url);

public record ChatResponse
{
    public string Reply { get; }
    public string Source { get; }
    public IReadOnlyList<ChatProductDto> Products { get; }
    public bool OfferStaff { get; }
    public string? Intent { get; }
    public IReadOnlyList<ChatLink> Links { get; }
    public IReadOnlyList<string> Suggestions { get; }

    public ChatResponse(string reply, string source, IReadOnlyList<ChatProductDto> products, bool offerStaff = false,
        string? intent = null, IReadOnlyList<ChatLink>? links = null, IReadOnlyList<string>? suggestions = null)
    {
        Reply = reply;
        Source = source;
        Products = products;
        OfferStaff = offerStaff;
        Intent = intent;
        Links = (links ?? []).Where(x => x.Url.StartsWith('/') && !x.Url.StartsWith("//") && !x.Url.StartsWith("/\\")
            && !x.Url.Contains("://") && !x.Url.Any(char.IsControl)).Take(3).ToArray();
        Suggestions = (suggestions ?? []).Select(x => x.Length <= 40 ? x : x[..40]).Take(4).ToArray();
    }
}
