namespace FOS.Core.Actions;

public sealed class CompressPdfAction : IFileAction
{
    private const double MinSavingRatio = 0.05;

    private readonly Func<int> _targetPercent;

    public CompressPdfAction(Func<int> targetPercent)
    {
        _targetPercent = targetPercent;
    }

    public string Label => "Compress";

    public bool CanHandle(IReadOnlyList<string> paths) =>
        paths.Count > 0 && paths.All(p => string.Equals(Path.GetExtension(p), ".pdf", StringComparison.OrdinalIgnoreCase));

    private sealed record Outcome(long Before, long After, string Name);

    public async Task<ActionResult> RunAsync(IReadOnlyList<string> paths)
    {
        int target = _targetPercent();
        var saved = new List<Outcome>();
        int noImages = 0;

        foreach (var path in paths)
        {
            try
            {
                var (outcome, hasImages) = await Task.Run(() => CompressOne(path, target));
                if (outcome != null) saved.Add(outcome);
                if (!hasImages) noImages++;
            }
            catch (Exception ex)
            {
                return new ActionResult(false, "Failed: " + ex.Message);
            }
        }

        if (saved.Count == 0)
        {
            if (noImages == paths.Count)
                return new ActionResult(false, "No JPEG images to shrink in this PDF");

            return new ActionResult(false,
                paths.Count == 1
                    ? "Already small enough, nothing saved"
                    : "All PDFs are already small enough, nothing saved");
        }

        string sizes = CompressReport.Sizes(saved.Sum(o => o.Before), saved.Sum(o => o.After), target);

        return paths.Count == 1
            ? new ActionResult(true, $"{saved[0].Name} ({sizes})")
            : new ActionResult(true, $"{saved.Count} PDFs compressed ({sizes})");
    }

    private static (Outcome?, bool HasImages) CompressOne(string path, int target)
    {
        var dir = Path.GetDirectoryName(path) ?? "";
        var name = Path.GetFileNameWithoutExtension(path) + "-compressed.pdf";
        var outPath = FileNaming.UniquePath(Path.Combine(dir, name));

        try
        {
            var result = PdfImageCompressor.Compress(path, outPath, target);
            if (!result.HasImages) return (null, false);

            // savings under 5% are discarded
            if (result.After > result.Before * (1 - MinSavingRatio))
            {
                File.Delete(outPath);
                return (null, true);
            }

            return (new Outcome(result.Before, result.After, Path.GetFileName(outPath)), true);
        }
        catch
        {
            if (File.Exists(outPath)) File.Delete(outPath);
            throw;
        }
    }
}