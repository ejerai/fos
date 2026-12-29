using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace FOS.Core;

internal static class FfmpegRunner
{
    private static ProcessStartInfo NewInfo(string ffmpeg)
    {
        return new ProcessStartInfo(ffmpeg)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardError = true,
            RedirectStandardOutput = true
        };
    }

    // reads length, size and frame rate from the text ffmpeg prints about a file
    public static VideoInfo? ParseInfo(string text)
    {
        var duration = Regex.Match(text, @"Duration:\s*(\d+):(\d+):(\d+(?:\.\d+)?)");
        var video = Regex.Match(text, @"Video:.*?,\s*(\d{2,5})x(\d{2,5})");
        if (!duration.Success || !video.Success) return null;

        var inv = CultureInfo.InvariantCulture;
        double seconds = int.Parse(duration.Groups[1].Value) * 3600
                         + int.Parse(duration.Groups[2].Value) * 60
                         + double.Parse(duration.Groups[3].Value, inv);

        var fps = Regex.Match(text, @"(\d+(?:\.\d+)?)\s*fps");
        double rate = fps.Success ? double.Parse(fps.Groups[1].Value, inv) : 30;

        return new VideoInfo(seconds, int.Parse(video.Groups[1].Value), int.Parse(video.Groups[2].Value),
            rate, text.Contains("Audio:"));
    }

    public static async Task<VideoInfo?> ProbeAsync(string ffmpeg, string path)
    {
        var info = NewInfo(ffmpeg);
        info.ArgumentList.Add("-hide_banner");
        info.ArgumentList.Add("-i");
        info.ArgumentList.Add(path);

        using var process = Process.Start(info)!;
        var errors = process.StandardError.ReadToEndAsync();
        var output = process.StandardOutput.ReadToEndAsync();
        await process.WaitForExitAsync();
        await output;

        return ParseInfo(await errors);
    }

    // runs ffmpeg; progress gets 0 to 100 when the length is known
    public static async Task<(bool Ok, string Error)> RunAsync(
        string ffmpeg, IReadOnlyList<string> args, double totalSeconds, Action<int>? progress)
    {
        var info = NewInfo(ffmpeg);
        foreach (var a in new[] { "-hide_banner", "-nostdin", "-y", "-progress", "pipe:1", "-nostats" })
            info.ArgumentList.Add(a);
        foreach (var a in args) info.ArgumentList.Add(a);

        var tail = new StringBuilder();
        using var process = new Process { StartInfo = info };

        process.ErrorDataReceived += (_, e) =>
        {
            if (e.Data == null) return;
            lock (tail)
            {
                tail.AppendLine(e.Data);
                if (tail.Length > 4000) tail.Remove(0, tail.Length - 3000);
            }
        };

        process.OutputDataReceived += (_, e) =>
        {
            if (e.Data == null || totalSeconds <= 0) return;
            var m = Regex.Match(e.Data, @"^out_time_(?:us|ms)=(\d+)");
            if (!m.Success) return;

            double done = double.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture) / 1_000_000.0;
            progress?.Invoke((int)Math.Min(100, done / totalSeconds * 100));
        };

        process.Start();
        process.BeginErrorReadLine();
        process.BeginOutputReadLine();
        await process.WaitForExitAsync();

        if (process.ExitCode == 0) return (true, "");

        string text;
        lock (tail) text = tail.ToString();
        var last = text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).LastOrDefault();
        return (false, last ?? "ffmpeg failed");
    }
}
