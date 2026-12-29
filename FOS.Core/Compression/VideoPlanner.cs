namespace FOS.Core;

public sealed record VideoPlan(int Width, int Height, int VideoBitrate, int AudioBitrate, bool Feasible, bool Clamped = false);

public static class VideoPlanner
{
    public const int MinVideoBitrate = 120_000;

    private const double MinBitsPerPixel = 0.06;
    private static readonly int[] StandardHeights = { 1080, 720, 480, 360, 240 };

    // picks resolution and bitrates so the video lands near the goal size
    public static VideoPlan Plan(double seconds, int width, int height, double fps, long goalBytes)
    {
        if (seconds <= 0 || width <= 0 || height <= 0 || goalBytes <= 0)
            return new VideoPlan(width, height, 0, 0, false);

        fps = fps > 0 ? Math.Min(fps, 60) : 30;

        // keep 6% for the container overhead
        double totalBps = goalBytes * 8.0 / seconds * 0.94;
        int audio = totalBps >= 400_000 ? 128_000 : 64_000;
        double videoBps = totalBps - audio;

        // a goal below the lowest useful bitrate is still tried at that bitrate
        bool clamped = videoBps < MinVideoBitrate;
        if (clamped) videoBps = MinVideoBitrate;

        double aspect = (double)width / height;

        // largest height that still leaves enough bits per pixel
        var candidates = StandardHeights.Where(h => h < height).Prepend(height).Distinct().OrderByDescending(h => h).ToList();
        int chosen = candidates[^1];

        foreach (var h in candidates)
        {
            double bitsPerPixel = videoBps / ((double)Even(h * aspect) * Even(h) * fps);
            if (bitsPerPixel >= MinBitsPerPixel)
            {
                chosen = h;
                break;
            }
        }

        return new VideoPlan(Even(chosen * aspect), Even(chosen), (int)videoBps, audio, true, clamped);
    }

    private static int Even(double value) => Math.Max(2, (int)(Math.Round(value / 2) * 2));
}
