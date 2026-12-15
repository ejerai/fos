using FOS.Core;
using Xunit;

namespace FOS.Tests;

public class CompressLevelsTests
{
    [Fact]
    public void Has_twenty_levels_from_light_to_strong()
    {
        Assert.Equal(20, CompressLevels.All.Count);
        Assert.Equal(94, CompressLevels.All[0].Quality);
        Assert.Equal(1.00, CompressLevels.All[0].Scale);
        Assert.Equal(36, CompressLevels.All[19].Quality);
        Assert.Equal(0.50, CompressLevels.All[19].Scale);
    }

    [Fact]
    public void Quality_and_scale_never_increase_with_the_level()
    {
        for (int i = 1; i < CompressLevels.All.Count; i++)
        {
            Assert.True(CompressLevels.All[i].Quality <= CompressLevels.All[i - 1].Quality);
            Assert.True(CompressLevels.All[i].Scale <= CompressLevels.All[i - 1].Scale);
        }
    }

    [Fact]
    public void Every_level_is_within_valid_ranges()
    {
        foreach (var level in CompressLevels.All)
        {
            Assert.True(level.Quality >= 1 && level.Quality <= 100);
            Assert.True(level.Scale > 0 && level.Scale <= 1.0);
        }
    }
}
