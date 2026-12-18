namespace EleswadLauncher.Models;

public sealed class InstanceProfile
{
    public string Name { get; set; } = "Main";
    public string MinecraftVersion { get; set; } = "1.21.11";
    public string Loader { get; set; } = "Fabric";
    public string? InstalledVersionId { get; set; }
    public int RamMb { get; set; } = 2048;
}
