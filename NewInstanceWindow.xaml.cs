using System.Windows;

namespace EleswadLauncher;

public partial class NewInstanceWindow : Window
{
    public string InstanceName => NameBox.Text;

    public NewInstanceWindow()
    {
        InitializeComponent();
        NameBox.Focus();
        NameBox.SelectAll();
    }

    private void Create_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(NameBox.Text))
        {
            MessageBox.Show("Enter an instance name.", "Eleswad Launcher", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
