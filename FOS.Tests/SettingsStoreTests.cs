using FOS.Core;
using Xunit;

namespace FOS.Tests;

public class SettingsStoreTests : IDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), "fos-settings-" + Guid.NewGuid() + ".json");

    public void Dispose()
    {
        if (File.Exists(_path)) File.Delete(_path);
    }

    [Fact]
    public void New_store_starts_as_first_run_with_balanced_percent_goal()
    {
        var store = new SettingsStore(_path);

        Assert.True(store.IsFirstRun);
        Assert.Equal(CompressPresets.Balanced, store.TargetPercent);
        Assert.Equal(GoalMode.Percent, store.Goal.Mode);
        Assert.Equal(FosSettings.DefaultWatermark, store.WatermarkText);
    }

    [Fact]
    public void Saved_values_survive_a_reload()
    {
        new SettingsStore(_path).Update(s =>
        {
            s.TargetPercent = 75;
            s.UseSizeLimit = true;
            s.MaxSizeKb = 300;
            s.WatermarkText = "Only for the scholarship";
            s.FirstRunDone = true;
        });

        var reloaded = new SettingsStore(_path);

        Assert.Equal(75, reloaded.TargetPercent);
        Assert.Equal(GoalMode.MaxSize, reloaded.Goal.Mode);
        Assert.Equal(300, reloaded.Goal.Value);
        Assert.Equal("Only for the scholarship", reloaded.WatermarkText);
        Assert.False(reloaded.IsFirstRun);
    }

    [Theory]
    [InlineData(1, 10)]
    [InlineData(200, 90)]
    [InlineData(-5, 10)]
    public void Target_percent_is_clamped_to_the_allowed_range(int input, int expected)
    {
        var store = new SettingsStore(_path);
        store.Update(s => s.TargetPercent = input);

        Assert.Equal(expected, store.TargetPercent);
    }

    [Theory]
    [InlineData(1, 20)]
    [InlineData(99999, 20000)]
    [InlineData(500, 500)]
    public void Size_limit_is_clamped_to_the_allowed_range(int input, int expected)
    {
        var store = new SettingsStore(_path);
        store.Update(s =>
        {
            s.UseSizeLimit = true;
            s.MaxSizeKb = input;
        });

        Assert.Equal(expected, store.Goal.Value);
    }

    [Fact]
    public void Empty_watermark_falls_back_to_the_default_and_long_text_is_cut()
    {
        var store = new SettingsStore(_path);

        store.Update(s => s.WatermarkText = "   ");
        Assert.Equal(FosSettings.DefaultWatermark, store.WatermarkText);

        store.Update(s => s.WatermarkText = new string('x', 200));
        Assert.Equal(SettingsStore.MaxWatermarkLength, store.WatermarkText.Length);
    }

    [Fact]
    public void Corrupted_file_falls_back_to_defaults()
    {
        File.WriteAllText(_path, "{ not json");

        var store = new SettingsStore(_path);

        Assert.True(store.IsFirstRun);
        Assert.Equal(CompressPresets.Balanced, store.TargetPercent);
    }

    [Fact]
    public void Older_settings_file_without_new_fields_keeps_its_values()
    {
        File.WriteAllText(_path, "{ \"TargetPercent\": 75, \"FirstRunDone\": true }");

        var store = new SettingsStore(_path);

        Assert.False(store.IsFirstRun);
        Assert.Equal(75, store.TargetPercent);
        Assert.Equal(GoalMode.Percent, store.Goal.Mode);
        Assert.Equal(SizePresets.Medium, store.Current.MaxSizeKb);
    }
}