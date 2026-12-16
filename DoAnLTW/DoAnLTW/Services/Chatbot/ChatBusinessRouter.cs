using System.Text.RegularExpressions;

namespace DoAnLTW.Services.Chatbot;

public sealed record BusinessRoute(string Intent, int? OrderId = null, string? RawQuery = null);

public static class ChatBusinessRouter
{
    private static bool Has(string text, params string[] phrases) => phrases.Any(p => text.Contains(" " + p + " ", StringComparison.Ordinal));

    public static BusinessRoute? Route(string message, IReadOnlyList<ChatTurn> history)
    {
        var norm = VietnameseText.Normalize(message);
        var padded = " " + norm + " ";
        var code = Regex.Match(norm, @"\b(?:dh\s*0*|(?:ma\s+)?don(?:\s+hang)?(?:\s+so)?\s+)([0-9]{1,9})\b");
        var negatedCancel = Has(padded, "khong muon huy", "dung huy", "khong huy");
        if (code.Success && int.TryParse(code.Groups[1].Value, out var id))
            return new BusinessRoute(!negatedCancel && Has(padded, "huy don", "huy don hang") ? "cancel_order" : "order_detail", id);
        if (Regex.IsMatch(norm, @"^(?:dh\s*)?0*([0-9]{1,9})$") && history.LastOrDefault()?.Role == "assistant"
            && VietnameseText.Normalize(history.Last().Content).Contains("ma don"))
        {
            var digits = Regex.Match(norm, @"[0-9]+").Value;
            if (int.TryParse(digits, out id)) return new BusinessRoute("order_detail", id);
        }
        if (!negatedCancel && Has(padded, "huy don", "muon huy", "huy don hang")) return new("cancel_order");
        if (Has(padded, "gio hang", "trong gio", "xem gio", "gio cua toi") && !Has(padded, "gio xach")) return new("cart");
        if (Has(padded, "gap nhan vien", "nhan vien tu van", "nguoi that", "tu van vien", "gap nguoi", "chu shop", "noi chuyen voi nguoi", "chat voi nhan vien")) return new("staff");
        if (Has(padded, "don hang cua toi", "don cua toi", "don gan day", "tra cuu don", "theo doi don", "don toi dat")) return new("my_orders");
        if (Has(padded, "kiem tra don", "don hang nao", "don hang dau")) return new("ask_order_code");
        if (Has(padded, "ma giam gia", "code giam gia", "code khuyen mai", "ma code", "nhap code", "voucher", "nhap ma", "sinhnhat")) return new("discount_code");
        if (Has(padded, "vip", "khach hang than thiet")) return new("vip");
        if (Has(padded, "thiet ke rieng", "dat thiet ke", "lam tui theo yeu cau", "tui theo yeu cau")) return new("custom_design");
        if (Has(padded, "thu cu", "doi cu", "thu mua tui", "ban lai tui", "tui cu doi moi")) return new("trade_in");
        if (Has(padded, "tra gop", "tra gop 0", "gop 0", "mua tra gop")) return new("installment");
        if (Has(padded, "goi y tui", "tim tui hop", "tui hop voi", "chon tui giup", "tu van chon tui")) return new("bag_finder");
        if (Has(padded, "thanh toan", "chuyen khoan", "vietqr", "momo", "vnpay", "tra gop", "the tin dung", "cod")) return new("payment");
        if (Has(padded, "bao hanh")) return new("warranty");
        if (Has(padded, "doi tra", "tra hang", "hoan tien", "hoan hang")) return new("returns");
        if (Has(padded, "hotline", "lien he", "dia chi shop", "dia chi cua hang", "gio mo cua", "so dien thoai", "shop o dau", "cua hang o dau", "sdt", "so dt", "zalo", "fanpage")) return new("contact");
        if ((message.Contains("ví", StringComparison.OrdinalIgnoreCase) || message.Contains("bóp", StringComparison.OrdinalIgnoreCase))
            && Regex.IsMatch(norm, @"(?:^| )(?:co|ban|con) (?:vi|bop)(?: (?:khong|ko|k|ha|a|hong|chua|hok))?(?: (?:shop|ban|nhe|vay|a))?$")) return new("catalog_types");
        var product = Has(padded, "tui", "tote", "balo", "clutch", "deo cheo", "deo vai", "san pham");
        if (Has(padded, "giao hang", "phi ship", "phi giao", "ship", "freeship", "free ship", "van chuyen", "giao nhanh", "bao lau giao") && !product) return new("shipping", null, norm);
        if (Has(padded, "khuyen mai", "dang giam gia", "flash sale", "uu dai", "sale") && !product) return new("promotions");
        return null;
    }
}
