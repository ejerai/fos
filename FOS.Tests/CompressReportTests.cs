using FOS.Core;
using Xunit;

namespace FOS.Tests;

public class CompressReportTests
{
    [Fact]
    public void Reports_sizes_and_percent_saved()
    {
        Assert.Equal("1.0 MB → 512 KB, saved 50%", CompressReport.Sizes(1048576, 524288, 50));
    }

    [Fact]
    public void Adds_a_note_when_the_target_is_clearly_missed()
    {
        string text = CompressReport.Sizes(1048576, 786432, 75);
        Assert.Contains("saved 25%", text);
        Assert.Contains("target 75% not reached", text);
    }

    [Fact]
    public void No_note_when_within_three_points_of_the_target()
    {
        string text = CompressReport.Sizes(1000000, 520000, 50);
        Assert.False(text.Contains("not reached"));
    }
}