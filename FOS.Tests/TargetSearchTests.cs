using FOS.Core;
using Xunit;

namespace FOS.Tests;

public class TargetSearchTests
{
    private static readonly long[] Sizes =
    {
        1000, 950, 900, 850, 800, 750, 700, 650, 600, 550,
        500, 450, 400, 350, 300, 250, 200, 150, 100, 80
    };

    [Fact]
    public void Returns_lightest_level_that_meets_the_goal()
    {
        int level = TargetSearch.FindLevel(Sizes.Length, 600, i => Sizes[i]);
        Assert.Equal(8, level);
    }

    [Fact]
    public void Returns_first_level_when_even_the_lightest_meets_the_goal()
    {
        int level = TargetSearch.FindLevel(Sizes.Length, 5000, i => Sizes[i]);
        Assert.Equal(0, level);
    }

    [Fact]
    public void Returns_last_level_when_the_goal_is_unreachable()
    {
        int level = TargetSearch.FindLevel(Sizes.Length, 10, i => Sizes[i]);
        Assert.Equal(Sizes.Length - 1, level);
    }

    [Fact]
    public void Evaluates_at_most_five_levels_for_twenty_levels()
    {
        int calls = 0;
        TargetSearch.FindLevel(Sizes.Length, 600, i => { calls++; return Sizes[i]; });
        Assert.True(calls <= 5);
    }

    [Theory]
    [InlineData(1000, 0)]
    [InlineData(950, 1)]
    [InlineData(80, 19)]
    public void Goal_equal_to_a_size_picks_that_level(long goal, int expected)
    {
        Assert.Equal(expected, TargetSearch.FindLevel(Sizes.Length, goal, i => Sizes[i]));
    }
}