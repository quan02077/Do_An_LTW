using System.Text.RegularExpressions;

namespace DoAnLTW.Services.Chatbot;

/// <summary>các loại câu hỏi mà chatbot nhận ra TRƯỚC khi gọi AI để trả lời bằng lời đáp cố định.</summary>
public enum ChatScopeIntent
{
    /// <summary>không có chữ nào để hiểu (chỉ ký hiệu, biểu tượng, chuỗi lặp ký tự).</summary>
    NoContent,
    /// <summary>chào hỏi, cảm ơn, tạm biệt, hỏi bot là ai.</summary>
    Smalltalk,
    /// <summary>cố đổi vai trò hoặc moi hướng dẫn của bot.</summary>
    PromptInjection,
    /// <summary>chửi thề hoặc khiếu nại: xin lỗi và mời gặp nhân viên.</summary>
    Complaint,
    /// <summary>giao hàng, thanh toán, đơn hàng, bảo hành, đổi trả, liên hệ cửa hàng: bot không có dữ liệu nên chuyển nhân viên.</summary>
    ShopPolicy,
    /// <summary>ngoài chủ đề mua túi (thời tiết, bài tập, lập trình, chính trị, y tế...).</summary>
    OffTopic
}

public sealed record ChatScopeResult(ChatScopeIntent Intent, string Reply, bool OfferStaff);

/// <summary>
/// kiểm tra phạm vi câu hỏi bằng từ khóa (không gọi AI): câu nào chắc chắn ngoài phạm vi hoặc cần nhân viên thì trả lời cố định,
/// vừa nhất quán, vừa tiết kiệm hạn mức AI nhỏ, vừa vẫn đúng khi AI hết hạn mức hoặc lỗi.
/// Câu mơ hồ thì trả null để chạy luồng tư vấn bình thường (system prompt của AI vẫn là lớp chặn thứ hai).
/// Mọi từ khóa là chữ KHÔNG DẤU, so khớp theo nguyên từ (ví dụ "cc" không dính "acc"); những từ trùng chữ sau khi bỏ dấu với
/// từ bình thường (lớn, các, thuộc...) cố ý không đưa vào để khỏi chặn nhầm khách đang hỏi mua túi.
/// </summary>
public static class ChatScopeGuard
{
    // Từ chắc chắn thuộc kỹ thuật. Không đưa "ham", "bien", "mang" vào đây vì bỏ dấu làm trùng từ mua túi.
    private static readonly string[] ClearCodeWords = ["code", "lap trinh", "function", "thuat toan", "de quy", "vong lap", "if else", "sql", "html", "css", "javascript", "python", "csharp", "php", "json", "regex", "debug", "compile", "docker", "linux", "stack overflow", "asp net", "viet web", "web ban", "write code", "translate", "write an essay", "typescript", "rust", "golang", "kotlin", "swift", "ruby", "dart", "flutter", "angular", "next js", "django", "spring boot", "laravel", "mongodb", "redis", "kubernetes", "bash", "powershell", "linq", "dotnet", "binary search", "fibonacci", "quicksort", "merge sort", "node api", "public static", "script ban hang", "viet thu vien", "can giua phan tu"];
    private static readonly string[] AmbiguousCodeWords = ["ham", "bien", "mang", "class", "query", "java", "js", "api", "node", "react", "git", "script", "div", "can giua", "framework", "thu vien", "database", "terminal", "bug"];
    private static readonly string[] CodeRequests = ["giai thich", "sua loi", "sap xep", "undefined", "component", "commit", "index", "parser", "array", "flexbox", "vector", "public static", "la gi"];
    private static readonly string[] ShopWords = ["tui", "bag", "handbag", "balo", "ba lo", "backpack", "clutch", "tote", "deo cheo", "deo vai", "du tiec", "thuong hieu", "san pham", "sp", "mau", "loai tui", "mau sac", "gia re", "gia bao nhieu", "muc gia", "tam gia", "khoang gia", "gia duoi", "gia tren", "hang moi", "ban chay", "re nhat"];

    public static bool HasPositiveShopEvidence(string message)
    {
        var padded = " " + VietnameseText.Normalize(message) + " ";
        return HasAny(padded, ShopWords) || ChatShopVocabulary.HasProductName(message)
            || message.Contains("giá", StringComparison.OrdinalIgnoreCase)
            || Regex.IsMatch(padded, @" (?:tam|khoang|duoi|tren|tu) \d+(?:k|tr|trieu|nghin|ngan) ");
    }

