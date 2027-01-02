using FOS.Core;
using Xunit;

namespace FOS.Tests;

public class SettingsChoicesTests : IDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), "fos-choices-" + Guid.NewGuid() + ".json");

    public void Dispose()
    {
        if (File.Exists(_path)) File.Delete(_path);
    }

    [Fact]
    public void New_settings_follow_windows_and_use_the_ball_style()
    {
        var store = new SettingsStore(_path);

        Assert.Equal(ThemeModes.System, store.Current.Theme);
        Assert.Equal(RadialStyles.Balls, store.Current.RadialStyle);
        Assert.False(store.Current.VideoPromptShown);
        Assert.Equal(1, store.Current.Version);
    }

    [Theory]
    [InlineData("dark")]
    [InlineData("light")]
    [InlineData("system")]
    public void Every_theme_mode_is_kept(string mode)
    {
        var store = new SettingsStore(_path);
        store.Update(s => s.Theme = mode);

        Assert.Equal(mode, new SettingsStore(_path).Current.Theme);
    }

    [Theory]
    [InlineData("balls")]
    [InlineData("outline")]
    [InlineData("glass")]
    public void Every_radial_style_is_kept(string style)
    {
        var store = new SettingsStore(_path);
        store.Update(s => s.RadialStyle = style);

        Assert.Equal(style, new SettingsStore(_path).Current.RadialStyle);
    }

    [Fact]
    public void Unknown_values_fall_back_to_the_defaults()
    {
        File.WriteAllText(_path, "{ \"Theme\": \"neon\", \"RadialStyle\": \"star\" }");

        var store = new SettingsStore(_path);

        Assert.Equal(ThemeModes.System, store.Current.Theme);
        Assert.Equal(RadialStyles.Balls, store.Current.RadialStyle);
    }

    [Fact]
    public void An_older_file_without_the_new_fields_keeps_its_values()
    {
        File.WriteAllText(_path, "{ \"TargetPercent\": 75, \"FirstRunDone\": true }");

        var store = new SettingsStore(_path);

        Assert.Equal(75, store.TargetPercent);
        Assert.False(store.IsFirstRun);
        Assert.Equal(ThemeModes.System, store.Current.Theme);
    }

    [Fact]
    public void The_video_prompt_flag_is_remembered()
    {
        new SettingsStore(_path).Update(s => s.VideoPromptShown = true);

        Assert.True(new SettingsStore(_path).Current.VideoPromptShown);
    }
}
