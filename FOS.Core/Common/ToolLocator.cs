namespace FOS.Core;

public static class ToolLocator
{
    public const string FfmpegHint = "ffmpeg not found. Install it with: winget install Gyan.FFmpeg";

    // ffmpeg in the app's tools folder, in the user's FOS tools folder, on PATH, or the winget shim
    public static string? FindFfmpeg()
    {
        var name = OperatingSystem.IsWindows() ? "ffmpeg.exe" : "ffmpeg";
        var candidates = new List<string>
        {
            Path.Combine(AppContext.BaseDirectory, "tools", name),
            Path.Combine(VideoTools.ToolsFolder, name),
            Path.Combine(AppContext.BaseDirectory, name)
        };

        var path = Environment.GetEnvironmentVariable("PATH") ?? "";
        foreach (var dir in path.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
            candidates.Add(Path.Combine(dir.Trim().Trim('"'), name));

        var local = Environment.GetEnvironmentVariable("LOCALAPPDATA");
        if (!string.IsNullOrEmpty(local))
            candidates.Add(Path.Combine(local, "Microsoft", "WinGet", "Links", name));

        return candidates.FirstOrDefault(File.Exists);
    }
}
