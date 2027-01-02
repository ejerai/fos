using System.Windows;
using FOS.Core;
using Microsoft.Win32;

namespace FOS.App;

// swaps the color dictionary, every window uses DynamicResource so it updates at once
public static class ThemeManager
{
    private static ResourceDictionary? _current;

    public static bool IsDark { get; private set; } = true;

    public static void Apply(string mode)
    {
        bool dark = mode == ThemeModes.Dark || (mode == ThemeModes.System && SystemIsDark());

        var dictionary = new ResourceDictionary
        {
            Source = new Uri($"pack://application:,,,/Theme/{(dark ? "Dark" : "Light")}.xaml", UriKind.Absolute)
        };

        var merged = System.Windows.Application.Current.Resources.MergedDictionaries;
        if (_current != null) merged.Remove(_current);
        merged.Insert(0, dictionary);

        _current = dictionary;
        IsDark = dark;
    }

    private static bool SystemIsDark()
    {
        using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
        return key?.GetValue("AppsUseLightTheme") is int value && value == 0;
    }
}
