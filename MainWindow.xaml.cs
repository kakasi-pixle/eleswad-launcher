using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using CmlLib.Core.Auth;
using EleswadLauncher.Models;
using EleswadLauncher.Services;

namespace EleswadLauncher;

public partial class MainWindow : Window
{
    private readonly InstanceStore _store = new();
    private readonly MinecraftService _minecraft = new();
    private readonly ObservableCollection<string> _instances = new();
    private MSession? _session;
    private InstanceProfile? _activeProfile;
    private bool _isBusy;
    private bool _loadingVersions;

    public MainWindow()
    {
        InitializeComponent();
        AppPaths.EnsureCreated();
        InstancePicker.ItemsSource = _instances;
        LoadInstances();
        Log("Eleswad Launcher started.");
        Log("Separate instances are stored under %AppData%\\EleswadLauncher\\instances.");
        _ = LoadAvailableVersionsAsync();
    }

    private void LoadInstances()
    {
        _instances.Clear();
        foreach (var name in _store.GetInstanceNames())
            _instances.Add(name);

        if (_instances.Count == 0)
        {
            var defaultPath = AppPaths.GetInstancePath("Main");
            AppPaths.EnsureInstanceFolders(defaultPath);
            _store.Save(new InstanceProfile { Name = "Main" });
            _instances.Add("Main");
        }

        InstancePicker.SelectedIndex = 0;
    }

    private void InstancePicker_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (InstancePicker.SelectedItem is not string name)
            return;

