using System.Net.Http;
using CmlLib.Core;
using CmlLib.Core.Auth;
using CmlLib.Core.Auth.Microsoft;
using CmlLib.Core.ModLoaders.FabricMC;
using CmlLib.Core.ProcessBuilder;

namespace EleswadLauncher.Services;

public sealed class MinecraftService
{
    public async Task<MSession> SignInAsync(CancellationToken cancellationToken = default)
    {
        AppPaths.EnsureCreated();
        var handler = new JELoginHandlerBuilder()
            .WithAccountManager(AppPaths.AccountsFile)
            .Build();

        // Reuses a saved Microsoft account when possible and starts the official sign-in flow when needed.
        return await handler.Authenticate();
    }

    public async Task<string> InstallAsync(
        string instancePath,
        string minecraftVersion,
        string loader,
        IProgress<string>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ValidateVersion(minecraftVersion);
        var path = new MinecraftPath(instancePath);
        var launcher = new MinecraftLauncher(path);

        launcher.FileProgressChanged += (_, args) =>
        {
            var name = string.IsNullOrWhiteSpace(args.Name) ? "Game files" : args.Name;
            progress?.Report($"Downloading/checking: {name} ({args.ProgressedTasks}/{args.TotalTasks})");
        };

        if (string.Equals(loader, "Fabric", StringComparison.OrdinalIgnoreCase))
        {
            progress?.Report("Installing Fabric...");
            using var httpClient = new HttpClient();
            var fabricInstaller = new FabricInstaller(httpClient);
            var fabricVersionId = await fabricInstaller.Install(minecraftVersion, path);
            progress?.Report("Downloading Fabric and Minecraft files...");
            await launcher.InstallAsync(fabricVersionId, cancellationToken);
            progress?.Report("Fabric installation completed.");
            return fabricVersionId;
        }

        progress?.Report("Downloading official Minecraft files...");
        await launcher.InstallAsync(minecraftVersion, cancellationToken);
        progress?.Report("Minecraft installation completed.");
        return minecraftVersion;
    }

    public async Task LaunchAsync(
        string instancePath,
        string installedVersionId,
        int ramMb,
        MSession session,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(installedVersionId))
            throw new InvalidOperationException("Install the game version first.");

        var path = new MinecraftPath(instancePath);
        var launcher = new MinecraftLauncher(path);
        var options = new MLaunchOption
        {
            Session = session,
            MaximumRamMb = Math.Clamp(ramMb, 1024, 16384),
            MinimumRamMb = 512
        };

        var process = await launcher.BuildProcessAsync(installedVersionId, options, cancellationToken);
        process.StartInfo.UseShellExecute = true;
        if (!process.Start())
            throw new InvalidOperationException("Windows could not start Minecraft.");
    }

    public static string GetModsDirectory(string instancePath)
    {
        var mods = Path.Combine(instancePath, "mods");
        Directory.CreateDirectory(mods);
        return mods;
    }

    private static void ValidateVersion(string version)
    {
        if (string.IsNullOrWhiteSpace(version) || version.Length > 32 ||
            version.Any(c => !(char.IsAsciiLetterOrDigit(c) || c is '.' or '-' or '_')))
        {
            throw new ArgumentException("Enter a valid Minecraft version, such as 1.21.11.");
        }
    }
}
