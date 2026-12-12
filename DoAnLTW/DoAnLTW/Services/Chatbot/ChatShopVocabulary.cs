using System.Text.RegularExpressions;

namespace DoAnLTW.Services.Chatbot;

/// <summary>Tên gọi sản phẩm và các trường hợp đa nghĩa cần ngữ cảnh mua sắm.</summary>
public static class ChatShopVocabulary
{
    private static readonly string[] Names =
    [
        "gio xach", "vi cam tay", "vi da", "vi dai", "vi mini", "vi nu", "vi nam", "vi dung the", "vi di tiec", "vi di lam",
        "bop da", "bop cam tay", "bop nu", "bop nam", "cap xach", "cap sach", "cap laptop",
        "bucket", "hobo", "satchel", "messenger", "crossbody", "duffel"
    ];

    public static bool HasProductName(string message)
    {
        var norm = VietnameseText.Normalize(message);
        var padded = " " + norm + " ";
        if (Names.Any(x => padded.Contains(" " + x + " ", StringComparison.Ordinal))) return true;

        // "giỏ"/"gio" dễ lẫn với gió hoặc giỏ hàng: chỉ nhận khi nói rõ công dụng của giỏ xách.
        if (Regex.IsMatch(padded, @"\bgio (?:\w+ ){0,4}(?:di cho|di lam|di choi|di bien|dung do|xach|hop di|gia re|mau nao|loai nao)\b")) return true;

        // "ví" và "cặp" khi bỏ dấu có nhiều nghĩa; từ đứng một mình hoặc có tên hàng rõ mới được nhận.
        if (norm is "vi" or "bop" or "cap") return true;
        if (message.Contains("ví", StringComparison.OrdinalIgnoreCase) && !padded.Contains(" vi du ")
            && Regex.IsMatch(padded, @"\bvi (?:cam tay|da|dai|mini|nu|nam|dung the|di tiec|di lam|mau|gia|nao)\b")) return true;
        if (message.Contains("cặp", StringComparison.OrdinalIgnoreCase)
            && Regex.IsMatch(padded, @"\bcap (?:xach|sach|laptop|da|di hoc|di lam|mau|gia|nao)\b")) return true;
        return false;
    }
}
