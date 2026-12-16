namespace DoAnLTW;

internal static class VietnamTime
{
    public static DateTime Now => GetNow(TimeProvider.System);

    public static DateTime GetNow(TimeProvider? timeProvider) =>
        (timeProvider ?? TimeProvider.System).GetUtcNow().ToOffset(TimeSpan.FromHours(7)).DateTime;

    public static DateTime FromUtc(DateTime utc) => utc.AddHours(7);
}
