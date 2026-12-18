using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using CmlLib.Core.Auth;
using EleswadLauncher.Models;
using EleswadLauncher.Services;

namespace EleswadLauncher;

public partial class MainWindow : Window
{
    private readonly SettingsStore _settingsStore = new();
    private readonly MinecraftService _minecraft = new();
    private readonly ModrinthToolsService _visualTools = new();
    private LauncherSettings _settings = new();
    private MSession? _session;
    private bool _isBusy;
    private bool _loadingVersions;

    public MainWindow()
    {
        InitializeComponent();
        AppPaths.EnsureCreated();

        _settings = _settingsStore.Load();
        VersionBox.Text = _settings.MinecraftVersion;
        LoaderBox.SelectedIndex = string.Equals(_settings.Loader, "Fabric", StringComparison.OrdinalIgnoreCase) ? 1 : 0;
        GamePathText.Text = AppPaths.GamePath;

        Log("Eleswad Launcher ready.");
        Log("One game folder is used. Worlds, mods, configs, versions and cached files are stored locally.");
        Log("Sign in with a Microsoft account that owns Minecraft: Java Edition to play.");
        _ = LoadAvailableVersionsAsync();
    }

    private async void SignIn_Click(object sender, RoutedEventArgs e)
    {
        if (_isBusy)
            return;

        SetBusy(true, "Opening Microsoft sign-in...");
        try
        {
            _session = await _minecraft.SignInAsync();
            AccountNameText.Text = _session.Username;
            SignInButton.Content = "Connected";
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

    private void Settings_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SettingsWindow(_settings) { Owner = this };
        if (dialog.ShowDialog() != true)
            return;

        _settings.RamMb = dialog.Settings.RamMb;
        _settings.CpuThreads = dialog.Settings.CpuThreads;
        _settingsStore.Save(_settings);
        Log("Launcher settings saved.");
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
            var loader = GetSelectedLoader();
            var versions = await _minecraft.GetAvailableVersionsAsync(loader);
            var names = versions.ToList();

            if (string.Equals(loader, "Fabric", StringComparison.OrdinalIgnoreCase))
            {
                var recommended = names.FirstOrDefault(name =>
                    string.Equals(name, "1.21.11", StringComparison.OrdinalIgnoreCase));

                if (recommended is not null)
                {
                    names.Remove(recommended);
                    names.Insert(0, recommended);
                }
                else
                {
                    Log("Fabric metadata does not currently list 1.21.11 as supported. It remains editable, but installation may fail.");
                }
            }

            VersionBox.ItemsSource = names;
            VersionBox.Text = _settings.MinecraftVersion;
            Log($"Loaded {names.Count} {loader} versions.");
        }
        catch (Exception ex)
        {
            Log($"Could not refresh versions: {ex.Message}");
            VersionBox.Text = _settings.MinecraftVersion;
        }
        finally
        {
            _loadingVersions = false;
        }
    }


