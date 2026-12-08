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
    public void New_store_starts_as_first_run_with_the_balanced_target()
    {
        var store = new SettingsStore(_path);

        Assert.True(store.IsFirstRun);
        Assert.Equal(CompressPresets.Balanced, store.TargetPercent);
    }

    [Fact]
    public void Saved_values_survive_a_reload()
    {
        new SettingsStore(_path).Update(s =>
        {
            s.TargetPercent = 75;
            s.FirstRunDone = true;
        });

        var reloaded = new SettingsStore(_path);

        Assert.Equal(75, reloaded.TargetPercent);
        Assert.False(reloaded.IsFirstRun);
    }

    [Theory]
    [InlineData(1, 10)]
    [InlineData(200, 90)]
    [InlineData(-5, 10)]
    public void Target_is_clamped_to_the_allowed_range(int input, int expected)
    {
        var store = new SettingsStore(_path);
        store.Update(s => s.TargetPercent = input);

        Assert.Equal(expected, store.TargetPercent);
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
    public void Old_settings_format_is_ignored_but_first_run_flag_is_kept()
    {
        File.WriteAllText(_path, "{ \"Strength\": 70, \"FirstRunDone\": true }");

        var store = new SettingsStore(_path);

        Assert.False(store.IsFirstRun);
        Assert.Equal(CompressPresets.Balanced, store.TargetPercent);
    }
}