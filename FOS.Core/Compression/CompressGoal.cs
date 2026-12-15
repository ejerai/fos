namespace FOS.Core;

public enum GoalMode { Percent, MaxSize }

public sealed record CompressGoal(GoalMode Mode, int Value)
{
    private const double MinSavingRatio = 0.05;

    public static CompressGoal Percent(int percent) => new(GoalMode.Percent, percent);

    public static CompressGoal MaxSize(int kilobytes) => new(GoalMode.MaxSize, kilobytes);

    public string LimitText => FileNaming.FormatSize(Value * 1024L);

    public long GoalBytes(long originalBytes) =>
        Mode == GoalMode.Percent
            ? (long)(originalBytes * (1 - Value / 100.0))
            : Value * 1024L;

    // size mode: a file already under the limit needs nothing
    public bool AlreadyMet(long originalBytes) =>
        Mode == GoalMode.MaxSize && originalBytes <= GoalBytes(originalBytes);

    // keep a result only if it is smaller and meets the goal or saves at least 5%
    public bool Accepts(long originalBytes, long newBytes) =>
        newBytes < originalBytes
        && (newBytes <= GoalBytes(originalBytes) || newBytes <= originalBytes * (1 - MinSavingRatio));
}