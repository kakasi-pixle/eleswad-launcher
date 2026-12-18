using System.Text.Json;
using EleswadLauncher.Models;

namespace EleswadLauncher.Services;

public sealed class SettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public LauncherSettings Load()
    {
        AppPaths.EnsureCreated();
        if (!File.Exists(AppPaths.SettingsFile))
        {
            var settings = new LauncherSettings();
            Save(settings);
            return settings;
        }

        try
        {
            return JsonSerializer.Deserialize<LauncherSettings>(
                File.ReadAllText(AppPaths.SettingsFile), JsonOptions) ?? new LauncherSettings();
        }
        catch (JsonException)
        {
            var settings = new LauncherSettings();
            Save(settings);
            return settings;
        }
    }

    public void Save(LauncherSettings settings)
    {
        AppPaths.EnsureCreated();
        File.WriteAllText(AppPaths.SettingsFile,
            JsonSerializer.Serialize(settings, JsonOptions));
    }
}
