using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using FOS.Core;

namespace FOS.App;

public partial class SettingsWindow : Window
{
    private readonly SettingsStore _store;
    private bool _ready;
    private bool _useSizeLimit;

    public SettingsWindow(SettingsStore store, bool firstRun)
    {
        InitializeComponent();
        _store = store;

        var version = Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "1.0.0";
        VersionText.Text = "Version " + version;
        AboutVersion.Text = "FOS " + version;

        if (firstRun)
        {
            GeneralTitle.Text = "Welcome to FOS";
            GeneralSubtitle.Text = "A few choices to get you started. You can change them at any time.";
        }

        LightChip.Content = $"Light {CompressPresets.Light}%";
        BalancedChip.Content = $"Balanced {CompressPresets.Balanced}%";
        StrongChip.Content = $"Strong {CompressPresets.Strong}%";

        BuildPreview(PreviewBalls, RadialStyles.Balls);
        BuildPreview(PreviewOutline, RadialStyles.Outline);
        BuildPreview(PreviewGlass, RadialStyles.Glass);

        LoadValues();
        _ready = true;

        RefreshCompression();
        RefreshVideo();

        Closed += (_, _) => SaveWatermark();
    }

    // three sample balls in the chosen style
    private static void BuildPreview(Canvas canvas, string style)
    {
        string[] labels = { "Compress", "To PDF", "Watermark" };

        for (int i = 0; i < labels.Length; i++)
        {
            var visual = RadialVisuals.Create(style, labels[i], RadialVisuals.AccentFor(labels[i]), 54);
            Canvas.SetLeft(visual.Root, 4 + i * 60);
            Canvas.SetTop(visual.Root, 14);
            canvas.Children.Add(visual.Root);
            RadialVisuals.FitText(visual.Text, 38, 34);
        }
    }

    private void LoadValues()
    {
        var s = _store.Current;

        ThemeSystem.IsChecked = s.Theme == ThemeModes.System;
        ThemeLight.IsChecked = s.Theme == ThemeModes.Light;
        ThemeDark.IsChecked = s.Theme == ThemeModes.Dark;

        StartupBox.IsChecked = StartupRegistration.IsEnabled;

        _useSizeLimit = s.UseSizeLimit;
        TargetSlider.Value = s.TargetPercent;
        SizeBox.Text = s.MaxSizeKb.ToString();
        WatermarkBox.Text = s.WatermarkText;

        StyleBalls.IsChecked = s.RadialStyle == RadialStyles.Balls;
        StyleOutline.IsChecked = s.RadialStyle == RadialStyles.Outline;
        StyleGlass.IsChecked = s.RadialStyle == RadialStyles.Glass;
    }

    // ---------------------------------------------------------------- navigation
    private void OnNavChecked(object sender, RoutedEventArgs e)
    {
        if (!_ready) return;

        PageGeneral.Visibility = Show(sender == NavGeneral);
        PageCompression.Visibility = Show(sender == NavCompression);
        PageMenu.Visibility = Show(sender == NavMenu);
        PageVideo.Visibility = Show(sender == NavVideo);
        PageAbout.Visibility = Show(sender == NavAbout);

        if (sender == NavVideo) RefreshVideo();
    }

    private static Visibility Show(bool on) => on ? Visibility.Visible : Visibility.Collapsed;

    // ------------------------------------------------------------------- general
    private void OnThemeClick(object sender, RoutedEventArgs e)
    {
        var mode = (string)((System.Windows.Controls.RadioButton)sender).Tag;

        _store.Update(s => s.Theme = mode);
        ThemeManager.Apply(mode);
    }

    private void OnStartupClick(object sender, RoutedEventArgs e)
    {
        StartupRegistration.Set(StartupBox.IsChecked == true);
    }

    // --------------------------------------------------------------- compression
    // -1 when the text is not a valid number
    private int ReadLimit() =>
        int.TryParse(SizeBox.Text.Trim(), out var kb)
            ? Math.Clamp(kb, SettingsStore.MinLimitKb, SettingsStore.MaxLimitKb)
            : -1;