        try
        {
            _activeProfile = _store.Load(name);
            VersionBox.Text = _activeProfile.MinecraftVersion;
            LoaderBox.SelectedIndex = string.Equals(_activeProfile.Loader, "Fabric", StringComparison.OrdinalIgnoreCase) ? 1 : 0;
            RamTextBox.Text = _activeProfile.RamMb.ToString();
            CpuThreadsBox.Text = _activeProfile.CpuThreads.ToString();
            LowGraphicsCheckBox.IsChecked = _activeProfile.LowGraphics;
            HideChatCheckBox.IsChecked = _activeProfile.HideChat;
            InstancePathText.Text = AppPaths.GetInstancePath(name);
            Log($"Selected instance: {name}");
        }
        catch (Exception ex)
        {
            ShowError("Could not open instance", ex);
        }
    }

    private void NewInstance_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new NewInstanceWindow { Owner = this };
        if (dialog.ShowDialog() != true)
            return;

        var name = dialog.InstanceName.Trim();
        if (string.IsNullOrWhiteSpace(name))
            return;

        try
        {
            var path = AppPaths.GetInstancePath(name);
            if (Directory.Exists(path))
            {
                MessageBox.Show("An instance with this name already exists.", "Eleswad Launcher", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            AppPaths.EnsureInstanceFolders(path);
            var profile = new InstanceProfile { Name = name };
            _store.Save(profile);
            _instances.Add(name);
            InstancePicker.SelectedItem = name;
            Log($"Created isolated instance: {name}");
        }
        catch (Exception ex)
        {
            ShowError("Could not create instance", ex);
        }
    }

    private async void SignIn_Click(object sender, RoutedEventArgs e)
    {
        if (_isBusy)
            return;

        SetBusy(true, "Opening Microsoft sign-in...");
        try
        {
            _session = await _minecraft.SignInAsync();
            AccountName.Text = _session.Username;
            SignInButton.Content = "Account ready";
            Log($"Signed in as {_session.Username}.");
            SetStatus("Signed in");
        }
        catch (Exception ex)
        {
            ShowError("Microsoft sign-in failed", ex);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async void LoaderBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_loadingVersions && IsLoaded)
            await LoadAvailableVersionsAsync();
    }

    private async Task LoadAvailableVersionsAsync()
    {
        if (_loadingVersions)
            return;

        _loadingVersions = true;
        try
        {
            var loader = (LoaderBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Fabric";
            var versions = await _minecraft.GetAvailableVersionsAsync(loader);
            var names = versions.ToList();

            if (string.Equals(loader, "Fabric", StringComparison.OrdinalIgnoreCase) &&
                !names.Contains("1.21.11", StringComparer.OrdinalIgnoreCase))
            {
                names.Insert(0, "1.21.11");
                Log("Fabric metadata did not list 1.21.11; it remains editable, but install support must be confirmed by Fabric.");
            }

            VersionBox.ItemsSource = names;
            if (_activeProfile is not null)
                VersionBox.Text = _activeProfile.MinecraftVersion;
            else if (names.Contains("1.21.11", StringComparer.OrdinalIgnoreCase))
                VersionBox.Text = "1.21.11";

            Log($"Loaded {names.Count} {loader} version choices.");
        }
        catch (Exception ex)
        {
            Log($"Could not refresh version list: {ex.Message}");
            VersionBox.Text = string.IsNullOrWhiteSpace(VersionBox.Text) ? "1.21.11" : VersionBox.Text;
        }
        finally
        {
            _loadingVersions = false;
        }
    }

    private async void Install_Click(object sender, RoutedEventArgs e)
    {
        if (_isBusy || _activeProfile is null)
            return;

        try
        {
            SaveCurrentSettings();
            var instancePath = AppPaths.GetInstancePath(_activeProfile.Name);
            var progress = new Progress<string>(message =>
            {
                StatusText.Text = message;
                Log(message);
            });

            SetBusy(true, "Installing...");
            var installedId = await _minecraft.InstallAsync(
                instancePath,
                _activeProfile.MinecraftVersion,
                _activeProfile.Loader,
                progress);

            _activeProfile.InstalledVersionId = installedId;
            _store.Save(_activeProfile);
            ActivityProgress.Value = 100;
            SetStatus("Installation complete");
            Log($"Installed game profile: {installedId}");
        }
        catch (Exception ex)
        {
            ShowError("Installation failed", ex);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async void Launch_Click(object sender, RoutedEventArgs e)
    {
        if (_isBusy || _activeProfile is null)
            return;

        if (_session is null)
        {
            MessageBox.Show("Sign in with a Microsoft account that owns Minecraft: Java Edition first.",
                "Eleswad Launcher", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        try
        {
            SaveCurrentSettings();
            var instancePath = AppPaths.GetInstancePath(_activeProfile.Name);

            if (string.Equals(_activeProfile.Loader, "Fabric", StringComparison.OrdinalIgnoreCase))
            {
                var warnings = ModDiagnosticsService.CheckFabricMods(instancePath);
                if (warnings.Count > 0)
                {
                    var message = "The following mods need attention before launch:\n\n" +
                                  string.Join("\n", warnings.Take(12)) +
                                  (warnings.Count > 12 ? $"\n...and {warnings.Count - 12} more." : "") +
                                  "\n\nContinue anyway?";
                    var answer = MessageBox.Show(message, "Mod compatibility check",
                        MessageBoxButton.YesNo, MessageBoxImage.Warning);
                    if (answer != MessageBoxResult.Yes)
                        return;
                }
            }

            GameSettingsService.ApplyClientOptions(
                instancePath,
                _activeProfile.LowGraphics,
                _activeProfile.HideChat);

            SetBusy(true, "Starting Minecraft...");
            var startedAt = DateTime.Now;
            var gameProcess = await _minecraft.LaunchAsync(
                instancePath,
                _activeProfile.InstalledVersionId ?? string.Empty,
                _activeProfile.RamMb,
                _activeProfile.CpuThreads,
                _session);

            gameProcess.EnableRaisingEvents = true;
            gameProcess.Exited += (_, _) => Dispatcher.Invoke(() => OnGameExited(instancePath, startedAt));
            SetStatus("Minecraft started");
            Log($"Started {_activeProfile.InstalledVersionId} from instance {_activeProfile.Name}.");
        }
        catch (Exception ex)
        {
            ShowError("Could not launch Minecraft", ex);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private void OnGameExited(string instancePath, DateTime startedAt)
    {
        try
        {
            var crashFolder = Path.Combine(instancePath, "crash-reports");
            var latest = Directory.Exists(crashFolder)
                ? Directory.EnumerateFiles(crashFolder, "*.txt")
                    .Select(file => new FileInfo(file))
                    .Where(info => info.LastWriteTime >= startedAt.AddSeconds(-2))
                    .OrderByDescending(info => info.LastWriteTime)
                    .FirstOrDefault()
                : null;

            if (latest is not null)
            {
                Log($"Minecraft wrote a crash report: {latest.FullName}");
                MessageBox.Show(
                    $"Minecraft closed after writing a crash report.\n\n{latest.FullName}\n\nThe report can help identify a mod or another game error.",
                    "Minecraft crash report",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
            else
            {
                Log("Minecraft process closed.");
            }
        }
        catch (Exception ex)
        {
            Log($"Could not inspect the game exit: {ex.Message}");
        }
    }

    private void BackupWorlds_Click(object sender, RoutedEventArgs e)
    {
        if (_activeProfile is null)
            return;

        try
        {
            var archive = BackupService.BackupWorlds(AppPaths.GetInstancePath(_activeProfile.Name));
            Log($"World backup created: {archive}");
            MessageBox.Show($"World backup created:\n{archive}", "Backup complete",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            ShowError("Could not back up worlds", ex);
        }
    }

    private void OpenMods_Click(object sender, RoutedEventArgs e)
    {
        if (_activeProfile is null)
            return;

        OpenFolder(MinecraftService.GetModsDirectory(AppPaths.GetInstancePath(_activeProfile.Name)));
    }

    private void OpenInstanceFolder_Click(object sender, RoutedEventArgs e)
    {
        if (_activeProfile is null)
            return;

        OpenFolder(AppPaths.GetInstancePath(_activeProfile.Name));
    }

    private void SaveCurrentSettings()
    {
        if (_activeProfile is null)
            return;

        if (!int.TryParse(RamTextBox.Text.Trim(), out var ram) || ram is < 540 or > 8192)
            throw new ArgumentOutOfRangeException(nameof(RamTextBox), "RAM must be a whole number from 540 to 8192 MB.");

        if (!int.TryParse(CpuThreadsBox.Text.Trim(), out var threads) ||
            threads < 0 || threads > Environment.ProcessorCount)
        {
            throw new ArgumentOutOfRangeException(nameof(CpuThreadsBox),
                $"CPU threads must be 0 (automatic) through {Environment.ProcessorCount}.");
        }

        var version = VersionBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(version))
            throw new ArgumentException("Choose a Minecraft version.");

        _activeProfile.MinecraftVersion = version;
        _activeProfile.Loader = (LoaderBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Fabric";
        _activeProfile.RamMb = ram;
        _activeProfile.CpuThreads = threads;
        _activeProfile.LowGraphics = LowGraphicsCheckBox.IsChecked == true;
        _activeProfile.HideChat = HideChatCheckBox.IsChecked == true;
        _store.Save(_activeProfile);
    }

    private void OpenFolder(string path)
    {
        Directory.CreateDirectory(path);
        Process.Start(new ProcessStartInfo { FileName = path, UseShellExecute = true });
    }

    private void SetBusy(bool busy, string? status = null)
    {
        _isBusy = busy;
        InstallButton.IsEnabled = !busy;
        LaunchButton.IsEnabled = !busy;
        SignInButton.IsEnabled = !busy;
        InstancePicker.IsEnabled = !busy;
        VersionBox.IsEnabled = !busy;
        LoaderBox.IsEnabled = !busy;
        RamTextBox.IsEnabled = !busy;
        CpuThreadsBox.IsEnabled = !busy;
        if (!string.IsNullOrWhiteSpace(status))
        {
            StatusText.Text = status;
            Log(status);
        }
        if (busy)
            ActivityProgress.Value = 0;
        ActivityProgress.IsIndeterminate = busy;
        if (!busy)
            ActivityProgress.IsIndeterminate = false;
    }

    private void SetStatus(string message) => StatusText.Text = message;

    private void Log(string message)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.Invoke(() => Log(message));
            return;
        }

        LogBox.AppendText($"[{DateTime.Now:HH:mm:ss}] {message}{Environment.NewLine}");
        LogBox.ScrollToEnd();
    }

    private void ShowError(string title, Exception exception)
    {
        SetStatus("Error");
        Log($"ERROR: {exception}");
        MessageBox.Show(
            $"{exception.Message}\n\nMore details are available in the activity log.",
            title,
            MessageBoxButton.OK,
            MessageBoxImage.Error);
    }
}
