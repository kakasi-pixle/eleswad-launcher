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
            throw new InvalidOperationException("اسم النسخة غير صالح.");

        return Path.Combine(Instances, safeName);
    }
}