    private void RefreshCompression()
    {
        PercentPanel.Visibility = Show(!_useSizeLimit);
        SizePanel.Visibility = Show(_useSizeLimit);
        ModePercent.IsChecked = !_useSizeLimit;
        ModeSize.IsChecked = _useSizeLimit;

        int target = (int)TargetSlider.Value;
        TargetText.Text = $"Savings target: {target}%";
        DetailText.Text = $"FOS picks the quality and size itself so files shrink by about {target}%.";
        LightChip.IsChecked = target == CompressPresets.Light;
        BalancedChip.IsChecked = target == CompressPresets.Balanced;
        StrongChip.IsChecked = target == CompressPresets.Strong;

        int limit = ReadLimit();
        SmallChip.IsChecked = limit == SizePresets.Small;
        MediumChip.IsChecked = limit == SizePresets.Medium;
        LargeChip.IsChecked = limit == SizePresets.Large;
        SizeDetailText.Text = limit < 0
            ? $"Enter a number from {SettingsStore.MinLimitKb} to {SettingsStore.MaxLimitKb} KB."
            : $"FOS shrinks each file to {FileNaming.FormatSize(limit * 1024L)} or less when it can.";
    }

    private void OnModeClick(object sender, RoutedEventArgs e)
    {
        _useSizeLimit = sender == ModeSize;
        _store.Update(s => s.UseSizeLimit = _useSizeLimit);
        RefreshCompression();
    }

    private void OnPercentChip(object sender, RoutedEventArgs e)
    {
        TargetSlider.Value = int.Parse((string)((System.Windows.Controls.RadioButton)sender).Tag);
    }

    private void OnSizeChip(object sender, RoutedEventArgs e)
    {
        SizeBox.Text = (string)((System.Windows.Controls.RadioButton)sender).Tag;
    }

    private void OnTargetChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (!_ready) return;

        _store.Update(s => s.TargetPercent = (int)TargetSlider.Value);
        RefreshCompression();
    }

    private void OnSizeTextChanged(object sender, TextChangedEventArgs e)
    {
        if (!_ready) return;

        int limit = ReadLimit();
        if (limit > 0) _store.Update(s => s.MaxSizeKb = limit);
        RefreshCompression();
    }

    private void OnWatermarkLostFocus(object sender, RoutedEventArgs e) => SaveWatermark();

    private void SaveWatermark()
    {
        _store.Update(s => s.WatermarkText = WatermarkBox.Text);
    }

    // ---------------------------------------------------------------- radial menu
    private void OnStyleClick(object sender, RoutedEventArgs e)
    {
        var style = (string)((System.Windows.Controls.RadioButton)sender).Tag;
        _store.Update(s => s.RadialStyle = style);
    }

    // --------------------------------------------------------------- video tools
    private void RefreshVideo()
    {
        var path = ToolLocator.FindFfmpeg();
        bool installed = path != null;

        VideoDot.Fill = (System.Windows.Media.Brush)FindResource(installed ? "Brush.Success" : "Brush.Warning");
        VideoStatusText.Text = installed ? "Video tools are installed" : "Video tools are not installed";
        VideoPathText.Text = installed ? path : "Without them, MKV to MP4 is unavailable and video compression uses the basic Windows encoder.";
        VideoInstallButton.Visibility = Show(!installed);
        VideoDownloadButton.Visibility = Show(!installed);
    }

    private async void OnInstallClick(object sender, RoutedEventArgs e)
    {
        VideoInstallButton.IsEnabled = false;
        VideoMessage.Text = "Installing video tools. This can take a minute or two.";

        var (_, message) = await VideoTools.InstallAsync();

        VideoMessage.Text = message;
        VideoInstallButton.IsEnabled = true;
        RefreshVideo();
    }

    private void OnDownloadPageClick(object sender, RoutedEventArgs e) => Open(VideoTools.DownloadPage);

    // --------------------------------------------------------------------- about
    private void OnGitHubClick(object sender, RoutedEventArgs e) => Open("https://github.com/ejerai/fos");

    private void OnNoticesClick(object sender, RoutedEventArgs e)
    {
        var local = Path.Combine(AppContext.BaseDirectory, "THIRD-PARTY-NOTICES.md");
        Open(File.Exists(local) ? local : "https://github.com/ejerai/fos/blob/main/THIRD-PARTY-NOTICES.md");
    }

    private static void Open(string target)
    {
        try
        {
            Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });
        }
        catch { /* nothing opens it, ignore */ }
    }
}
