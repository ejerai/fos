using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using FOS.Core;

namespace FOS.App;

public partial class SettingsWindow : Window
{
    private static readonly SolidColorBrush Normal = MakeBrush(0x2C, 0x2C, 0x34);
    private static readonly SolidColorBrush Selected = MakeBrush(0x4A, 0x3A, 0xB8);

    private readonly SettingsStore _store;
    private bool _useSizeLimit;
    private bool _loading = true;

    public SettingsWindow(SettingsStore store, bool firstRun)
    {
        InitializeComponent();
        _store = store;

        TargetSlider.Minimum = SettingsStore.MinTarget;
        TargetSlider.Maximum = SettingsStore.MaxTarget;

        LightButton.Tag = CompressPresets.Light;
        BalancedButton.Tag = CompressPresets.Balanced;
        StrongButton.Tag = CompressPresets.Strong;
        LightButton.Content = $"Light {CompressPresets.Light}%";
        BalancedButton.Content = $"Balanced {CompressPresets.Balanced}%";
        StrongButton.Content = $"Strong {CompressPresets.Strong}%";

        SmallButton.Tag = SizePresets.Small;
        MediumButton.Tag = SizePresets.Medium;
        LargeButton.Tag = SizePresets.Large;
        SmallButton.Content = "200 KB";
        MediumButton.Content = "500 KB";
        LargeButton.Content = "1 MB";

        if (firstRun)
        {
            TitleText.Text = "Welcome to FOS";
            SubtitleText.Text = "Hold Alt and click a file in Explorer to open the menu. First, choose how to shrink files.";
        }

        _useSizeLimit = store.Current.UseSizeLimit;
        TargetSlider.Value = store.Current.TargetPercent;
        SizeBox.Text = store.Current.MaxSizeKb.ToString();
        WatermarkBox.Text = store.WatermarkText;
        StartupBox.IsChecked = StartupRegistration.IsEnabled;

        _loading = false;
        Refresh();
    }

    private static SolidColorBrush MakeBrush(byte r, byte g, byte b) =>
        new(System.Windows.Media.Color.FromRgb(r, g, b));

    private static void Mark(System.Windows.Controls.Button button, bool on) =>
        button.Background = on ? Selected : Normal;

    // -1 when the text is not a valid number
    private int ReadLimit() =>
        int.TryParse(SizeBox.Text.Trim(), out var kb)
            ? Math.Clamp(kb, SettingsStore.MinLimitKb, SettingsStore.MaxLimitKb)
            : -1;

    private void Refresh()
    {
        PercentPanel.Visibility = _useSizeLimit ? Visibility.Collapsed : Visibility.Visible;
        SizePanel.Visibility = _useSizeLimit ? Visibility.Visible : Visibility.Collapsed;
        Mark(PercentModeButton, !_useSizeLimit);
        Mark(SizeModeButton, _useSizeLimit);

        int target = (int)TargetSlider.Value;
        TargetText.Text = $"Savings target: {target}%";
        DetailText.Text = $"FOS picks the image quality and size itself so files shrink by about {target}%.";
        Mark(LightButton, target == CompressPresets.Light);
        Mark(BalancedButton, target == CompressPresets.Balanced);
        Mark(StrongButton, target == CompressPresets.Strong);

        int limit = ReadLimit();
        Mark(SmallButton, limit == SizePresets.Small);
        Mark(MediumButton, limit == SizePresets.Medium);
        Mark(LargeButton, limit == SizePresets.Large);
        SizeDetailText.Text = limit < 0
            ? $"Enter a number from {SettingsStore.MinLimitKb} to {SettingsStore.MaxLimitKb} KB."
            : $"FOS shrinks each file to {FileNaming.FormatSize(limit * 1024L)} or less when it can.";
    }

    private void OnModeClick(object sender, RoutedEventArgs e)
    {
        _useSizeLimit = ReferenceEquals(sender, SizeModeButton);
        Refresh();
    }

    private void OnPresetClick(object sender, RoutedEventArgs e)
    {
        if (sender is System.Windows.Controls.Button { Tag: int value })
            TargetSlider.Value = value;
    }

    private void OnSizePresetClick(object sender, RoutedEventArgs e)
    {
        if (sender is System.Windows.Controls.Button { Tag: int value })
            SizeBox.Text = value.ToString();
    }

    private void OnTargetChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading) return;
        Refresh();
    }

    private void OnSizeTextChanged(object sender, TextChangedEventArgs e)
    {
        if (_loading) return;
        Refresh();
    }

    private void OnSaveClick(object sender, RoutedEventArgs e)
    {
        int limit = ReadLimit();

        _store.Update(s =>
        {
            s.UseSizeLimit = _useSizeLimit;
            s.TargetPercent = (int)TargetSlider.Value;
            if (limit > 0) s.MaxSizeKb = limit;
            s.WatermarkText = WatermarkBox.Text;
        });

        StartupRegistration.Set(StartupBox.IsChecked == true);
        
        Close();
    }
}