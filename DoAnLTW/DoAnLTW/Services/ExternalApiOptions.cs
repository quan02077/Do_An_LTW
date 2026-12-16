namespace DoAnLTW.Services;

public sealed class ExternalApiOptions
{
    public const string SectionName = "ExternalApis";
    public bool OfflineMode { get; set; } = false;
    public int TimeoutSeconds { get; set; } = 3;
    public TimeSpan Timeout => TimeSpan.FromSeconds(Math.Max(1, TimeoutSeconds));
}
