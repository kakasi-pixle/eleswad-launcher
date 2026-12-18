using System.IO.Compression;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace EleswadLauncher.Services;

/// <summary>
/// Installs client-side visibility controls from their official Modrinth project pages.
/// These tools are only offered for Fabric + Minecraft 1.21.11, which is the version
/// each selected release is checked against.
/// </summary>
public sealed class ModrinthToolsService
{
    private static readonly HttpClient Http = CreateHttpClient();

    private static readonly ModProject[] Projects =
    [
        new("Fabric API", "fabric-api"),
        new("Mod Menu", "modmenu"),
        new("Player Visibility", "rEeBGDR0"),
        new("Item Render Toggle", "item-render-toggle")
    ];

    public async Task<IReadOnlyList<string>> InstallAsync(
        string gamePath,
        string minecraftVersion,
        string loader,
        IProgress<string>? progress = null,
        CancellationToken cancellationToken = default)
    {
        if (!string.Equals(loader, "Fabric", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Select Fabric before installing in-game tools.");

        if (!string.Equals(minecraftVersion, "1.21.11", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException(
                "The selected in-game tool releases are verified for Fabric 1.21.11 only. Select Minecraft 1.21.11 + Fabric.");

        var modsPath = Path.Combine(gamePath, "mods");
        Directory.CreateDirectory(modsPath);

        var installedIds = ReadInstalledModIds(modsPath);
        var results = new List<string>();

        foreach (var project in Projects)
        {
            cancellationToken.ThrowIfCancellationRequested();
            progress?.Report($"Checking {project.Name} on Modrinth...");

            var version = await GetLatestCompatibleReleaseAsync(
                project.ProjectId,
                minecraftVersion,
                cancellationToken);

            var file = version.Files.FirstOrDefault(item => item.Primary)
                       ?? version.Files.FirstOrDefault();

            if (file is null || string.IsNullOrWhiteSpace(file.Url) ||
                string.IsNullOrWhiteSpace(file.FileName))
            {
                throw new InvalidDataException($"Modrinth did not provide a downloadable file for {project.Name}.");
            }

            if (!Uri.TryCreate(file.Url, UriKind.Absolute, out var downloadUri) ||
                downloadUri.Scheme != Uri.UriSchemeHttps ||
                !downloadUri.Host.EndsWith("cdn.modrinth.com", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidDataException($"The download URL for {project.Name} was not a trusted Modrinth CDN URL.");
            }

            var safeFileName = Path.GetFileName(file.FileName);
            if (!string.Equals(safeFileName, file.FileName, StringComparison.Ordinal) ||
                !safeFileName.EndsWith(".jar", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidDataException($"Modrinth returned an invalid JAR file name for {project.Name}.");
            }

            var targetPath = Path.Combine(modsPath, safeFileName);
            if (File.Exists(targetPath))
            {
                results.Add($"{project.Name}: already present ({safeFileName}).");
                continue;
            }

            progress?.Report($"Downloading {project.Name}...");
            var bytes = await Http.GetByteArrayAsync(downloadUri, cancellationToken);
            if (bytes.Length is < 1024 or > 80 * 1024 * 1024)
                throw new InvalidDataException($"{project.Name} returned an unexpected file size.");

            var modId = ReadModId(bytes);
            if (string.IsNullOrWhiteSpace(modId))
                throw new InvalidDataException($"{project.Name} did not contain valid Fabric mod metadata.");

            if (installedIds.Contains(modId))
            {
                results.Add($"{project.Name}: another JAR with mod id '{modId}' is already installed; left it unchanged.");
                continue;
            }

            var temporaryPath = targetPath + ".download";
            try
            {
                await File.WriteAllBytesAsync(temporaryPath, bytes, cancellationToken);
                File.Move(temporaryPath, targetPath, overwrite: false);
            }
            finally
            {
                if (File.Exists(temporaryPath))
                    File.Delete(temporaryPath);
            }

            installedIds.Add(modId);
            results.Add($"{project.Name}: installed ({safeFileName}).");
        }

        results.Add("All installed visual controls start with their hiding options disabled. Change them inside Minecraft.");
        return results;
    }

    private static async Task<ModrinthVersion> GetLatestCompatibleReleaseAsync(
        string projectId,
        string minecraftVersion,
        CancellationToken cancellationToken)
    {
        var gameVersions = Uri.EscapeDataString(JsonSerializer.Serialize(new[] { minecraftVersion }));
        var loaders = Uri.EscapeDataString(JsonSerializer.Serialize(new[] { "fabric" }));
        var url = $"https://api.modrinth.com/v2/project/{Uri.EscapeDataString(projectId)}/version" +
                  $"?game_versions={gameVersions}&loaders={loaders}";

        using var response = await Http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        var versions = await JsonSerializer.DeserializeAsync<List<ModrinthVersion>>(
            stream,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true },
            cancellationToken);

        var compatible = versions?
            .Where(version =>
                string.Equals(version.VersionType, "release", StringComparison.OrdinalIgnoreCase) &&
                version.GameVersions.Contains(minecraftVersion, StringComparer.OrdinalIgnoreCase) &&
                version.Loaders.Contains("fabric", StringComparer.OrdinalIgnoreCase))
            .OrderByDescending(version => version.DatePublished)
            .FirstOrDefault();

        return compatible ?? throw new InvalidOperationException(
            $"No stable Fabric release was found on Modrinth for project '{projectId}' and Minecraft {minecraftVersion}.");
    }

    private static HashSet<string> ReadInstalledModIds(string modsPath)
    {
        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var jarPath in Directory.EnumerateFiles(modsPath, "*.jar", SearchOption.TopDirectoryOnly))
        {
            try
            {
                using var archive = ZipFile.OpenRead(jarPath);
                var metadata = archive.GetEntry("fabric.mod.json");
                if (metadata is null)
                    continue;

                using var stream = metadata.Open();
                using var document = JsonDocument.Parse(stream);

                if (document.RootElement.TryGetProperty("id", out var id) &&
                    id.ValueKind == JsonValueKind.String &&
                    !string.IsNullOrWhiteSpace(id.GetString()))
                {
                    ids.Add(id.GetString()!);
                }
            }
            catch (Exception ex) when (ex is IOException or InvalidDataException or JsonException)
            {
                // Leave unrelated or damaged JARs untouched; the launcher diagnostics report them separately.
            }
        }

        return ids;
    }

    private static string? ReadModId(byte[] bytes)
    {
        using var memory = new MemoryStream(bytes, writable: false);
        using var archive = new ZipArchive(memory, ZipArchiveMode.Read, leaveOpen: false);
        var metadata = archive.GetEntry("fabric.mod.json");
        if (metadata is null)
            return null;

        using var stream = metadata.Open();
        using var document = JsonDocument.Parse(stream);

        return document.RootElement.TryGetProperty("id", out var id) &&
               id.ValueKind == JsonValueKind.String
            ? id.GetString()
            : null;
    }

    private static HttpClient CreateHttpClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromMinutes(2) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd(
            "EleswadLauncher/1.1 (https://github.com/kakasi-pixle/eleswad-launcher)");
        client.DefaultRequestHeaders.Accept.Add(
            new MediaTypeWithQualityHeaderValue("application/json"));
        return client;
    }

    private sealed record ModProject(string Name, string ProjectId);

    private sealed class ModrinthVersion
    {
        [JsonPropertyName("version_type")]
        public string VersionType { get; set; } = "";

        [JsonPropertyName("date_published")]
        public DateTimeOffset DatePublished { get; set; }

        [JsonPropertyName("game_versions")]
        public List<string> GameVersions { get; set; } = [];

        [JsonPropertyName("loaders")]
        public List<string> Loaders { get; set; } = [];

        [JsonPropertyName("files")]
        public List<ModrinthFile> Files { get; set; } = [];
    }

    private sealed class ModrinthFile
    {
        [JsonPropertyName("filename")]
        public string FileName { get; set; } = "";

        [JsonPropertyName("url")]
        public string Url { get; set; } = "";

        [JsonPropertyName("primary")]
        public bool Primary { get; set; }
    }
}
