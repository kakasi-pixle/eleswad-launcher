using System.IO.Compression;
using System.Text.Json;

namespace EleswadLauncher.Services;

public static class ModDiagnosticsService
{
    public static IReadOnlyList<string> CheckFabricMods(string gamePath)
    {
        var modsPath = Path.Combine(gamePath, "mods");
        Directory.CreateDirectory(modsPath);

        var warnings = new List<string>();
        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var dependencies = new List<(string File, string[] Required)>();
        var conflicts = new List<(string File, string[] Breaks)>();

        foreach (var jar in Directory.EnumerateFiles(modsPath, "*.jar", SearchOption.TopDirectoryOnly))
        {
            try
            {
                using var file = File.OpenRead(jar);
                using var archive = new ZipArchive(file, ZipArchiveMode.Read, leaveOpen: false);
                var metadata = archive.GetEntry("fabric.mod.json");

                if (metadata is null)
                {
                    warnings.Add($"{Path.GetFileName(jar)}: no fabric.mod.json; it may not be a Fabric mod.");
                    continue;
                }

                using var stream = metadata.Open();
                using var json = JsonDocument.Parse(stream);
                var root = json.RootElement;

                if (!root.TryGetProperty("id", out var idElement) ||
                    idElement.ValueKind != JsonValueKind.String ||
                    string.IsNullOrWhiteSpace(idElement.GetString()))
                {
                    warnings.Add($"{Path.GetFileName(jar)}: invalid Fabric metadata (missing id).");
                    continue;
                }

                var id = idElement.GetString()!;
                if (!ids.Add(id))
                    warnings.Add($"{Path.GetFileName(jar)}: duplicate mod id '{id}'.");

                dependencies.Add((Path.GetFileName(jar), ReadDependencyIds(root, "depends")));
                conflicts.Add((Path.GetFileName(jar), ReadDependencyIds(root, "breaks")));
            }
            catch (Exception ex) when (ex is JsonException or IOException)
            {
                warnings.Add($"{Path.GetFileName(jar)}: damaged JAR or invalid metadata ({ex.GetType().Name}).");
            }
        }

        foreach (var mod in dependencies)
        {
            foreach (var dependency in mod.Required)
            {
                if (dependency is "minecraft" or "fabricloader" or "java")
                    continue;

                if (!ids.Contains(dependency))
                    warnings.Add($"{mod.File}: required dependency '{dependency}' was not found in the mods folder.");
            }
        }

        foreach (var mod in conflicts)
        {
            foreach (var broken in mod.Breaks)
            {
                if (ids.Contains(broken))
                    warnings.Add($"{mod.File}: declares that it conflicts with '{broken}'.");
            }
        }

        return warnings;
    }

    private static string[] ReadDependencyIds(JsonElement root, string propertyName)
    {
        if (!root.TryGetProperty(propertyName, out var property) ||
            property.ValueKind != JsonValueKind.Object)
            return [];

        return property.EnumerateObject().Select(item => item.Name).ToArray();
    }
}
