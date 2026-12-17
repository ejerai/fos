using System.IO;
using FOS.Core;
using Windows.Media.MediaProperties;
using Windows.Media.Transcoding;
using Windows.Storage;

namespace FOS.App;

public sealed class VideoCompressAction : IFileAction
{
    private static readonly HashSet<string> Extensions =
        new(StringComparer.OrdinalIgnoreCase) { ".mp4", ".mkv", ".mov", ".m4v", ".wmv", ".avi" };

    private enum Status { Saved, Within, TooSmall, NotSmaller }

    private sealed record Outcome(Status Status, long Before, long After, string Name, long GoalBytes);

    // percent 0 to 100 of the video being converted
    public static event Action<int>? ProgressChanged;

    private readonly Func<CompressGoal> _goal;

    public VideoCompressAction(Func<CompressGoal> goal)
    {
        _goal = goal;
    }

    public string Label => "Compress";

    public bool CanHandle(IReadOnlyList<string> paths) =>
        paths.Count > 0 && paths.All(p => Extensions.Contains(Path.GetExtension(p)));

    public async Task<ActionResult> RunAsync(IReadOnlyList<string> paths)
    {
        var goal = _goal();
        var results = new List<Outcome>();

        foreach (var path in paths)
        {
            try
            {
                results.Add(await CompressOne(path, goal));
            }
            catch (Exception ex)
            {
                return new ActionResult(false, "Failed: " + ex.Message);
            }
        }

        return Summarize(results, goal);
    }

    private static ActionResult Summarize(List<Outcome> results, CompressGoal goal)
    {
        var saved = results.Where(r => r.Status == Status.Saved).ToList();

        if (saved.Count == 0)
        {
            string message;

            if (results.All(r => r.Status == Status.Within))
                message = results.Count == 1 ? $"Already under {goal.LimitText}" : $"All videos are already under {goal.LimitText}";
            else if (results.All(r => r.Status == Status.TooSmall))
                message = "This video cannot be shrunk that much";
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

    private static async Task<Outcome> CompressOne(string path, CompressGoal goal)
    {
        var fileName = Path.GetFileName(path);
        long before = new FileInfo(path).Length;
        long goalBytes = goal.GoalBytes(before);

        if (goal.AlreadyMet(before))
            return new Outcome(Status.Within, before, before, fileName, goalBytes);

        var source = await StorageFile.GetFileFromPathAsync(path);
        var properties = await source.Properties.GetVideoPropertiesAsync();
        var sourceProfile = await MediaEncodingProfile.CreateFromFileAsync(source);

        if (sourceProfile?.Video == null)
            throw new InvalidOperationException("This video format is not supported");

        var rate = sourceProfile.Video.FrameRate;
        double fps = rate.Denominator == 0 ? 30 : (double)rate.Numerator / rate.Denominator;

        var plan = VideoPlanner.Plan(
            properties.Duration.TotalSeconds,
            (int)sourceProfile.Video.Width, (int)sourceProfile.Video.Height, fps, goalBytes);

        if (!plan.Feasible)
            return new Outcome(Status.TooSmall, before, before, fileName, goalBytes);

        var dir = Path.GetDirectoryName(path) ?? "";
        var name = Path.GetFileNameWithoutExtension(path) + "-compressed.mp4";
        var outPath = FileNaming.UniquePath(Path.Combine(dir, name));

        int videoBitrate = plan.VideoBitrate;
        long after = 0;

        try
        {
            for (int attempt = 0; attempt < 2; attempt++)
            {
                await Transcode(source, outPath, plan, videoBitrate, fps);
                after = new FileInfo(outPath).Length;

                // one more try when the first result is clearly above the goal
                if (after <= goalBytes * 1.03 || attempt == 1) break;

                videoBitrate = (int)(videoBitrate * (goalBytes / (double)after) * 0.95);
                if (videoBitrate < VideoPlanner.MinVideoBitrate) break;
            }
        }
        catch
        {
            if (File.Exists(outPath)) File.Delete(outPath);
            throw;
        }

        if (!goal.Accepts(before, after))
        {
            File.Delete(outPath);
            return new Outcome(Status.NotSmaller, before, before, fileName, goalBytes);
        }

        return new Outcome(Status.Saved, before, after, Path.GetFileName(outPath), goalBytes);
    }

    private static async Task Transcode(StorageFile source, string outPath, VideoPlan plan, int videoBitrate, double fps)
    {
        var profile = MediaEncodingProfile.CreateMp4(VideoEncodingQuality.HD720p);
        profile.Video.Width = (uint)plan.Width;
        profile.Video.Height = (uint)plan.Height;
        profile.Video.Bitrate = (uint)videoBitrate;
        profile.Video.FrameRate.Numerator = (uint)Math.Round(fps * 1000);
        profile.Video.FrameRate.Denominator = 1000;
        profile.Audio.Bitrate = (uint)plan.AudioBitrate;

        var folder = await StorageFolder.GetFolderFromPathAsync(Path.GetDirectoryName(outPath)!);
        var target = await folder.CreateFileAsync(Path.GetFileName(outPath), CreationCollisionOption.ReplaceExisting);

        var transcoder = new MediaTranscoder();
        var prepared = await transcoder.PrepareFileTranscodeAsync(source, target, profile);

        if (!prepared.CanTranscode)
            throw new InvalidOperationException("Windows cannot convert this video (" + prepared.FailureReason + ")");

        var operation = prepared.TranscodeAsync();
        operation.Progress = (_, percent) => ProgressChanged?.Invoke((int)percent);
        await operation;
    }
}