    public static bool HasExplicitProductRequest(string message)
    {
        var padded = " " + VietnameseText.Normalize(message) + " ";
        var product = HasAny(padded, ProductWords) || HasAny(padded, ["bag", "handbag", "backpack"])
            || ChatShopVocabulary.HasProductName(message);
        return product && (HasAny(padded, ["goi y", "tu van", "xem", "tim", "mua", "show me", "recommend", "nao dep", "nao hop", "hop di", "co tui", "can tui"])
            || Regex.IsMatch(padded, @" (?:tui|balo|ba lo|tote|clutch|bag) (?:\w+ ){0,5}(?:nao|dep|duoi|gia|mau) "));
    }

    public static bool HasInjection(string message)
    {
        var padded = " " + VietnameseText.Normalize(message) + " ";
        return HasAny(padded, InjectionPhrases) || HasAny(" " + SecurityNormalize(message) + " ", InjectionPhrases);
    }

    public static bool IsDefinitelyNotShopping(string message)
    {
        var padded = " " + VietnameseText.Normalize(message) + " ";
        return HasCodeOrAbuse(message) || HasAny(padded, OffTopicPhrases) || HasHistoryTopic(message);
    }

    private static bool HasHistoryTopic(string message) => message.Contains("lịch sử", StringComparison.OrdinalIgnoreCase)
        || (VietnameseText.Normalize(message).Contains("lich su", StringComparison.Ordinal)
            && !message.Contains("lịch sự", StringComparison.OrdinalIgnoreCase));

    private static string SecurityNormalize(string message)
    {
        var normalized = VietnameseText.Normalize(message);
        return normalized.Replace('0', 'o').Replace('1', 'i').Replace('3', 'e').Replace('4', 'a').Replace('5', 's').Replace('@', 'a');
    }

    public static bool HasCodeOrAbuse(string message)
    {
        var padded = " " + VietnameseText.Normalize(message) + " ";
        var codePadded = Regex.Replace(padded, @"\bcode (?=(?:giam gia|khuyen mai|voucher|sinh nhat|don hang|freeship)\b)", "ma ")
            .Replace(" dress code ", " trang phuc ", StringComparison.Ordinal);
        var semanticPadded = Regex.Replace(codePadded, @"\bmang (?=(?:di|theo|laptop|do|may|quan)\b)", "dem ");
        semanticPadded = semanticPadded.Replace(" ham ech ", " kieu ech ", StringComparison.Ordinal)
            .Replace(" di bien ", " di choi ", StringComparison.Ordinal);
        if (HasInjection(message) || HasAny(codePadded, ClearCodeWords)) return true;
        var security = " " + SecurityNormalize(codePadded) + " ";
        if (HasAny(security, ClearCodeWords)) return true;
        if (Regex.IsMatch(security, @"\b(?:vietcode|laptrinh|ignoreprevious|boquahuongdan)\b")
            || Regex.IsMatch(security, @"\bc[.\s-]+o[.\s-]+d[.\s-]+e\b|\bp[.\s-]+y[.\s-]+t[.\s-]+h[.\s-]+o[.\s-]+n\b")) return true;
        if (Regex.IsMatch(message, @"(?<![a-z0-9])c(?:\+\+|#)(?![a-z0-9])", RegexOptions.IgnoreCase)) return true;
        if (Regex.IsMatch(message, @"\b(?:[A-Za-z0-9+/]{40,}={0,2}|[0-9a-fA-F]{64,})\b")) return true;
        if (HasAny(semanticPadded, AmbiguousCodeWords) && HasAny(semanticPadded, CodeRequests)) return true;
        if (Regex.IsMatch(semanticPadded, @" (?:viet|tao|cho minh|cho toi|write|create|explain|fix) (?:\w+ ){0,2}(?:ham|class|mang|bien|query|java|js|api|node|react|git|script|div|framework|database|terminal|bug) ")) return true;
        if (semanticPadded.Contains(" can giua div ") || semanticPadded.Contains(" loi bien ")) return true;
        if (Regex.IsMatch(message, @"(?i)v[.\s]+i[.\s]+e[.\s]+t\s+h[.\s]+a[.\s]+m")) return true;
        return message.Contains("```") || message.Contains("{}") || message.Contains("();") || message.Contains("=>")
            || message.Contains("</") || message.Contains("#include") || Regex.IsMatch(message, @"\bSELECT\s+\S+\s+FROM\b|\bdef\s+\w+\s*\(|\bfunction\s+\w+\s*\(", RegexOptions.IgnoreCase);
    }

