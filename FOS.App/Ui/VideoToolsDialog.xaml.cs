using System.Diagnostics;
using System.Windows;
using FOS.Core;

namespace FOS.App;

public partial class VideoToolsDialog : Window
{
    public VideoToolsDialog()
    {
        InitializeComponent();
    }

    private void OnLaterClick(object sender, RoutedEventArgs e) => Close();

    private void OnManualClick(object sender, RoutedEventArgs e)
    {
        Process.Start(new ProcessStartInfo(VideoTools.DownloadPage) { UseShellExecute = true });
    }

    private async void OnInstallClick(object sender, RoutedEventArgs e)
    {
        InstallButton.IsEnabled = false;
        LaterButton.IsEnabled = false;
        StatusText.Visibility = Visibility.Visible;
        StatusText.Text = "Installing video tools. This can take a minute or two.";

        var (ok, message) = await VideoTools.InstallAsync();

        StatusText.Text = message;
        LaterButton.IsEnabled = true;

        if (ok)
        {
            InstallButton.Content = "Done";
            InstallButton.IsEnabled = true;
            InstallButton.Click -= OnInstallClick;
            InstallButton.Click += (_, _) => Close();
            LaterButton.Visibility = Visibility.Collapsed;
        }
        else
        {
            InstallButton.IsEnabled = true;
            InstallButton.Content = "Try again";
            ManualButton.Visibility = Visibility.Visible;
            LaterButton.Content = "Close";
        }
    }
}
