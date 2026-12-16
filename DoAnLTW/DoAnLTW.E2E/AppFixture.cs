using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using DoAnLTW.Data;
using Microsoft.Data.SqlClient;
using Microsoft.Playwright;

namespace DoAnLTW.E2E;

public sealed class E2EFactAttribute : FactAttribute
{
    public E2EFactAttribute()
    {
        if (Environment.GetEnvironmentVariable("BASAU_E2E_REQUIRED") == "1") return;
        if (Environment.GetEnvironmentVariable("BASAU_E2E") != "1") Skip = "Set BASAU_E2E=1 to run browser tests.";
        else if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("BASAU_TEST_SQLSERVER_MASTER"))) Skip = "Set BASAU_TEST_SQLSERVER_MASTER.";
        else if (!BrowserInstalled()) Skip = "Install Chromium with playwright install chromium.";
    }

    private static bool BrowserInstalled()
    {
        var root = Environment.GetEnvironmentVariable("PLAYWRIGHT_BROWSERS_PATH");
        if (string.IsNullOrEmpty(root)) root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ms-playwright");
        return Directory.Exists(root) && Directory.EnumerateDirectories(root, "chromium-*").Any();
    }
}

public sealed class AppFixture : IAsyncLifetime
{
    private Process? _app;
    private readonly string _name = "BaSau_E2E_" + Guid.NewGuid().ToString("N");
    private readonly Dictionary<string, IReadOnlyList<Microsoft.Playwright.Cookie>> _sessionCookies = new(StringComparer.OrdinalIgnoreCase);
    private string? _master;
    public string BaseUrl { get; private set; } = "";
    public IPlaywright Playwright { get; private set; } = null!;
    public IBrowser Browser { get; private set; } = null!;

    public bool TryGetSessionCookies(string username, out IReadOnlyList<Microsoft.Playwright.Cookie> cookies) =>
        _sessionCookies.TryGetValue(username, out cookies!);

    public void SaveSessionCookies(string username, IReadOnlyList<BrowserContextCookiesResult> cookies)
    {
        _sessionCookies[username] = cookies
            .Where(c => !c.Name.StartsWith(".AspNetCore.Antiforgery", StringComparison.Ordinal))
            .Select(c => new Microsoft.Playwright.Cookie
            {
                Name = c.Name,
                Value = c.Value,
                Domain = c.Domain,
                Path = c.Path,
                Expires = c.Expires > 0 ? c.Expires : null,
                HttpOnly = c.HttpOnly,
                Secure = c.Secure,
                SameSite = c.SameSite
            })
            .ToList();
    }

    public async Task InitializeAsync()
    {
        if (Environment.GetEnvironmentVariable("BASAU_E2E") != "1")
        {
            if (Environment.GetEnvironmentVariable("BASAU_E2E_REQUIRED") == "1")
                throw new InvalidOperationException("BASAU_E2E_REQUIRED=1 requires BASAU_E2E=1.");
            return;
        }
        _master = Environment.GetEnvironmentVariable("BASAU_TEST_SQLSERVER_MASTER") ?? throw new InvalidOperationException("Missing SQL master connection.");
        var connection = new SqlConnectionStringBuilder(_master) { InitialCatalog = _name, TrustServerCertificate = true };
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        BaseUrl = $"http://127.0.0.1:{port}";
        var webRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../DoAnLTW"));
        var configuration = new DirectoryInfo(AppContext.BaseDirectory).Parent!.Name;
        var dll = Path.Combine(webRoot, "bin", configuration, "net8.0", "DoAnLTW.dll");
        _app = Process.Start(new ProcessStartInfo("dotnet", $"\"{dll}\" --urls {BaseUrl}")
        {
            WorkingDirectory = webRoot, UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true,
            Environment = { ["ASPNETCORE_ENVIRONMENT"] = "Development", ["ConnectionStrings__DefaultConnection"] = connection.ConnectionString,
                ["Auth__RequireEmailVerification"] = "false", ["Demo__QuickLogin__Enabled"] = "true",
                ["Demo__QuickLogin__Accounts__1"] = "admin" }
        }) ?? throw new InvalidOperationException("Could not start app.");
        var log = new System.Text.StringBuilder();
        _app.OutputDataReceived += (_, e) => { if (e.Data != null) lock (log) log.AppendLine(e.Data); };
        _app.ErrorDataReceived += (_, e) => { if (e.Data != null) lock (log) log.AppendLine(e.Data); };
        _app.BeginOutputReadLine(); _app.BeginErrorReadLine();
        using var http = new HttpClient();
        var ready = false;
        for (var i = 0; i < 180; i++)
        {
            if (_app.HasExited) break;
            try { ready = (await http.GetAsync(BaseUrl)).IsSuccessStatusCode; if (ready) break; } catch (HttpRequestException) { }
            await Task.Delay(1000);
        }
        if (!ready) throw new InvalidOperationException("App did not start: " + log.ToString()[^Math.Min(log.Length, 4000)..]);
        Playwright = await Microsoft.Playwright.Playwright.CreateAsync();
        Browser = await Playwright.Chromium.LaunchAsync(new() { Headless = true });
    }

    public async Task DisposeAsync()
    {
        if (Browser != null) await Browser.DisposeAsync();
        Playwright?.Dispose();
        if (_app is { HasExited: false }) { _app.Kill(entireProcessTree: true); await _app.WaitForExitAsync(); }
        _app?.Dispose();
        if (_master != null)
        {
            await using var sql = new SqlConnection(_master);
            await sql.OpenAsync();
            await using var command = sql.CreateCommand();
            command.CommandText = $"IF DB_ID(N'{_name}') IS NOT NULL BEGIN ALTER DATABASE [{_name}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{_name}]; END";
            await command.ExecuteNonQueryAsync();
        }
    }
}