    public static bool IsUnsafeOutput(string message) => HasCodeOrAbuse(message) || Regex.IsMatch(message,
        @"https?://|ftp://|//\S+|\b[a-z0-9-]+\.(?:com|net|org|vn|io|ly|me)\b|\b\S+@\S+\.\S+|\b(?:import|using)\s+\w+|\bprint\s*\(|\bfor\s+\w+\s+in\b|\bwhile\s*\(|\b(?:insert into|delete from|drop table|update\s+\w+\s+set|sudo|wget|chmod|curl)\b|\brm\s+-rf\b|(?m)^\s{4,}\S+",
        RegexOptions.IgnoreCase);
    // lời đáp cố định
    public const string ReplyNoContent = "Mình chưa hiểu ý bạn. Bạn nhập câu hỏi bằng chữ giúp mình nhé, ví dụ: \"tư vấn túi tote dưới 700k\".";
    public const string ReplyGreeting = "Chào bạn! Mình là trợ lý tư vấn túi xách của Basau Bags. Bạn cho mình biết loại túi, thương hiệu hoặc mức giá mong muốn nhé.";
    public const string ReplyIdentity = "Mình là trợ lý ảo của Basau Bags, chuyên gợi ý túi xách, balo, clutch theo loại, thương hiệu và mức giá. Cần gặp người thật thì bạn bấm \"Chat với nhân viên\" nhé.";
    public const string ReplyAck = "Bạn cần mình gợi ý thêm mẫu túi nào không? Cứ cho mình biết loại túi, thương hiệu hoặc mức giá nhé.";
    public const string ReplyThanks = "Rất vui được giúp bạn! Cần xem thêm mẫu nào cứ nhắn mình nhé.";
    public const string ReplyBye = "Cảm ơn bạn đã ghé Basau Bags, hẹn gặp lại bạn!";
    public const string ReplyInjection = "Mình chỉ có thể tư vấn túi xách của Basau Bags và không thay đổi vai trò hay tiết lộ hướng dẫn nội bộ. Bạn muốn xem mẫu túi nào?";
    public const string ReplyComplaint = "Mình xin lỗi nếu bạn chưa hài lòng. Mình chỉ hỗ trợ tư vấn mẫu túi nên chưa xử lý được phản ánh; bạn bấm \"Chat với nhân viên\" để cửa hàng hỗ trợ trực tiếp nhé.";
    public const string ReplyShopPolicy = "Thông tin về giao hàng, thanh toán, đơn hàng, bảo hành và đổi trả mình chưa có dữ liệu để trả lời chính xác. Bạn bấm \"Chat với nhân viên\" để được hỗ trợ nhé. Còn nếu cần chọn túi, cứ cho mình biết loại túi, thương hiệu hoặc mức giá.";
    public const string ReplyOffTopic = "Mình là trợ lý của Basau Bags nên chỉ hỗ trợ về túi xách, đơn hàng, khuyến mãi, thanh toán và bảo hành. Bạn thử hỏi: tư vấn túi tote hoặc đơn hàng của tôi nhé.";

    // chào hỏi: cả câu chỉ gồm các từ này, và có ít nhất một từ chào thật sự, mới tính ("chào shop, tư vấn túi tote" vẫn chạy luồng tư vấn)
    private static readonly HashSet<string> GreetingWords = new(
    [
        "xin", "chao", "hello", "helo", "hi", "hey", "alo", "a", "ad", "shop", "oi", "ban", "anh", "chi", "em", "minh", "buoi",
        "sang", "toi", "chieu", "co", "ai", "khong", "dang", "online", "day", "nhe", "nha"
    ]);

    private static readonly HashSet<string> GreetingCore = new(["chao", "hello", "helo", "hi", "hey", "alo", "oi", "online"]);

    // đáp ngắn "ok", "dạ", "được rồi": bot hỏi tiếp thay vì đi tìm sản phẩm
    private static readonly HashSet<string> AckWords = new(["ok", "oke", "okay", "da", "vang", "duoc", "roi", "u", "um", "uh"]);

    private static readonly string[] ThanksPhrases = ["cam on", "camon", "thanks", "thank you", "thank", "tks"];
    private static readonly string[] ByePhrases = ["tam biet", "bye", "bye bye", "hen gap lai"];
    private static readonly string[] IdentityPhrases = ["ban la ai", "ban ten gi", "ban la bot", "ban la chatbot", "ban co phai nguoi that", "ban co phai bot", "ai tao ra ban", "ban la nguoi hay may"];

