using FOS.Core;
using Xunit;

namespace FOS.Tests;

public class ToolLocatorTests
{
    [Fact]
    public void The_tools_folder_lives_in_the_users_local_app_data()
    {
        Assert.True(VideoTools.ToolsFolder.EndsWith(Path.Combine("FOS", "tools")));
    }

    [Fact]
    public void An_ffmpeg_next_to_the_app_is_found_first()
    {
        var name = OperatingSystem.IsWindows() ? "ffmpeg.exe" : "ffmpeg";
        var folder = Path.Combine(AppContext.BaseDirectory, "tools");
        var file = Path.Combine(folder, name);
        bool existed = File.Exists(file);

        Directory.CreateDirectory(folder);
        if (!existed) File.WriteAllText(file, "x");

        try
        {
            Assert.Equal(file, ToolLocator.FindFfmpeg());
        }
        finally
        {
            if (!existed) File.Delete(file);
        }
    }

    [Fact]
    public void The_hint_tells_how_to_install_ffmpeg()
    {
        Assert.Contains("winget install Gyan.FFmpeg", ToolLocator.FfmpegHint);
    }
}
