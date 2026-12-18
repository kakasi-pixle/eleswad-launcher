namespace EleswadLauncher.Models;

public sealed class LauncherSettings
{
    public string PlayerName { get; set; } = "Player";
    public string MinecraftVersion { get; set; } = "1.21.11";
    public string Loader { get; set; } = "Fabric";
    public int RamMb { get; set; } = 2048;
    public int CpuThreads { get; set; } = 0;
    public bool LowGraphics { get; set; } = false;
    public bool HideChat { get; set; } = false;
    public string? InstalledVersionId { get; set; }
    public string? InstalledLoader { get; set; }
}
