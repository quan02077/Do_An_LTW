using DoAnLTW.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;

namespace DoAnLTW.Tests.Services;

public class LocalSettingsConfigurationTests : IDisposable
{
    private const string LocalKey = "LocalSettingsTest:Secret";
    private const string EnvKey = "LocalSettingsTest__EnvWins";
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "basau-local-settings-" + Guid.NewGuid().ToString("N"));

    public LocalSettingsConfigurationTests()
    {
        Directory.CreateDirectory(_dir);
    }

    public void Dispose()
    {
        Environment.SetEnvironmentVariable(EnvKey, null);
        try { Directory.Delete(_dir, recursive: true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }

    [Fact]
    public void Local_file_overrides_base_but_environment_variable_still_wins()
    {
        File.WriteAllText(Path.Combine(_dir, "appsettings.Local.json"),
            "{ \"LocalSettingsTest\": { \"Secret\": \"from-local\", \"EnvWins\": \"from-local\" } }");
        Environment.SetEnvironmentVariable(EnvKey, "from-env");

        var config = new ConfigurationManager();
        config.AddInMemoryCollection(new Dictionary<string, string?>
        {
            [LocalKey] = "from-base",
            [EnvKey.Replace("__", ":")] = "from-base",
        });
        config.AddEnvironmentVariables();
        config.AddLocalSettingsFile(new PhysicalFileProvider(_dir));

        Assert.Equal("from-local", config[LocalKey]);
        Assert.Equal("from-env", config[EnvKey.Replace("__", ":")]);
    }

    [Fact]
    public void Missing_local_file_is_ignored_and_base_value_is_kept()
    {
        var config = new ConfigurationManager();
        config.AddInMemoryCollection(new Dictionary<string, string?> { [LocalKey] = "from-base" });
        config.AddEnvironmentVariables();

        config.AddLocalSettingsFile(new PhysicalFileProvider(_dir));

        Assert.Equal("from-base", config[LocalKey]);
    }
}
