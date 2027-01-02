using System.Text.Json;

namespace FOS.Core;

public sealed class SettingsStore
{
    public const int MinTarget = 10;
    public const int MaxTarget = 90;
    public const int MinLimitKb = 20;
    public const int MaxLimitKb = 20000;
    public const int MaxWatermarkLength = 60;

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    private readonly string _path;
    private readonly object _lock = new();

    public FosSettings Current { get; private set; }

    public bool IsFirstRun { get; }

    public int TargetPercent => Current.TargetPercent;

    public string WatermarkText => Current.WatermarkText;

    public CompressGoal Goal => Current.UseSizeLimit
        ? CompressGoal.MaxSize(Current.MaxSizeKb)
        : CompressGoal.Percent(Current.TargetPercent);

    public SettingsStore(string? path = null)
    {
        _path = path ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "FOS", "settings.json");
        Current = Load();
        IsFirstRun = !Current.FirstRunDone;
    }

    public void Update(Action<FosSettings> change)
    {
        lock (_lock)
        {
            change(Current);
            Normalize(Current);
            Save();
        }
    }

    private static void Normalize(FosSettings s)
    {
        s.TargetPercent = Math.Clamp(s.TargetPercent, MinTarget, MaxTarget);
        s.MaxSizeKb = Math.Clamp(s.MaxSizeKb, MinLimitKb, MaxLimitKb);

        var text = (s.WatermarkText ?? "").Trim();
        if (text.Length == 0) text = FosSettings.DefaultWatermark;
        s.WatermarkText = text.Length > MaxWatermarkLength ? text[..MaxWatermarkLength] : text;

        // an unknown value from an edited or newer file falls back to the default
        if (!ThemeModes.All.Contains(s.Theme)) s.Theme = ThemeModes.System;
        if (!RadialStyles.All.Contains(s.RadialStyle)) s.RadialStyle = RadialStyles.Balls;
    }

    private FosSettings Load()
    {
        try
        {
            if (File.Exists(_path))
            {
                var loaded = JsonSerializer.Deserialize<FosSettings>(File.ReadAllText(_path));
                if (loaded != null)
                {
                    Normalize(loaded);
                    return loaded;
                }
            }
        }
        catch { /* corrupted file, use defaults */ }

        return new FosSettings();
    }

    private void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            File.WriteAllText(_path, JsonSerializer.Serialize(Current, JsonOptions));
        }
        catch { /* could not save, ignore */ }
    }
}
