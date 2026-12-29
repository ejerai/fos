namespace FOS.Core;

internal static class FfmpegArgs
{
    public static List<string> Compress(string input, string output, VideoPlan plan, int videoBitrate, bool hasAudio)
    {
        var args = new List<string> { "-i", input, "-map", "0:v:0" };
        if (hasAudio) args.AddRange(new[] { "-map", "0:a:0" });

        args.AddRange(new[]
        {
            "-c:v", "libx264", "-preset", "fast",
            "-b:v", videoBitrate.ToString(),
            "-maxrate", (videoBitrate * 3 / 2).ToString(),
            "-bufsize", (videoBitrate * 2).ToString(),
            "-vf", $"scale={plan.Width}:{plan.Height}",
            "-pix_fmt", "yuv420p"
        });

        if (hasAudio) args.AddRange(new[] { "-c:a", "aac", "-b:a", plan.AudioBitrate.ToString() });

        args.AddRange(new[] { "-movflags", "+faststart", output });
        return args;
    }

    // changes only the container, no re-encoding
    public static List<string> CopyTo(string input, string output, string target)
    {
        var args = new List<string> { "-i", input, "-map", "0:v:0", "-map", "0:a?", "-c", "copy" };

        if (target == "mp4") args.AddRange(new[] { "-movflags", "+faststart" });

        args.Add(output);
        return args;
    }

    // used when the streams do not fit the new container as they are
    public static List<string> ReencodeToMp4(string input, string output) => new()
    {
        "-i", input, "-map", "0:v:0", "-map", "0:a?",
        "-c:v", "libx264", "-crf", "20", "-preset", "fast", "-pix_fmt", "yuv420p",
        "-c:a", "aac", "-b:a", "192k", "-movflags", "+faststart", output
    };
}
