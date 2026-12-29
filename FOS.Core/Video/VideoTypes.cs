namespace FOS.Core;

public enum VideoStatus { Saved, Within, NotSmaller }

public sealed record VideoResult(VideoStatus Status, long Before, long After, string Name, long GoalBytes);

public sealed record VideoInfo(double Seconds, int Width, int Height, double Fps, bool HasAudio);

// progress of the video being converted, 0 to 100
public static class VideoProgress
{
    public static event Action<int>? Changed;

    public static void Report(int percent) => Changed?.Invoke(Math.Clamp(percent, 0, 100));
}

public static class VideoSummary
{
    public static ActionResult Build(IReadOnlyList<VideoResult> results, CompressGoal goal)
    {
        var saved = results.Where(r => r.Status == VideoStatus.Saved).ToList();

        if (saved.Count == 0)
        {
            string message;

            if (results.All(r => r.Status == VideoStatus.Within))
                message = results.Count == 1 ? $"Already under {goal.LimitText}" : $"All videos are already under {goal.LimitText}";
            else
                message = results.Count == 1 ? "Already small enough, nothing saved" : "All videos are already small enough, nothing saved";

            return new ActionResult(false, message);
        }

        long before = saved.Sum(r => r.Before);
        long after = saved.Sum(r => r.After);
        int percent = (int)Math.Round(100.0 * (before - after) / before);
        string sizes = $"{FileNaming.FormatSize(before)} → {FileNaming.FormatSize(after)}, saved {percent}%";

        if (goal.Mode == GoalMode.Percent)
        {
            if (percent < goal.Value - 3) sizes += $", target {goal.Value}% not reached";
        }
        else
        {
            int over = saved.Count(r => r.After > r.GoalBytes);
            if (over > 0)
                sizes += saved.Count == 1 ? $", limit {goal.LimitText} not reached" : $", {over} still above {goal.LimitText}";
        }

        if (results.Count == 1)
            return new ActionResult(true, $"{saved[0].Name} ({sizes})");

        int skipped = results.Count - saved.Count;
        string tail = skipped > 0 ? $", {skipped} skipped" : "";
        return new ActionResult(true, $"{saved.Count} videos compressed ({sizes}){tail}");
    }
}
