namespace DoAnLTW.Services;

internal static class CsvCell
{
    internal static string Escape(string? value)
    {
        value ??= "";
        var trimmedSpaces = value.TrimStart(' ');
        var trimmed = value.TrimStart();
        if (trimmedSpaces.Length > 0 && "=+-@\t\r\n".Contains(trimmedSpaces[0]) ||
            trimmed.Length > 0 && "=+-@".Contains(trimmed[0])) value = "'" + value;
        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }
}
