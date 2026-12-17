namespace FOS.Core.Actions;

public sealed class CompressOfficeAction : IFileAction
{
    private static readonly HashSet<string> Extensions =
        new(StringComparer.OrdinalIgnoreCase) { ".docx", ".xlsx", ".pptx" };

    private readonly Func<CompressGoal> _goal;

    public CompressOfficeAction(Func<CompressGoal> goal)
    {
        _goal = goal;
    }

    public string Label => "Compress";

    public bool CanHandle(IReadOnlyList<string> paths) =>
        paths.Count > 0 && paths.All(p => Extensions.Contains(Path.GetExtension(p)));

    public async Task<ActionResult> RunAsync(IReadOnlyList<string> paths)
    {
        var goal = _goal();
        var outcomes = new List<CompressOutcome>();
        int noImages = 0;

        foreach (var path in paths)
        {
            try
            {
                var (outcome, hasImages) = await Task.Run(() => CompressOne(path, goal));
                outcomes.Add(outcome);
                if (!hasImages) noImages++;
            }
            catch (Exception ex)
            {
                return new ActionResult(false, "Failed: " + ex.Message);
            }
        }

        if (noImages == paths.Count)
        {
            return new ActionResult(false, paths.Count == 1
                ? "No images to shrink in this file"
                : "No images to shrink in these files");
        }

        return CompressSummary.Build(outcomes, goal, "documents");
    }

    private static (CompressOutcome, bool HasImages) CompressOne(string path, CompressGoal goal)
    {
        long before = new FileInfo(path).Length;
        long goalBytes = goal.GoalBytes(before);
        var fileName = Path.GetFileName(path);

        if (goal.AlreadyMet(before))
            return (new CompressOutcome(false, true, before, before, fileName, goalBytes), true);

        if (OfficeCompressor.CountMedia(path) == 0)
            return (new CompressOutcome(false, false, before, before, fileName, goalBytes), false);

        var trials = new Dictionary<int, string>();

        long SizeAt(int level)
        {
            var temp = Path.GetTempFileName();
            trials[level] = temp;
            OfficeCompressor.Compress(path, temp, (bytes, ext) =>
                ImageRecompressor.Recompress(bytes, ext, CompressLevels.All[level], true));
            return new FileInfo(temp).Length;
        }

        try
        {
            int best = TargetSearch.FindLevel(CompressLevels.All.Count, goalBytes, SizeAt);
            if (!trials.ContainsKey(best)) SizeAt(best);

            var chosen = trials[best];
            long after = new FileInfo(chosen).Length;

            if (!goal.Accepts(before, after))
                return (new CompressOutcome(false, false, before, before, fileName, goalBytes), true);

            var dir = Path.GetDirectoryName(path) ?? "";
            var name = Path.GetFileNameWithoutExtension(path) + "-compressed" + Path.GetExtension(path);
            var outPath = FileNaming.UniquePath(Path.Combine(dir, name));

            File.Move(chosen, outPath, true);
            trials.Remove(best);

            return (new CompressOutcome(true, false, before, after, Path.GetFileName(outPath), goalBytes), true);
        }
        finally
        {
            foreach (var temp in trials.Values)
            {
                if (File.Exists(temp)) File.Delete(temp);
            }
        }
    }
}