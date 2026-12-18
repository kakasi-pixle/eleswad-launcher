using System.Text.Json;
using EleswadLauncher.Models;

namespace EleswadLauncher.Services;

public sealed class InstanceStore
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public IReadOnlyList<string> GetInstanceNames()
    {
        AppPaths.EnsureCreated();
        return Directory.GetDirectories(AppPaths.Instances)
            .Select(Path.GetFileName)
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Cast<string>()
            .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    public InstanceProfile Load(string name)
    {
        var folder = AppPaths.GetInstancePath(name);
        AppPaths.EnsureInstanceFolders(folder);
        var file = Path.Combine(folder, "launcher-instance.json");

        if (!File.Exists(file))
        {
            var fresh = new InstanceProfile { Name = name };
            Save(fresh);
            return fresh;
        }

        try
        {
            var json = File.ReadAllText(file);
            var profile = JsonSerializer.Deserialize<InstanceProfile>(json, JsonOptions);
            return profile ?? new InstanceProfile { Name = name };
        }
        catch (JsonException)
        {
            return new InstanceProfile { Name = name };
        }
    }

    public void Save(InstanceProfile profile)
    {
        var folder = AppPaths.GetInstancePath(profile.Name);
        AppPaths.EnsureInstanceFolders(folder);
        var file = Path.Combine(folder, "launcher-instance.json");
        File.WriteAllText(file, JsonSerializer.Serialize(profile, JsonOptions));
    }
}
