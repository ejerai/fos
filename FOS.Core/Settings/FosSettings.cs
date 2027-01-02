namespace FOS.Core;

public static class CompressPresets
{
    public const int Light = 25;
    public const int Balanced = 50;
    public const int Strong = 75;
}

public static class SizePresets
{
    public const int Small = 200;
    public const int Medium = 500;
    public const int Large = 1024;
}

public static class ThemeModes
{
    public const string System = "system";
    public const string Light = "light";
    public const string Dark = "dark";

    public static readonly string[] All = { System, Light, Dark };
}

public static class RadialStyles
{
    public const string Balls = "balls";
    public const string Outline = "outline";
    public const string Glass = "glass";

    public static readonly string[] All = { Balls, Outline, Glass };
}

public sealed class FosSettings
{
    public const string DefaultWatermark = "For registration purposes only";

    // lets a later version migrate old settings files
    public int Version { get; set; } = 1;

    public int TargetPercent { get; set; } = CompressPresets.Balanced;
    public bool UseSizeLimit { get; set; }
    public int MaxSizeKb { get; set; } = SizePresets.Medium;
    public string WatermarkText { get; set; } = DefaultWatermark;
    public string Theme { get; set; } = ThemeModes.System;
    public string RadialStyle { get; set; } = RadialStyles.Balls;
    public bool VideoPromptShown { get; set; }
    public bool FirstRunDone { get; set; }
}
