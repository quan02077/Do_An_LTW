namespace DoAnLTW.Tests.TestHelpers;

/// <summary>Đồng hồ giả cho test: đặt/tiến thời gian tùy ý (UTC).</summary>
public sealed class MutableClock(DateTimeOffset utcNow) : TimeProvider
{
    public DateTimeOffset UtcNow { get; set; } = utcNow;
    public void Advance(TimeSpan span) => UtcNow += span;
    public override DateTimeOffset GetUtcNow() => UtcNow;
}
