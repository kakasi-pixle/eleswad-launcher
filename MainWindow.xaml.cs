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

    public MainWindow()
    {
        InitializeComponent();
        AppPaths.EnsureCreated();
        InstancePicker.ItemsSource = _instances;
        LoadInstances();
        Log("Eleswad Launcher started.");
        Log("Sign in with a Microsoft account that owns Minecraft: Java Edition to play.");
    }

    private void LoadInstances()
    {
        _instances.Clear();
        foreach (var name in _store.GetInstanceNames())
            _instances.Add(name);

        if (_instances.Count == 0)
        {
            var defaultPath = AppPaths.GetInstancePath("Main");
            Directory.CreateDirectory(defaultPath);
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
            SelectRam(_activeProfile.RamMb);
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

            Directory.CreateDirectory(path);
            _store.Save(new InstanceProfile { Name = name });
            _instances.Add(name);
            InstancePicker.SelectedItem = name;
            Log($"Created instance: {name}");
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
            MessageBox.Show("Sign in with Microsoft first.", "Eleswad Launcher", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        try
        {
            SaveCurrentSettings();
            SetBusy(true, "Starting Minecraft...");
            await _minecraft.LaunchAsync(
                AppPaths.GetInstancePath(_activeProfile.Name),
                _activeProfile.InstalledVersionId ?? string.Empty,
                _activeProfile.RamMb,
                _session);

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

        _activeProfile.MinecraftVersion = VersionBox.Text.Trim();
        _activeProfile.Loader = (LoaderBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Vanilla";
        _activeProfile.RamMb = GetSelectedRam();
        _store.Save(_activeProfile);
    }

    private int GetSelectedRam()
    {
        if (RamBox.SelectedItem is ComboBoxItem item && int.TryParse(item.Tag?.ToString(), out var ram))
            return ram;
        return 2048;
    }

    private void SelectRam(int ramMb)
    {
        foreach (ComboBoxItem item in RamBox.Items)
        {
            if (int.TryParse(item.Tag?.ToString(), out var value) && value == ramMb)
            {
                RamBox.SelectedItem = item;
                return;
            }
        }
        RamBox.SelectedIndex = 1;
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
        Dispatcher.Invoke(() =>
        {
            LogBox.AppendText($"[{DateTime.Now:HH:mm:ss}] {message}{Environment.NewLine}");
            LogBox.ScrollToEnd();
        });
    }

    private void ShowError(string title, Exception exception)
    {
        SetStatus("Error");
        Log($"ERROR: {exception.Message}");
        MessageBox.Show(
            $"{exception.Message}\n\nMore details are available in the activity log.",
            title,
            MessageBoxButton.OK,
            MessageBoxImage.Error);
    }
}
