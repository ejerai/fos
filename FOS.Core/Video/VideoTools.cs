using System.ComponentModel;
using System.Diagnostics;

namespace FOS.Core;

// FFmpeg is not shipped with FOS: it is installed once, for the current user, when the person agrees
public static class VideoTools
{
    public const string DownloadPage = "https://www.gyan.dev/ffmpeg/builds/";

    public static string ToolsFolder => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FOS", "tools");

    public static bool IsInstalled => ToolLocator.FindFfmpeg() != null;

    public static async Task<(bool Ok, string Message)> InstallAsync()
    {
        if (IsInstalled) return (true, "Video tools are already installed.");

        try
        {
            var info = new ProcessStartInfo("winget")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };

            foreach (var a in new[]
            {
                "install", "--id", "Gyan.FFmpeg", "-e", "--silent",
                "--accept-source-agreements", "--accept-package-agreements", "--disable-interactivity"
            })
            {
                info.ArgumentList.Add(a);
            }

            using var process = Process.Start(info)!;
            var output = process.StandardOutput.ReadToEndAsync();
            var errors = process.StandardError.ReadToEndAsync();
            await process.WaitForExitAsync();
            await Task.WhenAll(output, errors);

            return IsInstalled
                ? (true, "Video tools are ready.")
                : (false, "The installer finished, but FFmpeg was not found. Restart FOS and try again.");
        }
        catch (Win32Exception)
        {
            return (false, "Windows Package Manager (winget) is not available on this PC.");
        }
    }
}
