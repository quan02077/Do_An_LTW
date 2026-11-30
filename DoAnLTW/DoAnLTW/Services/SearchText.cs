namespace DoAnLTW.Services;

/// <summary>
/// Làm sạch từ khóa tìm kiếm do người dùng nhập: bỏ khoảng trắng hai đầu và cắt tối đa 100 ký tự.
/// Từ khóa dài vài nghìn ký tự (đưa thẳng vào LIKE) từng làm trang tìm kiếm trả lỗi 500.
/// </summary>
public static class SearchText
{
    public const int MaxLength = 100;

    public static string? Clean(string? input)
    {
        if (string.IsNullOrWhiteSpace(input)) return null;

        var text = input.Trim();
        return text.Length > MaxLength ? text[..MaxLength].TrimEnd() : text;
    }
}
