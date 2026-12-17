using FOS.Core;
using Xunit;

namespace FOS.Tests;

public class VideoPlannerTests
{
    [Fact]
    public void A_generous_goal_keeps_the_original_resolution()
    {
        var plan = VideoPlanner.Plan(60, 1920, 1080, 30, 100_000_000);

        Assert.True(plan.Feasible);
        Assert.Equal(1080, plan.Height);
        Assert.Equal(1920, plan.Width);
        Assert.Equal(128_000, plan.AudioBitrate);
    }

    [Fact]
    public void A_tight_goal_lowers_the_resolution()
    {
        var plan = VideoPlanner.Plan(60, 1920, 1080, 30, 10_000_000);

        Assert.True(plan.Feasible);
        Assert.Equal(480, plan.Height);
        Assert.Equal(854, plan.Width);
    }

    [Fact]
    public void The_planned_size_stays_under_the_goal()
    {
        long goal = 10_000_000;
        var plan = VideoPlanner.Plan(60, 1920, 1080, 30, goal);

        double bytes = (plan.VideoBitrate + plan.AudioBitrate) * 60 / 8.0;
        Assert.True(bytes <= goal);
    }

    [Fact]
    public void An_impossible_goal_is_reported_as_not_feasible()
    {
        var plan = VideoPlanner.Plan(600, 1920, 1080, 30, 100_000);

        Assert.False(plan.Feasible);
    }

    [Fact]
    public void Bad_input_is_not_feasible()
    {
        Assert.False(VideoPlanner.Plan(0, 1920, 1080, 30, 1_000_000).Feasible);
        Assert.False(VideoPlanner.Plan(10, 0, 1080, 30, 1_000_000).Feasible);
        Assert.False(VideoPlanner.Plan(10, 1920, 1080, 30, 0).Feasible);
    }

    [Theory]
    [InlineData(1000, 563)]
    [InlineData(1279, 719)]
    [InlineData(640, 361)]
    public void Output_dimensions_are_always_even(int width, int height)
    {
        var plan = VideoPlanner.Plan(30, width, height, 29.97, 3_000_000);

        Assert.True(plan.Width % 2 == 0);
        Assert.True(plan.Height % 2 == 0);
    }

    [Fact]
    public void A_small_source_is_never_upscaled()
    {
        var plan = VideoPlanner.Plan(30, 640, 360, 30, 50_000_000);

        Assert.True(plan.Height <= 360);
        Assert.True(plan.Width <= 640);
    }
}