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
        int nothingToDo = 0;

        foreach (var path in paths)
        {
            try
            {
                var (outcome, worked) = await Task.Run(() => CompressOne(path, goal));
                outcomes.Add(outcome);
                if (!worked) nothingToDo++;
            }
            catch (Exception ex)
            {
                return new ActionResult(false, "Failed: " + ex.Message);
            }
        }

        if (nothingToDo == paths.Count)
        {
            bool allWorkbooks = paths.All(p => Path.GetExtension(p).Equals(".xlsx", StringComparison.OrdinalIgnoreCase));

            if (allWorkbooks)
                return new ActionResult(false, "This workbook is already compact. Use To CSV for a smaller file");

            return new ActionResult(false, paths.Count == 1
                ? "No images to shrink in this file"
                : "No images to shrink in these files");
        }

        return CompressSummary.Build(outcomes, goal, "documents");
    }

    private static (CompressOutcome, bool Worked) CompressOne(string path, CompressGoal goal)
    {
        long before = new FileInfo(path).Length;
        long goalBytes = goal.GoalBytes(before);
        var fileName = Path.GetFileName(path);
        bool workbook = Path.GetExtension(path).Equals(".xlsx", StringComparison.OrdinalIgnoreCase);

        if (goal.AlreadyMet(before))
            return (new CompressOutcome(false, true, before, before, fileName, goalBytes), true);

        int media = OfficeCompressor.CountMedia(path);

        // without images only a workbook still has something to trim
        if (media == 0 && !workbook)
            return (new CompressOutcome(false, false, before, before, fileName, goalBytes), false);

        var trials = new Dictionary<int, string>();

        long SizeAt(int level)
        {
            var temp = Path.GetTempFileName();
            trials[level] = temp;
            OfficeCompressor.Compress(path, temp, (bytes, ext) =>
                ImageRecompressor.Recompress(bytes, ext, CompressLevels.All[level], true), workbook);
            return new FileInfo(temp).Length;
        }

        try
        {
            int best;
            if (media == 0)
            {
                SizeAt(0);
                best = 0;
            }
            else
            {
                best = TargetSearch.FindLevel(CompressLevels.All.Count, goalBytes, SizeAt);
                if (!trials.ContainsKey(best)) SizeAt(best);
            }

            var chosen = trials[best];
            long after = new FileInfo(chosen).Length;

            if (!goal.Accepts(before, after))
                return (new CompressOutcome(false, false, before, before, fileName, goalBytes), media > 0);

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
