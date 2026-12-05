using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Memory.App.Services;

/// <summary>把设置存成 %APPDATA%\Memory\settings.json，与数据库放在一起。</summary>
public sealed class SettingsStore
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    public SettingsStore(string? filePath = null)
    {
        FilePath = filePath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "Memory",
            "settings.json");
    }

    public string FilePath { get; }

    public AppSettings Load()
    {
        try
        {
            if (!File.Exists(FilePath))
            {
                return AppSettings.CreateDefault();
            }

            var settings = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath), Options)
                           ?? AppSettings.CreateDefault();

            settings.Clamp();
            return settings;
        }
        catch
        {
            // 文件损坏或格式不认识时回到默认值，不要让设置挡住启动
            return AppSettings.CreateDefault();
        }
    }

    public void Save(AppSettings settings)
    {
        try
        {
            var folder = Path.GetDirectoryName(FilePath);
            if (!string.IsNullOrEmpty(folder))
            {
                Directory.CreateDirectory(folder);
            }

            File.WriteAllText(FilePath, JsonSerializer.Serialize(settings, Options));
        }
        catch
        {
            // 写不进去不影响本次使用，下次启动会回到上一次成功的值
        }
    }
}
