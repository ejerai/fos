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

public sealed class FosSettings
{
    public const string DefaultWatermark = "For registration purposes only";

    public int TargetPercent { get; set; } = CompressPresets.Balanced;
    public bool UseSizeLimit { get; set; }
    public int MaxSizeKb { get; set; } = SizePresets.Medium;
    public string WatermarkText { get; set; } = DefaultWatermark;
    public bool FirstRunDone { get; set; }
}