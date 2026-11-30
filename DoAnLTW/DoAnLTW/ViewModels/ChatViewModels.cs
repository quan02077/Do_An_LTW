namespace DoAnLTW.ViewModels;

// ---- yêu cầu từ trình duyệt (không tin, server tự kiểm tra lại) ----
public class ChatRequest
{
    public string? Message { get; set; }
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

/// <param name="Source">"llm" = AI trả lời, "fallback" = gợi ý trực tiếp từ CSDL, "guard" = lời đáp cố định của bộ kiểm tra phạm vi</param>
/// <param name="OfferStaff">true = giao diện nên mời khách bấm "Chat với nhân viên" (câu hỏi bot không có dữ liệu để trả lời)</param>
public record ChatResponse(string Reply, string Source, IReadOnlyList<ChatProductDto> Products, bool OfferStaff = false);
