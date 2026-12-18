using System.IO.Compression;
using System.Text.Json;

namespace EleswadLauncher.Services;

public static class ModDiagnosticsService
{
    public static IReadOnlyList<string> CheckFabricMods(string instancePath)
    {
        var modsPath = Path.Combine(instancePath, "mods");
        Directory.CreateDirectory(modsPath);
        var warnings = new List<string>();
        var seenIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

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

                if (!json.RootElement.TryGetProperty("id", out var idElement) ||
                    idElement.ValueKind != JsonValueKind.String ||
                    string.IsNullOrWhiteSpace(idElement.GetString()))
                {
                    warnings.Add($"{Path.GetFileName(jar)}: invalid Fabric mod metadata (missing id).");
                    continue;
                }

                var id = idElement.GetString()!;
                if (!seenIds.Add(id))
                    warnings.Add($"{Path.GetFileName(jar)}: duplicate mod id '{id}'.");
            }
            catch (Exception ex) when (ex is JsonException or IOException)
            {
                warnings.Add($"{Path.GetFileName(jar)}: the JAR is damaged or has invalid metadata ({ex.GetType().Name}).");
            }
        }

        return warnings;
    }
}
