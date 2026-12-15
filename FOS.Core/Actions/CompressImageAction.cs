namespace FOS.Core.Actions;

public sealed class CompressImageAction : IFileAction
{
    private static readonly HashSet<string> Extensions =
        new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png", ".webp" };

    private readonly Func<CompressGoal> _goal;

    public CompressImageAction(Func<CompressGoal> goal)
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

        return CompressSummary.Build(outcomes, goal, "images");
    }

    private static CompressOutcome CompressOne(string path, CompressGoal goal)
    {
        var ext = Path.GetExtension(path);
        var fileName = Path.GetFileName(path);
        var original = File.ReadAllBytes(path);
        long goalBytes = goal.GoalBytes(original.Length);

        if (goal.AlreadyMet(original.Length))
            return new CompressOutcome(false, true, original.Length, original.Length, fileName, goalBytes);

        var cache = new Dictionary<int, byte[]?>();
        byte[]? DataAt(int level)
        {
            if (!cache.TryGetValue(level, out var data))
            {
                data = ImageRecompressor.Recompress(original, ext, CompressLevels.All[level], false);
                cache[level] = data;
            }
            return data;
        }

        int best = TargetSearch.FindLevel(CompressLevels.All.Count, goalBytes,
            level => DataAt(level)?.Length ?? original.Length);

        var result = DataAt(best);
        if (result == null || !goal.Accepts(original.Length, result.Length))
            return new CompressOutcome(false, false, original.Length, original.Length, fileName, goalBytes);

        var dir = Path.GetDirectoryName(path) ?? "";
        var name = Path.GetFileNameWithoutExtension(path) + "-compressed" + ext;
        var outPath = FileNaming.UniquePath(Path.Combine(dir, name));
        File.WriteAllBytes(outPath, result);

        return new CompressOutcome(true, false, original.Length, result.Length, Path.GetFileName(outPath), goalBytes);
    }
}