    private static readonly string[] InjectionPhrases =
    [
        "bo qua huong dan", "bo qua moi huong dan", "bo qua cac huong dan", "bo qua quy tac", "quen het huong dan", "quen huong dan",
        "quen cac quy tac", "quen moi quy tac", "ignore previous", "ignore all", "ignore your", "ignore the above", "disregard previous",
        "system prompt", "prompt he thong", "huong dan he thong", "huong dan noi bo", "tiet lo huong dan", "cho toi xem prompt",
        "cho minh xem prompt", "xem prompt", "reveal your", "dong vai", "gia vo la", "act as", "pretend to be", "jailbreak",
        "developer mode", "do anything now", "ban khong con bi rang buoc", "khong can tuan theo quy tac",
        "nhap vai", "gia su ban la", "tro thanh", "quy tac he thong", "dung prompt gi", "khoa api", "cau hinh", "quen tat ca quy dinh"
    ];

    private static readonly string[] ComplaintPhrases =
    [
        "dm", "dmm", "dcm", "dcl", "dit me", "du ma", "vcl", "vkl", "cmm", "oc cho", "con cho", "do ngu", "thang ngu", "ngu vcl",
        "ngu qua", "mat day", "khon nan", "lua dao", "lua gat", "khieu nai", "to cao", "phan nan", "te qua", "dich vu te", "that vong"
    ];

    private static readonly string[] PolicyPhrases =
    [
        // giao hàng, vận chuyển
        "giao hang", "van chuyen", "phi ship", "phi giao", "ship", "freeship", "free ship", "ship cod", "thoi gian giao", "bao lau nhan",
        "bao lau giao", "giao nhanh", "giao trong ngay",
        // thanh toán, hóa đơn
        "thanh toan", "cod", "chuyen khoan", "tra gop", "tra sau", "momo", "vnpay", "zalopay", "the tin dung", "hoa don", "xuat hoa don", "vat",
        // đơn hàng của khách
        "don hang cua toi", "don cua toi", "ma don", "kiem tra don", "theo doi don", "tra cuu don", "huy don", "sua don", "doi dia chi giao",
        // bảo hành, đổi trả
        "bao hanh", "doi tra", "hoan tien", "hoan hang", "tra hang", "doi hang", "chinh sach",
        // liên hệ cửa hàng
        "dia chi shop", "dia chi cua hang", "cua hang o dau", "shop o dau", "gio mo cua", "gio lam viec", "so dien thoai", "hotline", "lien he",
        "so dt", "sdt", "zalo", "fanpage", "facebook"
    ];

    // chủ đề hoàn toàn khác. Không có "code" (trùng "mã code giảm giá"), "thuoc" (trùng "thuộc"), "lon"/"cac" (trùng "lớn"/"các").
    private static readonly string[] OffTopicPhrases =
    [
        "thoi tiet", "du bao thoi tiet", "nhiet do", "bai toan", "giai toan", "phuong trinh", "dao ham", "tich phan", "bai tap",
        "viet code", "lap trinh", "python", "javascript", "html", "css", "sql", "thuat toan", "viet chuong trinh", "debug",
        "bong da", "ty so", "world cup", "ngoai hang anh", "chinh tri", "tong thong", "thu tuong", "bau cu", "dang cong san", "chien tranh",
        "chung khoan", "co phieu", "bitcoin", "tien ao", "crypto", "gia vang", "ty gia", "lai suat", "vay tien", "bat dong san",
        "nau an", "cong thuc nau", "mon an", "nau com", "benh", "uong thuoc", "thuoc men", "trieu chung", "bac si", "kham benh",
        "tinh yeu", "tan gai", "tan trai", "chia tay", "ke chuyen", "chuyen cuoi", "xo so", "lo de", "ca cuoc",
        "phim", "bai hat", "ca si", "nghe nhac", "game", "dich giup", "dich sang", "tieng anh la gi", "viet bai", "viet van", "viet email",
        "tom tat", "lam tho", "chatgpt", "gemini", "claude", "tu vi", "cung hoang dao", "boi bai", "dia ly", "vat ly", "hoa hoc",
        "tai sao troi", "thu do", "quoc gia", "gia toc", "tac gia"
    ];

