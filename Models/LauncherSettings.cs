namespace EleswadLauncher.Models;

public sealed class LauncherSettings
{
    public string MinecraftVersion { get; set; } = "1.21.11";
    public string Loader { get; set; } = "Fabric";
    public int RamMb { get; set; } = 2048;
    // 0 = automatic; otherwise limits the processor count visible to Java.
    public int CpuThreads { get; set; } = 0;
    public bool LowGraphics { get; set; } = false;
    public bool HideChat { get; set; } = false;
    public string? InstalledVersionId { get; set; }
    public string? InstalledLoader { get; set; }
}
