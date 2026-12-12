using DoAnLTW.Data;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.EntityFrameworkCore;

namespace DoAnLTW.Services;

// Fetch the anonymous home page once after Kestrel is listening, warming both MVC/JIT and its view-model cache.
public sealed class StartupWarmup : BackgroundService
{
    private readonly IHostApplicationLifetime _lifetime;
    private readonly IWebHostEnvironment _environment;
    private readonly IServiceScopeFactory _scopes;
    private readonly IServer _server;
    private readonly ILogger<StartupWarmup> _logger;

    public StartupWarmup(IHostApplicationLifetime lifetime, IWebHostEnvironment environment,
        IServiceScopeFactory scopes, IServer server, ILogger<StartupWarmup> logger)
    {
        _lifetime = lifetime;
        _environment = environment;
        _scopes = scopes;
        _server = server;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (_environment.IsEnvironment("Testing")) return;

        try
        {
            var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            using var registration = _lifetime.ApplicationStarted.Register(() => started.TrySetResult());
            await started.Task.WaitAsync(stoppingToken);

            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(5));

            await using var scope = _scopes.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<DbContext_TuiXach>();
            if (!await db.Database.CanConnectAsync(timeout.Token)) return;

            var addresses = _server.Features.Get<IServerAddressesFeature>()?.Addresses;
            var address = addresses?.FirstOrDefault(a => a.StartsWith("http://", StringComparison.OrdinalIgnoreCase));
            if (address is null) return;

            var uri = new Uri(address);
            var host = uri.Host is "0.0.0.0" or "[::]" or "::" or "+" or "*" ? "localhost" : uri.Host;
            using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(4) };
            using var response = await client.GetAsync(new UriBuilder(uri) { Host = host, Path = "/", Query = "" }.Uri,
                HttpCompletionOption.ResponseHeadersRead, timeout.Token);
            response.EnsureSuccessStatusCode();
            await response.Content.CopyToAsync(Stream.Null, timeout.Token);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Home page warm-up skipped");
        }
    }
}