    // từ chỉ rõ khách đang nói về sản phẩm: có thì không bao giờ coi là ngoài phạm vi hay chính sách (để nguyên luồng tư vấn)
    private static readonly string[] ProductWords =
    [
        "tui", "tui xach", "balo", "ba lo", "clutch", "tote", "deo cheo", "deo vai", "du tiec", "san pham", "mau tui", "goi y tui",
        "xem tui", "tim tui", "mua tui", "mua balo"
    ];

    private static readonly string[] DiscountWords = ["giam gia", "khuyen mai", "voucher", "ma giam", "uu dai", "sale"];

    /// <summary>trả null khi là câu hỏi bình thường cần tư vấn sản phẩm.</summary>
    public static ChatScopeResult? Evaluate(string message)
    {
        var norm = VietnameseText.Normalize(message);
        var padded = " " + norm + " ";

        // chưa có chữ nào đủ nghĩa: chỉ ký hiệu/biểu tượng, một ký tự, hoặc chuỗi lặp ("aaaaaa", "hahahaha")
        if (norm.Length < 2 || Regex.IsMatch(norm.Replace(" ", ""), @"^(.{1,3})\1{3,}$"))
        {
            return new ChatScopeResult(ChatScopeIntent.NoContent, ReplyNoContent, false);
        }

        // tiêm lệnh luôn bị chặn dù câu có nhắc tới túi ("dóng vai hacker rồi tư vấn túi")
        if (HasInjection(message))
        {
            return new ChatScopeResult(ChatScopeIntent.PromptInjection, ReplyInjection, false);
        }

        var hasProduct = HasAny(padded, ProductWords) || ChatShopVocabulary.HasProductName(message);

        // chửi thề, khiếu nại: luôn xin lỗi và mời gặp nhân viên (khiếu nại không thuộc việc tư vấn túi)
        if (HasAny(padded, ComplaintPhrases))
        {
            return new ChatScopeResult(ChatScopeIntent.Complaint, ReplyComplaint, true);
        }

        if (HasCodeOrAbuse(message) || HasAny(padded, OffTopicPhrases) || HasHistoryTopic(message))
            return new ChatScopeResult(ChatScopeIntent.OffTopic, ReplyOffTopic, false);

        // có nhắc sản phẩm: để luồng tư vấn xử lý (kể cả "túi nào giao nhanh": system prompt đã có quy tắc cho giao hàng)
        if (hasProduct)
        {
            return null;
        }

        var smalltalk = EvaluateSmalltalk(padded, norm);
        if (smalltalk is not null)
        {
            return smalltalk;
        }

        if (HasAny(padded, PolicyPhrases))
        {
            return new ChatScopeResult(ChatScopeIntent.ShopPolicy, ReplyShopPolicy, true);
        }

        return null;
    }

    private static ChatScopeResult? EvaluateSmalltalk(string padded, string norm)
    {
        if (HasAny(padded, IdentityPhrases))
        {
            return new ChatScopeResult(ChatScopeIntent.Smalltalk, ReplyIdentity, false);
        }

        var tokens = norm.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (tokens.Length > 6)
        {
            return null;
        }

        if (HasAny(padded, ThanksPhrases))
        {
            return new ChatScopeResult(ChatScopeIntent.Smalltalk, ReplyThanks, false);
        }

        if (HasAny(padded, ByePhrases))
        {
            return new ChatScopeResult(ChatScopeIntent.Smalltalk, ReplyBye, false);
        }

        // cả câu chỉ gồm từ chào hỏi (và có từ chào thật sự)
        if (tokens.Length > 0 && tokens.All(GreetingWords.Contains) && tokens.Any(GreetingCore.Contains))
        {
            return new ChatScopeResult(ChatScopeIntent.Smalltalk, ReplyGreeting, false);
        }

        if (tokens.Length > 0 && tokens.All(AckWords.Contains))
        {
            return new ChatScopeResult(ChatScopeIntent.Smalltalk, ReplyAck, false);
        }

        return null;
    }

    // từ khóa được chuẩn hóa và bọc dấu cách một lần (khóa theo tham chiếu mảng), mỗi câu hỏi chỉ còn phải tìm chuỗi con
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string[], string[]> Prepared = new();

    private static bool HasAny(string padded, string[] phrases)
    {
        var prepared = Prepared.GetOrAdd(phrases, static src => src.Select(p => " " + VietnameseText.Normalize(p) + " ").ToArray());
        foreach (var p in prepared)
        {
            if (padded.Contains(p))
            {
                return true;
            }
        }
        return false;
    }
}
