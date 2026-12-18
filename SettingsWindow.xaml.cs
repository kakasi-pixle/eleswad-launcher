using System.Text.RegularExpressions;
using System.Windows;

namespace EleswadLauncher;

public partial class SettingsWindow : Window
{
    public string PlayerName => PlayerNameBox.Text.Trim();

    public SettingsWindow(string currentPlayerName)
    {
        InitializeComponent();
        PlayerNameBox.Text = currentPlayerName;
        PlayerNameBox.Focus();
        PlayerNameBox.SelectAll();
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (!Regex.IsMatch(PlayerName, "^[A-Za-z0-9_]{3,16}$"))
        {
            MessageBox.Show(
                "Use 3–16 English letters, numbers, or underscores.",
                "Invalid player name",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
