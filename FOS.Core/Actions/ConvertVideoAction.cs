namespace FOS.Core.Actions;

public sealed class ConvertVideoAction : IFileAction
{
    private static readonly HashSet<string> Extensions =
        new(StringComparer.OrdinalIgnoreCase) { ".mp4", ".mkv", ".mov", ".m4v", ".avi", ".webm", ".wmv" };

    private readonly string _target;

    public ConvertVideoAction(string target)
    {
        _target = target.ToLowerInvariant();
    }

    public string Label => "To " + _target.ToUpperInvariant();

    // shown when at least one file is not already in the target container
    public bool CanHandle(IReadOnlyList<string> paths) =>
        paths.Count > 0
        && paths.All(p => Extensions.Contains(Path.GetExtension(p)))
        && paths.Any(p => !IsAlreadyTarget(p));

    private bool IsAlreadyTarget(string path) =>
        string.Equals(Path.GetExtension(path).TrimStart('.'), _target, StringComparison.OrdinalIgnoreCase);

    public async Task<ActionResult> RunAsync(IReadOnlyList<string> paths)
    {
        var ffmpeg = ToolLocator.FindFfmpeg();
        if (ffmpeg == null)
            return new ActionResult(false, ToolLocator.FfmpegHint);

        var todo = paths.Where(p => !IsAlreadyTarget(p)).ToList();
        int skipped = paths.Count - todo.Count;
        string lastName = "";
        long lastSize = 0;

        foreach (var path in todo)
        {
            var dir = Path.GetDirectoryName(path) ?? "";
            var outPath = FileNaming.UniquePath(Path.Combine(dir, Path.GetFileNameWithoutExtension(path) + "." + _target));

            try
            {
                var info = await FfmpegRunner.ProbeAsync(ffmpeg, path);
                double seconds = info?.Seconds ?? 0;

                var (ok, error) = await FfmpegRunner.RunAsync(
                    ffmpeg, FfmpegArgs.CopyTo(path, outPath, _target), seconds, VideoProgress.Report);

                // streams that do not fit mp4 are re-encoded instead
                if (!ok && _target == "mp4")
                {
                    if (File.Exists(outPath)) File.Delete(outPath);
                    (ok, error) = await FfmpegRunner.RunAsync(
                        ffmpeg, FfmpegArgs.ReencodeToMp4(path, outPath), seconds, VideoProgress.Report);
                }

                if (!ok)
                {
                    if (File.Exists(outPath)) File.Delete(outPath);
                    return new ActionResult(false, "Failed: " + error);
                }

                lastName = Path.GetFileName(outPath);
                lastSize = new FileInfo(outPath).Length;
            }
            catch (Exception ex)
            {
                if (File.Exists(outPath)) File.Delete(outPath);
                return new ActionResult(false, "Failed: " + ex.Message);
            }
        }

        if (todo.Count == 1 && skipped == 0)
            return new ActionResult(true, $"{lastName} ({FileNaming.FormatSize(lastSize)})");

        string message = $"{todo.Count} videos converted to {_target.ToUpperInvariant()}";
        if (skipped > 0) message += $", {skipped} skipped (already {_target.ToUpperInvariant()})";
        return new ActionResult(true, message);
    }
}
