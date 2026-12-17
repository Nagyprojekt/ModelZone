using System.IO;
using System.Text.Json;
using LegoMakettApp.Models;

namespace LegoMakettApp.Services;

public sealed class BackendConfigService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public string ConfigFilePath { get; }

    public BackendConfigService()
    {
        ConfigFilePath = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
    }

    public BackendSettings Load()
    {
        try
        {
            if (!File.Exists(ConfigFilePath))
            {
                var defaults = new BackendSettings();
                Save(defaults);
                return defaults;
            }

            var json = File.ReadAllText(ConfigFilePath);
            var root = JsonSerializer.Deserialize<AppSettingsRoot>(json, JsonOptions);
            return root?.Backend ?? new BackendSettings();
        }
        catch
        {
            return new BackendSettings();
        }
    }

    public void Save(BackendSettings settings)
    {
        var root = new AppSettingsRoot { Backend = settings };
        var json = JsonSerializer.Serialize(root, JsonOptions);
        File.WriteAllText(ConfigFilePath, json);
    }
}
