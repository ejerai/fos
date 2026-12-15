namespace FOS.Core;

internal sealed record CompressOutcome(
    bool Saved, bool Within, long Before, long After, string Name, long GoalBytes);

internal static class CompressSummary
{
    public static ActionResult Build(IReadOnlyList<CompressOutcome> outcomes, CompressGoal goal, string noun)
    {
        var saved = outcomes.Where(o => o.Saved).ToList();
        int total = outcomes.Count;

        if (saved.Count == 0)
        {
            if (outcomes.All(o => o.Within))
            {
                return new ActionResult(false, total == 1
                    ? $"Already under {goal.LimitText}"
                    : $"All {noun} are already under {goal.LimitText}");
            }

            return new ActionResult(false, total == 1
                ? "Already small enough, nothing saved"
                : $"All {noun} are already small enough, nothing saved");
        }

        int over = goal.Mode == GoalMode.MaxSize ? saved.Count(o => o.After > o.GoalBytes) : 0;
        string sizes = CompressReport.Sizes(
            saved.Sum(o => o.Before), saved.Sum(o => o.After), goal, over, saved.Count);

        if (total == 1)
            return new ActionResult(true, $"{saved[0].Name} ({sizes})");

        int skipped = total - saved.Count;
        string tail = skipped > 0 ? $", {skipped} skipped" : "";
        return new ActionResult(true, $"{saved.Count} {noun} compressed ({sizes}){tail}");
    }
}