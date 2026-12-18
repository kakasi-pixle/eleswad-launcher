using System.Diagnostics;
using System.Net.Http;
using CmlLib.Core;
using CmlLib.Core.Auth;
using CmlLib.Core.Auth.Microsoft;
using CmlLib.Core.ModLoaders.FabricMC;
using CmlLib.Core.ProcessBuilder;

namespace EleswadLauncher.Services;

public sealed class MinecraftService
{
    public async Task<MSession> SignInAsync()
    {
        AppPaths.EnsureCreated();
        var handler = new JELoginHandlerBuilder()
            .WithAccountManager(AppPaths.AccountsFile)
            .Build();

        return await handler.Authenticate();
    }

    public async Task<IReadOnlyList<string>> GetAvailableVersionsAsync(string loader)
    {
        if (string.Equals(loader, "Fabric", StringComparison.OrdinalIgnoreCase))
        {
            using var httpClient = new HttpClient();
            var fabricInstaller = new FabricInstaller(httpClient);
            var versions = await fabricInstaller.GetSupportedVersionNames();
            return versions.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        }

        var path = new MinecraftPath(AppPaths.GamePath);
        var launcher = new MinecraftLauncher(path);
        var versionsList = await launcher.GetAllVersionsAsync();
        return versionsList
            .Select(version => version.Name)
            .Where(name => !string.IsNullOrWhiteSpace(name) &&
                           !name.Contains("-fabric", StringComparison.OrdinalIgnoreCase))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    public async Task<string> InstallAsync(
        string minecraftVersion,
        string loader,
        IProgress<string>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ValidateVersion(minecraftVersion);
        AppPaths.EnsureCreated();

        var path = new MinecraftPath(AppPaths.GamePath);
        var launcher = new MinecraftLauncher(path);

        launcher.FileProgressChanged += (_, args) =>
        {
            var name = string.IsNullOrWhiteSpace(args.Name) ? "Game files" : args.Name;
            progress?.Report($"Downloading/checking: {name} ({args.ProgressedTasks}/{args.TotalTasks})");
        };

        if (string.Equals(loader, "Fabric", StringComparison.OrdinalIgnoreCase))
        {
            progress?.Report($"Installing Fabric for Minecraft {minecraftVersion}...");
            using var httpClient = new HttpClient();
            var fabricInstaller = new FabricInstaller(httpClient);
            var fabricVersionId = await fabricInstaller.Install(minecraftVersion, path);
            progress?.Report("Checking Minecraft and Fabric files...");
            await launcher.InstallAsync(fabricVersionId, cancellationToken);
            progress?.Report("Fabric installation completed.");
            return fabricVersionId;
        }

        progress?.Report("Checking official Minecraft files...");
        await launcher.InstallAsync(minecraftVersion, cancellationToken);
        progress?.Report("Minecraft installation completed.");
        return minecraftVersion;
    }

    public async Task<Process> LaunchAsync(
        string installedVersionId,
        int ramMb,
        int cpuThreads,
        MSession session)
    {
        if (string.IsNullOrWhiteSpace(installedVersionId))
            throw new InvalidOperationException("Install the selected game version first.");

        AppPaths.EnsureCreated();
        var path = new MinecraftPath(AppPaths.GamePath);
        var launcher = new MinecraftLauncher(path);

        var extraArguments = cpuThreads > 0
            ? new[] { new MArgument($"-XX:ActiveProcessorCount={cpuThreads}") }
            : Array.Empty<MArgument>();

        var options = new MLaunchOption
        {
            Session = session,
            MaximumRamMb = ramMb,
            MinimumRamMb = Math.Min(540, ramMb),
            ExtraJvmArguments = extraArguments
        };

        var process = await launcher.BuildProcessAsync(installedVersionId, options);
        process.StartInfo.UseShellExecute = true;

        if (!process.Start())
            throw new InvalidOperationException("Windows could not start Minecraft.");

        return process;
    }

    public static string GetModsDirectory() => Path.Combine(AppPaths.GamePath, "mods");

    private static void ValidateVersion(string version)
    {
        if (string.IsNullOrWhiteSpace(version) || version.Length > 32 ||
            version.Any(c => !(char.IsAsciiLetterOrDigit(c) || c is '.' or '-' or '_' or 'w')))
        {
            throw new ArgumentException("Enter a valid Minecraft version, such as 1.21.11.");
        }
    }
}
