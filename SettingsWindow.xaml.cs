using EleswadLauncher.Models;
using System.Windows;

namespace EleswadLauncher;

public partial class SettingsWindow : Window
{
    public LauncherSettings Settings { get; }

    public SettingsWindow(LauncherSettings current)
    {
        InitializeComponent();
        Settings = new LauncherSettings
        {
            MinecraftVersion = current.MinecraftVersion,
            Loader = current.Loader,
            RamMb = current.RamMb,
            CpuThreads = current.CpuThreads,
            LowGraphics = current.LowGraphics,
            HideChat = current.HideChat,
            InstalledVersionId = current.InstalledVersionId,
            InstalledLoader = current.InstalledLoader
        };

        RamTextBox.Text = Settings.RamMb.ToString();
        CpuThreadsTextBox.Text = Settings.CpuThreads.ToString();
        LowGraphicsCheckBox.IsChecked = Settings.LowGraphics;
        HideChatCheckBox.IsChecked = Settings.HideChat;
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (!int.TryParse(RamTextBox.Text.Trim(), out var ram) || ram is < 540 or > 8192)
        {
            MessageBox.Show("RAM must be a whole number from 540 to 8192 MB.",
                "Invalid RAM", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!int.TryParse(CpuThreadsTextBox.Text.Trim(), out var threads) ||
            threads < 0 || threads > Environment.ProcessorCount)
        {
            MessageBox.Show($"CPU threads must be 0 (automatic) through {Environment.ProcessorCount}.",
                "Invalid CPU limit", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        Settings.RamMb = ram;
        Settings.CpuThreads = threads;
        Settings.LowGraphics = LowGraphicsCheckBox.IsChecked == true;
        Settings.HideChat = HideChatCheckBox.IsChecked == true;
        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
