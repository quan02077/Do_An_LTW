using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Configuration.EnvironmentVariables;
using Microsoft.Extensions.Configuration.Json;
using Microsoft.Extensions.FileProviders;

namespace DoAnLTW.Services;

/// <summary>
/// nạp file appsettings.Local.json (tùy chọn, không bắt buộc) cho cấu hình cục bộ của máy phát triển hoặc host,
/// ví dụ Payments:WebhookSecret. File này nằm trong .gitignore nên khóa thật không bị commit.
/// - Thứ tự ưu tiên: appsettings.json &lt; appsettings.{Env}.json &lt; appsettings.Local.json &lt; user-secrets &lt; biến môi trường &lt; dòng lệnh.
/// - Nguồn được chèn ngay trước nguồn biến môi trường mặc định, nên biến môi trường và dòng lệnh vẫn thắng.
/// </summary>
public static class LocalSettingsConfiguration
{
    public const string FileName = "appsettings.Local.json";

    public static void AddLocalSettingsFile(this ConfigurationManager configuration, IFileProvider contentRootFileProvider)
    {
        var source = new JsonConfigurationSource
        {
            Path = FileName,
            Optional = true,
            ReloadOnChange = true,
            FileProvider = contentRootFileProvider,
        };

        var sources = configuration.Sources;
        var envIndex = -1;
        for (var i = 0; i < sources.Count; i++)
        {
            if (sources[i] is EnvironmentVariablesConfigurationSource { Prefix: null })
            {
                envIndex = i;
                break;
            }
        }

        if (envIndex < 0)
        {
            sources.Add(source);
        }
        else
        {
            sources.Insert(envIndex, source);
        }
    }
}
