namespace FOS.Core;

internal static class CompressReport
{
    public static string Sizes(long before, long after, CompressGoal goal, int overLimit = 0, int files = 1)
    {
        int percent = (int)Math.Round(100.0 * (before - after) / before);
        string text = $"{FileNaming.FormatSize(before)} → {FileNaming.FormatSize(after)}, saved {percent}%";

        if (goal.Mode == GoalMode.Percent)
            return percent < goal.Value - 3 ? text + $", target {goal.Value}% not reached" : text;

        if (overLimit == 0) return text;

        return files == 1
            ? text + $", limit {goal.LimitText} not reached"
            : text + $", {overLimit} still above {goal.LimitText}";
    }
}