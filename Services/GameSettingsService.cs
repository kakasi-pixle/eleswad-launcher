using System.Text.Json;

namespace EleswadLauncher.Services;

public static class GameSettingsService
{
    private static readonly string[] LowGraphicsKeys =
    [
        "renderDistance", "simulationDistance", "graphics", "particles",
        "clouds", "entityShadows", "entityDistanceScaling", "biomeBlendRadius"
    ];

    private static readonly string[] ChatKeys = ["chatVisibility"];

    public static void ApplyClientOptions(string gamePath, bool lowGraphics, bool hideChat)
    {
        var optionsPath = Path.Combine(gamePath, "options.txt");
        var backupPath = Path.Combine(gamePath, "eleswad-options-backup.json");
        var options = ReadOptions(optionsPath);
        var backup = ReadBackup(backupPath);
        var changed = false;

        if (lowGraphics)
        {
            var targets = new Dictionary<string, string>
            {
                ["renderDistance"] = "2",
                ["simulationDistance"] = "5",
                ["graphics"] = "fast",
                ["particles"] = "2",
                ["clouds"] = "false",
                ["entityShadows"] = "false",
                ["entityDistanceScaling"] = "0.5",
                ["biomeBlendRadius"] = "0"
            };

            ApplyGroup(targets, options, backup);
            changed = true;
        }
        else
        {
            RestoreGroup(LowGraphicsKeys, options, backup, ref changed);
        }

        if (hideChat)
        {
            ApplyGroup(new Dictionary<string, string> { ["chatVisibility"] = "2" }, options, backup);
            changed = true;
        }
        else
        {
            RestoreGroup(ChatKeys, options, backup, ref changed);
        }

        if (changed)
            File.WriteAllLines(optionsPath, options.Select(pair => $"{pair.Key}:{pair.Value}"));

        if (backup.Count == 0)
        {
            if (File.Exists(backupPath))
                File.Delete(backupPath);
        }
        else
        {
            File.WriteAllText(backupPath,
                JsonSerializer.Serialize(backup, new JsonSerializerOptions { WriteIndented = true }));
        }
    }

    private static Dictionary<string, string> ReadOptions(string path)
    {
        var options = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (!File.Exists(path))
            return options;

        foreach (var line in File.ReadAllLines(path))
        {
            var separator = line.IndexOf(':');
            if (separator <= 0)
                continue;

            var key = line[..separator].Trim();
            var value = line[(separator + 1)..].Trim();
            if (key.Length > 0)
                options[key] = value;
        }

        return options;
    }

    private static Dictionary<string, string?> ReadBackup(string path)
    {
        if (!File.Exists(path))
            return new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);

        try
        {
            return JsonSerializer.Deserialize<Dictionary<string, string?>>(File.ReadAllText(path))
                   ?? new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        }
        catch (JsonException)
        {
            return new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        }
    }

    private static void ApplyGroup(
        IReadOnlyDictionary<string, string> targets,
        Dictionary<string, string> options,
        Dictionary<string, string?> backup)
    {
        foreach (var (key, value) in targets)
        {
            if (!backup.ContainsKey(key))
                backup[key] = options.TryGetValue(key, out var original) ? original : null;

            options[key] = value;
        }
    }

    private static void RestoreGroup(
        IEnumerable<string> keys,
        Dictionary<string, string> options,
        Dictionary<string, string?> backup,
        ref bool changed)
    {
        foreach (var key in keys)
        {
            if (!backup.TryGetValue(key, out var original))
                continue;

            if (original is null)
                options.Remove(key);
            else
                options[key] = original;

            backup.Remove(key);
            changed = true;
        }
    }
}
