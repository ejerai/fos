namespace FOS.Core.Actions;

public sealed class CompressPdfAction : IFileAction
{
    private readonly Func<CompressGoal> _goal;

    public CompressPdfAction(Func<CompressGoal> goal)
    {
        _goal = goal;
    }

    public string Label => "Compress";

    public bool CanHandle(IReadOnlyList<string> paths) =>
        paths.Count > 0 && paths.All(p => string.Equals(Path.GetExtension(p), ".pdf", StringComparison.OrdinalIgnoreCase));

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
            return new ActionResult(false, "No JPEG images to shrink in this PDF");

        return CompressSummary.Build(outcomes, goal, "PDFs");
    }

    private static (CompressOutcome, bool HasImages) CompressOne(string path, CompressGoal goal)
    {
        long before = new FileInfo(path).Length;
        long goalBytes = goal.GoalBytes(before);
        var fileName = Path.GetFileName(path);

        if (goal.AlreadyMet(before))
            return (new CompressOutcome(false, true, before, before, fileName, goalBytes), true);

        var dir = Path.GetDirectoryName(path) ?? "";
        var name = Path.GetFileNameWithoutExtension(path) + "-compressed.pdf";
        var outPath = FileNaming.UniquePath(Path.Combine(dir, name));

        try
        {
            var result = PdfImageCompressor.Compress(path, outPath, goal);
            if (!result.HasImages)
                return (new CompressOutcome(false, false, before, before, fileName, goalBytes), false);

            if (!goal.Accepts(result.Before, result.After))
            {
                File.Delete(outPath);
                return (new CompressOutcome(false, false, before, before, fileName, goalBytes), true);
            }

            return (new CompressOutcome(true, false, result.Before, result.After,
                Path.GetFileName(outPath), goalBytes), true);
        }
        catch
        {
            if (File.Exists(outPath)) File.Delete(outPath);
            throw;
        }
    }
}