namespace EleswadLauncher.Services;

public static class AppPaths
{
    public static string Root { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "EleswadLauncher");

    public static string Instances => Path.Combine(Root, "instances");
    public static string AccountsFile => Path.Combine(Root, "accounts.json");

    public static void EnsureCreated()
    {
        Directory.CreateDirectory(Root);
        Directory.CreateDirectory(Instances);
    }

    public static string GetInstancePath(string instanceName)
    {
        var safeName = string.Concat(instanceName.Select(c =>
            Path.GetInvalidFileNameChars().Contains(c) ? '_' : c)).Trim();

        if (string.IsNullOrWhiteSpace(safeName))
            throw new InvalidOperationException("Instance name is invalid.");

        return Path.Combine(Instances, safeName);
    }

    public static void EnsureInstanceFolders(string instancePath)
    {
        // Each instance is isolated: its worlds, mods, configs and game files are separate.
        string[] folders =
        [
            "assets", "backups", "config", "crash-reports", "data", "downloads",
            "libraries", "logs", "mods", "resourcepacks", "saves", "screenshots",
            "shaderpacks", "versions"
        ];

        Directory.CreateDirectory(instancePath);
        foreach (var folder in folders)
            Directory.CreateDirectory(Path.Combine(instancePath, folder));
    }
}
