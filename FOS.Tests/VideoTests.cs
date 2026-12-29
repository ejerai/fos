using FOS.Core;
using Xunit;

namespace FOS.Tests;

public class VideoTests
{
    private const string Sample =
        "Input #0, matroska,webm, from 'x.mkv':\n" +
        "  Duration: 00:01:23.81, start: 0.000000, bitrate: 774 kb/s\n" +
        "  Stream #0:0: Video: h264 (High), yuv420p(tv, bt709, progressive), 1920x1080 [SAR 1:1 DAR 16:9], 60 fps, 60 tbr, 1k tbn\n" +
        "  Stream #0:1: Audio: aac (LC), 48000 Hz, stereo, fltp\n";

    private const string Mp4Sample =
        "Input #0, mov,mp4,m4a,3gp,3g2,mj2, from 'a.mp4':\n" +
        "  Duration: 00:00:10.50, start: 0.000000, bitrate: 900 kb/s\n" +
        "  Stream #0:0[0x1](und): Video: h264 (High) (avc1 / 0x31637661), yuv420p(progressive), 1280x720 [SAR 1:1 DAR 16:9], 800 kb/s, 29.97 fps, 29.97 tbr\n";

    [Fact]
    public void Reads_length_size_rate_and_audio_from_ffmpeg_text()
    {
        var info = FfmpegRunner.ParseInfo(Sample)!;

        Assert.Equal(83.81, info.Seconds);
        Assert.Equal(1920, info.Width);
        Assert.Equal(1080, info.Height);
        Assert.Equal(60.0, info.Fps);
        Assert.True(info.HasAudio);
    }

    [Fact]
    public void The_codec_tag_is_not_taken_for_the_picture_size()
    {
        var info = FfmpegRunner.ParseInfo(Mp4Sample)!;

        Assert.Equal(1280, info.Width);
        Assert.Equal(720, info.Height);
        Assert.Equal(29.97, info.Fps);
        Assert.False(info.HasAudio);
    }

    [Fact]
    public void Text_without_a_video_stream_gives_nothing()
    {
        Assert.Null(FfmpegRunner.ParseInfo("Duration: 00:00:05.00\n Audio: mp3"));
    }

    [Fact]
    public void Compress_arguments_follow_the_plan()
    {
        var plan = new VideoPlan(1280, 720, 900_000, 128_000, true);
        var args = FfmpegArgs.Compress("in.mkv", "out.mp4", plan, 800_000, true);

        Assert.Equal("out.mp4", args[^1]);
        Assert.Equal("800000", args[args.IndexOf("-b:v") + 1]);
        Assert.Equal("1200000", args[args.IndexOf("-maxrate") + 1]);
        Assert.Equal("scale=1280:720", args[args.IndexOf("-vf") + 1]);
        Assert.Equal("128000", args[args.IndexOf("-b:a") + 1]);
    }

    [Fact]
    public void Compress_arguments_skip_audio_when_the_video_has_none()
    {
        var plan = new VideoPlan(640, 360, 300_000, 64_000, true);
        var args = FfmpegArgs.Compress("in.mp4", "out.mp4", plan, 300_000, false);

        Assert.DoesNotContain("-c:a", args);
        Assert.DoesNotContain("0:a:0", args);
    }

    [Fact]
    public void Container_change_copies_the_streams()
    {
        var mkv = FfmpegArgs.CopyTo("a.mp4", "a.mkv", "mkv");
        var mp4 = FfmpegArgs.CopyTo("a.mkv", "a.mp4", "mp4");

        Assert.Equal("copy", mkv[mkv.IndexOf("-c") + 1]);
        Assert.DoesNotContain("+faststart", mkv);
        Assert.Contains("+faststart", mp4);
        Assert.Equal("a.mp4", mp4[^1]);
    }

    [Fact]
    public void A_generous_goal_keeps_the_original_resolution()
    {
        var plan = VideoPlanner.Plan(60, 1920, 1080, 30, 100_000_000);

        Assert.True(plan.Feasible);
        Assert.False(plan.Clamped);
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
    public void A_goal_below_the_lowest_bitrate_is_still_tried_at_that_bitrate()
    {
        var plan = VideoPlanner.Plan(600, 1920, 1080, 30, 100_000);

        Assert.True(plan.Feasible);
        Assert.True(plan.Clamped);
        Assert.Equal(VideoPlanner.MinVideoBitrate, plan.VideoBitrate);
        Assert.Equal(240, plan.Height);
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

    [Fact]
    public void Summary_reports_a_saved_video()
    {
        var r = VideoSummary.Build(new[] { new VideoResult(VideoStatus.Saved, 1_048_576, 524_288, "a-compressed.mp4", 524_288) }, CompressGoal.Percent(50));

        Assert.True(r.Success);
        Assert.Equal("a-compressed.mp4 (1.0 MB → 512 KB, saved 50%)", r.Message);
    }

    [Fact]
    public void Summary_says_when_the_target_was_missed()
    {
        var r = VideoSummary.Build(new[] { new VideoResult(VideoStatus.Saved, 1_000_000, 800_000, "a.mp4", 250_000) }, CompressGoal.Percent(75));
        var s = VideoSummary.Build(new[] { new VideoResult(VideoStatus.Saved, 5_000_000, 900_000, "a.mp4", 204_800) }, CompressGoal.MaxSize(200));

        Assert.Contains("target 75% not reached", r.Message);
        Assert.Contains("limit 200 KB not reached", s.Message);
    }

    [Fact]
    public void Summary_explains_when_nothing_was_saved()
    {
        var within = VideoSummary.Build(new[] { new VideoResult(VideoStatus.Within, 100_000, 100_000, "a.mp4", 204_800) }, CompressGoal.MaxSize(200));
        var small = VideoSummary.Build(new[] { new VideoResult(VideoStatus.NotSmaller, 100_000, 100_000, "a.mp4", 50_000) }, CompressGoal.Percent(50));

        Assert.False(within.Success);
        Assert.Equal("Already under 200 KB", within.Message);
        Assert.Equal("Already small enough, nothing saved", small.Message);
    }

    [Fact]
    public void Summary_counts_several_videos()
    {
        var r = VideoSummary.Build(new[]
        {
            new VideoResult(VideoStatus.Saved, 2_000_000, 1_000_000, "a.mp4", 1_000_000),
            new VideoResult(VideoStatus.Saved, 2_000_000, 1_000_000, "b.mp4", 1_000_000),
            new VideoResult(VideoStatus.NotSmaller, 500_000, 500_000, "c.mp4", 250_000)
        }, CompressGoal.Percent(50));

        Assert.True(r.Success);
        Assert.Contains("2 videos compressed", r.Message);
        Assert.Contains("1 skipped", r.Message);
    }
}
