using System.IO.Compression;

namespace EleswadLauncher.Services;

public static class BackupService
{
    public static string BackupWorlds(string gamePath)
    {
        var savesPath = Path.Combine(gamePath, "saves");
        var backupsPath = Path.Combine(gamePath, "backups");
        Directory.CreateDirectory(savesPath);
        Directory.CreateDirectory(backupsPath);

        if (!Directory.EnumerateFileSystemEntries(savesPath).Any())
            throw new InvalidOperationException("There are no worlds to back up.");

        var fileName = $"worlds-{DateTime.Now:yyyyMMdd-HHmmss}.zip";
        var destination = Path.Combine(backupsPath, fileName);
        ZipFile.CreateFromDirectory(savesPath, destination, CompressionLevel.Optimal, false);
        return destination;
    }
}
