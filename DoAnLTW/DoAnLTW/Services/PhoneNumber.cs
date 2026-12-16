namespace DoAnLTW.Services;

public static class PhoneNumber
{
    public const int MinLength = 10;
    public const int MaxLength = 15;

    public static string? Normalize(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        Span<char> buffer = raw.Length <= 64 ? stackalloc char[raw.Length] : new char[raw.Length];
        var length = 0;
        foreach (var ch in raw)
        {
            if (char.IsWhiteSpace(ch) || ch is '.' or '-' or '(' or ')')
            {
                continue;
            }

            buffer[length++] = ch;
        }

        if (length == 0)
        {
            return null;
        }

        var compact = new string(buffer[..length]);
        if (compact.StartsWith("+84", StringComparison.Ordinal))
        {
            compact = "0" + compact[3..];
        }
        else if (compact.StartsWith("84", StringComparison.Ordinal))
        {
            compact = "0" + compact[2..];
        }

        if (compact.Length < MinLength || compact.Length > MaxLength)
        {
            return null;
        }

        foreach (var ch in compact)
        {
            if (!char.IsAsciiDigit(ch))
            {
                return null;
            }
        }

        return compact;
    }
}
