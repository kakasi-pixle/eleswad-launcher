namespace EleswadLauncher.Models;

public sealed class InstanceProfile
{
    public string Name { get; set; } = "Main";
    public string MinecraftVersion { get; set; } = "1.21.11";
    public string Loader { get; set; } = "Fabric";
    public string? InstalledVersionId { get; set; }
    public int RamMb { get; set; } = 2048;
    // 0 means let Java use the available logical processors.
    public int CpuThreads { get; set; } = 0;
    public bool LowGraphics { get; set; } = false;
    public bool HideChat { get; set; } = false;
}
