namespace FOS.Core;

public static class FfmpegVideo
{
    public static async Task<VideoResult> CompressAsync(string ffmpeg, string path, CompressGoal goal)
    {
        var fileName = Path.GetFileName(path);
        long before = new FileInfo(path).Length;
        long goalBytes = goal.GoalBytes(before);

        if (goal.AlreadyMet(before))
            return new VideoResult(VideoStatus.Within, before, before, fileName, goalBytes);

        var info = await FfmpegRunner.ProbeAsync(ffmpeg, path)
                   ?? throw new InvalidOperationException("ffmpeg could not read this video");

        var plan = VideoPlanner.Plan(info.Seconds, info.Width, info.Height, info.Fps, goalBytes);
        if (!plan.Feasible)
            return new VideoResult(VideoStatus.NotSmaller, before, before, fileName, goalBytes);

        var dir = Path.GetDirectoryName(path) ?? "";
        var outPath = FileNaming.UniquePath(Path.Combine(dir, Path.GetFileNameWithoutExtension(path) + "-compressed.mp4"));

        // the extra try keeps the .mp4 ending, ffmpeg picks the format from it
        var extraPath = Path.Combine(dir, Path.GetFileNameWithoutExtension(outPath) + ".try.mp4");

        int bitrate = plan.VideoBitrate;
        long after = 0;

        try
        {
            for (int attempt = 0; attempt < 2; attempt++)
            {
                var target = attempt == 0 ? outPath : extraPath;
                var args = FfmpegArgs.Compress(path, target, plan, bitrate, info.HasAudio);
                var (ok, error) = await FfmpegRunner.RunAsync(ffmpeg, args, info.Seconds, VideoProgress.Report);
                if (!ok) throw new InvalidOperationException(error);

                long size = new FileInfo(target).Length;

                if (attempt == 0)
                {
                    after = size;
                }
                else
                {
                    // keep the second result only when it lands closer to the goal without going over
                    bool closer = Math.Abs(size - goalBytes) < Math.Abs(after - goalBytes);
                    bool fits = size <= goalBytes * 1.03 || after > goalBytes * 1.03;

                    if (closer && fits)
                    {
                        File.Move(target, outPath, true);
                        after = size;
                    }
                    else
                    {
                        File.Delete(target);
                    }
                }

                // one more try when the first result is far above or far below the goal
                bool tooBig = after > goalBytes * 1.03;
                bool tooSmall = after < goalBytes * 0.7 && !plan.Clamped;
                if (attempt == 1 || (!tooBig && !tooSmall)) break;

                bitrate = (int)(bitrate * (goalBytes / (double)after) * 0.95);
                if (bitrate < VideoPlanner.MinVideoBitrate) break;
            }
        }
        catch
        {
            if (File.Exists(outPath)) File.Delete(outPath);
            if (File.Exists(extraPath)) File.Delete(extraPath);
            throw;
        }

        if (!goal.Accepts(before, after))
        {
            File.Delete(outPath);
            return new VideoResult(VideoStatus.NotSmaller, before, before, fileName, goalBytes);
        }

        return new VideoResult(VideoStatus.Saved, before, after, Path.GetFileName(outPath), goalBytes);
    }
}
