using System.IO.Compression;

namespace FOS.Core.Actions;

public sealed class CompressCsvAction : IFileAction
{
    private readonly Func<CompressGoal> _goal;

    public CompressCsvAction(Func<CompressGoal> goal)
    {
        _goal = goal;
    }

    public string Label => "Compress";

    public bool CanHandle(IReadOnlyList<string> paths) =>
        paths.Count > 0 && paths.All(p => Path.GetExtension(p).Equals(".csv", StringComparison.OrdinalIgnoreCase));

    // the CSV is packed into a .zip, which Windows opens without extra software
    public async Task<ActionResult> RunAsync(IReadOnlyList<string> paths)
    {
        var goal = _goal();
        var outcomes = new List<CompressOutcome>();

        foreach (var path in paths)
        {
            try
            {
                outcomes.Add(await Task.Run(() => CompressOne(path, goal)));
            }
            catch (Exception ex)
            {
                return new ActionResult(false, "Failed: " + ex.Message);
            }
        }

        return CompressSummary.Build(outcomes, goal, "CSV files");
    }

    private static CompressOutcome CompressOne(string path, CompressGoal goal)
    {
        long before = new FileInfo(path).Length;
        long goalBytes = goal.GoalBytes(before);
        var fileName = Path.GetFileName(path);

        if (goal.AlreadyMet(before))
            return new CompressOutcome(false, true, before, before, fileName, goalBytes);

        var dir = Path.GetDirectoryName(path) ?? "";
        var outPath = FileNaming.UniquePath(Path.Combine(dir, Path.GetFileNameWithoutExtension(path) + "-compressed.zip"));

        try
        {
            using (var zip = ZipFile.Open(outPath, ZipArchiveMode.Create))
            {
                zip.CreateEntryFromFile(path, fileName, CompressionLevel.SmallestSize);
            }

            long after = new FileInfo(outPath).Length;

            if (!goal.Accepts(before, after))
            {
                File.Delete(outPath);
                return new CompressOutcome(false, false, before, before, fileName, goalBytes);
            }

            return new CompressOutcome(true, false, before, after, Path.GetFileName(outPath), goalBytes);
        }
        catch
        {
            if (File.Exists(outPath)) File.Delete(outPath);
            throw;
        }
    }
}
