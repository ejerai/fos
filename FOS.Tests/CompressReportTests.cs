using FOS.Core;
using Xunit;

namespace FOS.Tests;

public class CompressReportTests
{
    [Fact]
    public void Reports_sizes_and_percent_saved()
    {
        string text = CompressReport.Sizes(1048576, 524288, CompressGoal.Percent(50));
        Assert.Equal("1.0 MB → 512 KB, saved 50%", text);
    }

    [Fact]
    public void Adds_a_note_when_the_percent_target_is_clearly_missed()
    {
        string text = CompressReport.Sizes(1048576, 786432, CompressGoal.Percent(75));
        Assert.Contains("saved 25%", text);
        Assert.Contains("target 75% not reached", text);
    }

    [Fact]
    public void No_note_when_within_three_points_of_the_percent_target()
    {
        string text = CompressReport.Sizes(1000000, 520000, CompressGoal.Percent(50));
        Assert.DoesNotContain("not reached", text);
    }

    [Fact]
    public void Size_limit_reached_has_no_note()
    {
        string text = CompressReport.Sizes(1048576, 150 * 1024, CompressGoal.MaxSize(200));
        Assert.DoesNotContain("limit", text);
    }

    [Fact]
    public void Single_file_above_the_size_limit_says_so()
    {
        string text = CompressReport.Sizes(1048576, 400 * 1024, CompressGoal.MaxSize(200), 1, 1);
        Assert.Contains("limit 200 KB not reached", text);
    }

    [Fact]
    public void Several_files_report_how_many_are_still_above_the_limit()
    {
        string text = CompressReport.Sizes(4000000, 900000, CompressGoal.MaxSize(200), 2, 3);
        Assert.Contains("2 still above 200 KB", text);
    }
}