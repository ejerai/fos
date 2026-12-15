using FOS.Core;
using Xunit;

namespace FOS.Tests;

public class CompressGoalTests
{
    [Fact]
    public void Percent_goal_is_a_share_of_the_original_size()
    {
        Assert.Equal(500L, CompressGoal.Percent(50).GoalBytes(1000));
        Assert.Equal(250L, CompressGoal.Percent(75).GoalBytes(1000));
    }

    [Fact]
    public void Size_goal_is_the_limit_in_bytes()
    {
        Assert.Equal(204800L, CompressGoal.MaxSize(200).GoalBytes(5_000_000));
    }

    [Fact]
    public void Limit_text_uses_KB_or_MB()
    {
        Assert.Equal("200 KB", CompressGoal.MaxSize(200).LimitText);
        Assert.Equal("1.0 MB", CompressGoal.MaxSize(1024).LimitText);
    }

    [Fact]
    public void A_file_under_the_size_limit_is_already_met()
    {
        Assert.True(CompressGoal.MaxSize(200).AlreadyMet(150 * 1024));
        Assert.False(CompressGoal.MaxSize(200).AlreadyMet(250 * 1024));
    }

    [Fact]
    public void Percent_mode_is_never_already_met()
    {
        Assert.False(CompressGoal.Percent(50).AlreadyMet(1));
    }

    [Fact]
    public void Accepts_results_that_meet_the_goal_or_save_five_percent()
    {
        var goal = CompressGoal.Percent(50);
        Assert.True(goal.Accepts(1000, 500));
        Assert.True(goal.Accepts(1000, 900));
        Assert.False(goal.Accepts(1000, 960));
        Assert.False(goal.Accepts(1000, 1000));
        Assert.False(goal.Accepts(1000, 1200));
    }

    [Fact]
    public void Size_limit_accepts_a_small_saving_when_it_reaches_the_limit()
    {
        var goal = CompressGoal.MaxSize(200);
        Assert.True(goal.Accepts(205 * 1024, 199 * 1024));
        Assert.False(goal.Accepts(205 * 1024, 203 * 1024));
    }
}
