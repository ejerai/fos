using System.IO;
using FOS.Core;
using Windows.Media.MediaProperties;
using Windows.Media.Transcoding;
using Windows.Storage;

namespace FOS.App;

public sealed class VideoCompressAction : IFileAction
{
    private static readonly HashSet<string> Extensions =
        new(StringComparer.OrdinalIgnoreCase) { ".mp4", ".mkv", ".mov", ".m4v", ".wmv", ".avi", ".webm" };

    // percent 0 to 100 of the video being converted
    public static event Action<int>? ProgressChanged;

    static VideoCompressAction()
    {
        VideoProgress.Changed += percent => ProgressChanged?.Invoke(percent);
    }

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
        var results = new List<VideoResult>();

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

        return VideoSummary.Build(results, goal);
    }

    private static async Task<VideoResult> CompressOne(string path, CompressGoal goal)
    {
        var ffmpeg = ToolLocator.FindFfmpeg();
        string? ffmpegError = null;

        // ffmpeg reads more formats and lands closer to the goal; the Windows encoder needs nothing installed
        if (ffmpeg != null)
        {
            try
            {
                return await FfmpegVideo.CompressAsync(ffmpeg, path, goal);
            }
            catch (Exception ex)
            {
                ffmpegError = ex.Message;
            }
        }

        try
        {
            return await CompressWithWindows(path, goal);
        }
        catch (Exception ex)
        {
            var reason = ffmpegError ?? ex.Message;
            var hint = ffmpeg == null ? " " + ToolLocator.FfmpegHint : "";
            throw new InvalidOperationException($"Could not compress this video ({reason}).{hint}");
        }
    }

    private static async Task<VideoResult> CompressWithWindows(string path, CompressGoal goal)
    {
        var fileName = Path.GetFileName(path);
        long before = new FileInfo(path).Length;
        long goalBytes = goal.GoalBytes(before);

        if (goal.AlreadyMet(before))
            return new VideoResult(VideoStatus.Within, before, before, fileName, goalBytes);

        var source = await StorageFile.GetFileFromPathAsync(path);
        var properties = await source.Properties.GetVideoPropertiesAsync();
        var sourceProfile = await MediaEncodingProfile.CreateFromFileAsync(source);

        if (sourceProfile?.Video == null)
            throw new InvalidOperationException("This video format is not supported");

        // the frame rate ratio is copied as it is, odd ratios make the encoder fail
        var rate = sourceProfile.Video.FrameRate;
        uint numerator = rate.Denominator == 0 ? 30u : rate.Numerator;
        uint denominator = rate.Denominator == 0 ? 1u : rate.Denominator;

        var plan = VideoPlanner.Plan(
            properties.Duration.TotalSeconds,
            (int)sourceProfile.Video.Width, (int)sourceProfile.Video.Height,
            (double)numerator / denominator, goalBytes);

        if (!plan.Feasible)
            return new VideoResult(VideoStatus.NotSmaller, before, before, fileName, goalBytes);

        var dir = Path.GetDirectoryName(path) ?? "";
        var name = Path.GetFileNameWithoutExtension(path) + "-compressed.mp4";
        var outPath = FileNaming.UniquePath(Path.Combine(dir, name));

        int videoBitrate = plan.VideoBitrate;
        long after = 0;

        try
        {
            for (int attempt = 0; attempt < 2; attempt++)
            {
                await Transcode(source, outPath, plan, videoBitrate, numerator, denominator);
                after = new FileInfo(outPath).Length;

                // one more try when the first result is clearly above the goal
                if (after <= goalBytes * 1.03 || attempt == 1 || plan.Clamped) break;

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
            return new VideoResult(VideoStatus.NotSmaller, before, before, fileName, goalBytes);
        }

        return new VideoResult(VideoStatus.Saved, before, after, Path.GetFileName(outPath), goalBytes);
    }

    private static async Task Transcode(
        StorageFile source, string outPath, VideoPlan plan, int videoBitrate, uint rateNumerator, uint rateDenominator)
    {
        var profile = MediaEncodingProfile.CreateMp4(VideoEncodingQuality.HD720p);
        profile.Video.Width = (uint)plan.Width;
        profile.Video.Height = (uint)plan.Height;
        profile.Video.Bitrate = (uint)videoBitrate;
        profile.Video.FrameRate.Numerator = rateNumerator;
        profile.Video.FrameRate.Denominator = rateDenominator;
        profile.Audio.Bitrate = (uint)plan.AudioBitrate;

        var folder = await StorageFolder.GetFolderFromPathAsync(Path.GetDirectoryName(outPath)!);
        var target = await folder.CreateFileAsync(Path.GetFileName(outPath), CreationCollisionOption.ReplaceExisting);

        var transcoder = new MediaTranscoder();
        var prepared = await transcoder.PrepareFileTranscodeAsync(source, target, profile);

        if (!prepared.CanTranscode)
            throw new InvalidOperationException("Windows cannot convert this video (" + prepared.FailureReason + ")");

        var operation = prepared.TranscodeAsync();
        operation.Progress = (_, percent) => VideoProgress.Report((int)percent);
        await operation;
    }
}