    private async void InstallVisualTools_Click(object sender, RoutedEventArgs e)
    {
        if (_isBusy)
            return;

        try
        {
            SaveCurrentProfile();
            SetBusy(true, "Checking in-game tools for this Fabric version...");

            var progress = new Progress<string>(message =>
            {
                StatusText.Text = message;
                Log(message);
            });

            var results = await _visualTools.InstallAsync(
                AppPaths.GamePath,
                _settings.MinecraftVersion,
                _settings.Loader,
                progress);

            foreach (var result in results)
                Log(result);

            SetStatus("In-game tools checked");
            MessageBox.Show(
                string.Join(Environment.NewLine, results),
                "In-game tools",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            ShowError("Could not install in-game tools", ex);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async void Install_Click(object sender, RoutedEventArgs e)
    {
        if (_isBusy)
            return;

        try
        {
            SaveCurrentProfile();
            SetBusy(true, "Installing selected version...");

            var progress = new Progress<string>(message =>
            {
                StatusText.Text = message;
                Log(message);
            });

            var installedId = await _minecraft.InstallAsync(
                _settings.MinecraftVersion,
                _settings.Loader,
                progress);

            _settings.InstalledVersionId = installedId;
            _settings.InstalledLoader = _settings.Loader;
            _settingsStore.Save(_settings);
            ActivityProgress.Value = 100;
            SetStatus("Installation complete");
            Log($"Installed profile: {installedId}");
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
        if (_isBusy)
            return;

        if (_session is null)
        {
            MessageBox.Show("Sign in with a Microsoft account that owns Minecraft: Java Edition first.",
                "Sign in required", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        try
        {
            SaveCurrentProfile();

            if (string.IsNullOrWhiteSpace(_settings.InstalledVersionId))
                throw new InvalidOperationException("Click Install / Update before entering the game.");

            if (!string.Equals(_settings.InstalledLoader, _settings.Loader, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("The selected loader changed. Click Install / Update before entering the game.");

            if (!string.Equals(_settings.MinecraftVersion,
                    _settings.InstalledVersionId.Split('-')[0], StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(_settings.MinecraftVersion, _settings.InstalledVersionId, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("The selected game version changed. Click Install / Update before entering the game.");
            }

            if (string.Equals(_settings.Loader, "Fabric", StringComparison.OrdinalIgnoreCase))
            {
                var warnings = ModDiagnosticsService.CheckFabricMods(AppPaths.GamePath);
                if (warnings.Count > 0)
                {
                    var message = "The mod check found problems:\n\n" +
                                  string.Join("\n", warnings.Take(12)) +
                                  (warnings.Count > 12 ? $"\n...and {warnings.Count - 12} more." : "") +
                                  "\n\nStart anyway?";
                    var answer = MessageBox.Show(
                        message,
                        "Fabric mod check",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Warning);

                    if (answer != MessageBoxResult.Yes)
                        return;
                }
            }

            // Restore any overrides from older launcher builds once. From now on, the
            // launcher leaves Minecraft video, chat and control options untouched.
            GameSettingsService.ApplyClientOptions(AppPaths.GamePath, lowGraphics: false, hideChat: false);
            Log("Minecraft video, chat and control settings are managed inside the game.");

            SetBusy(true, "Starting Minecraft...");
            var startedAt = DateTime.Now;
            var gameProcess = await _minecraft.LaunchAsync(
                _settings.InstalledVersionId,
                _settings.RamMb,
                _settings.CpuThreads,
                _session);

            gameProcess.EnableRaisingEvents = true;
            gameProcess.Exited += (_, _) =>
                Dispatcher.Invoke(() => OnGameExited(startedAt));

            SetStatus("Minecraft started");
            Log($"Started {_settings.InstalledVersionId} as {_session.Username}.");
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

    private void OnGameExited(DateTime startedAt)
    {
        try
        {
            var crashFolder = Path.Combine(AppPaths.GamePath, "crash-reports");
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
                    $"Minecraft closed after writing a crash report.\n\n{latest.FullName}\n\nThe report may identify a mod, Java, graphics driver, or game issue.",
                    "Minecraft crash report",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
            else
            {
                var latestLog = Path.Combine(AppPaths.GamePath, "logs", "latest.log");
                Log(File.Exists(latestLog)
                    ? $"Minecraft closed. Latest log: {latestLog}"
                    : "Minecraft process closed.");
            }
        }
        catch (Exception ex)
        {
            Log($"Could not inspect game exit: {ex.Message}");
        }
    }

    private void BackupWorlds_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var archive = BackupService.BackupWorlds(AppPaths.GamePath);
            Log($"World backup created: {archive}");
            MessageBox.Show(
                $"World backup created:\n{archive}",
                "Backup complete",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            ShowError("Could not back up worlds", ex);
        }
    }

    private void OpenMods_Click(object sender, RoutedEventArgs e) => OpenFolder(MinecraftService.GetModsDirectory());

    private void OpenGameFolder_Click(object sender, RoutedEventArgs e) => OpenFolder(AppPaths.GamePath);

    private void SaveCurrentProfile()
    {
        var version = VersionBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(version))
            throw new ArgumentException("Choose a Minecraft version.");

        var loader = GetSelectedLoader();
        var profileChanged =
            !string.Equals(_settings.MinecraftVersion, version, StringComparison.OrdinalIgnoreCase) ||
            !string.Equals(_settings.Loader, loader, StringComparison.OrdinalIgnoreCase);

        if (profileChanged)
        {
            _settings.InstalledVersionId = null;
            _settings.InstalledLoader = null;
        }

        _settings.MinecraftVersion = version;
        _settings.Loader = loader;
        _settingsStore.Save(_settings);
    }

    private string GetSelectedLoader() =>
        (LoaderBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Fabric";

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
        InstallVisualToolsButton.IsEnabled = !busy;
        SettingsButton.IsEnabled = !busy;
        SignInButton.IsEnabled = !busy;
        VersionBox.IsEnabled = !busy;
        LoaderBox.IsEnabled = !busy;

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
        MessageBox.Show(exception.Message, title, MessageBoxButton.OK, MessageBoxImage.Error);
    }
}
