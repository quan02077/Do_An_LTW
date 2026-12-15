namespace DoAnLTW.Infrastructure;

public static class DemoQuickLogin
{
    public static bool Enabled(IConfiguration configuration, IHostEnvironment environment) =>
        configuration.GetValue<bool>("Demo:QuickLogin:Enabled") &&
        (environment.IsDevelopment() || configuration.GetValue<bool>("Demo:QuickLogin:AllowOutsideDevelopment"));

    public static string[] Accounts(IConfiguration configuration) =>
        configuration.GetSection("Demo:QuickLogin:Accounts").Get<string[]>() ?? ["minhquan", "admin"];
}
