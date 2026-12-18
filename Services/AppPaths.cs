namespace EleswadLauncher.Services;

public static class AppPaths
{
    public static string Root { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "EleswadLauncher");

    public static string GamePath => Path.Combine(Root, "game");
    public static string SettingsFile => Path.Combine(Root, "settings.json");
    public static string AccountsFile => Path.Combine(Root, "accounts.json");

    public static void EnsureCreated()
    {
        Directory.CreateDirectory(Root);

        string[] folders =
        [
            "assets", "backups", "config", "crash-reports", "data", "downloads",
            "libraries", "logs", "mods", "resourcepacks", "saves", "screenshots",
            "server-resource-packs", "shaderpacks", "versions"
        ];

        Directory.CreateDirectory(GamePath);
        foreach (var folder in folders)
            Directory.CreateDirectory(Path.Combine(GamePath, folder));
    }
}
