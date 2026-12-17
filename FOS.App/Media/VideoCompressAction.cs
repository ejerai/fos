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
        var outcomes = new List<CompressOutcome>();

        foreach (var path in paths)
        {
            try
            {
                outcomes.Add(await CompressOne(path, goal));
            }
            catch (Exception ex)
            {
                return new ActionResult(false, "Failed: " + ex.Message);
            }
        }

        return CompressSummary.Build(outcomes, goal, "videos");
    }

    private static async Task<CompressOutcome> CompressOne(string path, CompressGoal goal)
    {
        var fileName = Path.GetFileName(path);
        long before = new FileInfo(path).Length;
        long goalBytes = goal.GoalBytes(before);

        if (goal.AlreadyMet(before))
            return new CompressOutcome(false, true, before, before, fileName, goalBytes);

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
            return new CompressOutcome(false, false, before, before, fileName, goalBytes);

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
            return new CompressOutcome(false, false, before, before, fileName, goalBytes);
        }

        return new CompressOutcome(true, false, before, after, Path.GetFileName(outPath), goalBytes);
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