using SimpleVideoEditor.Core;
using SimpleVideoEditor.Video;

namespace SimpleVideoEditor.Tests;

public sealed class FfmpegExportPlannerTests
{
    [Fact]
    public void CreatePlanNormalizesMultipleSourcesBeforeConcat()
    {
        var first = VideoSource.Create("/tmp/source one.mp4", "source one.mp4", TimeSpan.FromSeconds(120), hasAudio: true);
        var second = VideoSource.Create("/tmp/한글 source.mp4", "한글 source.mp4", TimeSpan.FromSeconds(90), hasAudio: true);
        var clips = new[]
        {
            ClipSegment.Create(second, TimeSpan.FromSeconds(1.5), TimeSpan.FromSeconds(8), 1),
            ClipSegment.Create(first, TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(20), 0),
        };

        var plan = new FfmpegExportPlanner().CreatePlan(clips, "/tmp/output.mp4", "/tmp/work dir");

        Assert.True(plan.IncludeAudio);
        Assert.Equal(2, plan.SegmentCommands.Count);
        Assert.Contains("/tmp/source one.mp4", plan.SegmentCommands[0].Arguments);
        Assert.Contains("/tmp/한글 source.mp4", plan.SegmentCommands[1].Arguments);
        Assert.Contains("mpeg4", plan.SegmentCommands[0].Arguments);
        Assert.Contains("aac", plan.SegmentCommands[0].Arguments);
        Assert.Contains("scale=1280:720", string.Join(" ", plan.SegmentCommands[0].Arguments));
        Assert.Contains("file '/tmp/work dir/segment_000.mp4'", plan.ConcatListContent);
        Assert.Contains("file '/tmp/work dir/segment_001.mp4'", plan.ConcatListContent);
        Assert.Equal("/tmp/output.mp4", plan.ConcatCommand.Arguments[^1]);
    }

    [Fact]
    public void CreatePlanDropsAudioWhenAnySourceHasNoAudio()
    {
        var withAudio = VideoSource.Create("/tmp/with-audio.mp4", "with-audio.mp4", TimeSpan.FromSeconds(60), hasAudio: true);
        var withoutAudio = VideoSource.Create("/tmp/no-audio.mp4", "no-audio.mp4", TimeSpan.FromSeconds(60), hasAudio: false);
        var clips = new[]
        {
            ClipSegment.Create(withAudio, TimeSpan.Zero, TimeSpan.FromSeconds(5), 0),
            ClipSegment.Create(withoutAudio, TimeSpan.Zero, TimeSpan.FromSeconds(5), 1),
        };

        var plan = new FfmpegExportPlanner().CreatePlan(clips, "/tmp/output.mp4", "/tmp/work");

        Assert.False(plan.IncludeAudio);
        Assert.All(plan.SegmentCommands, command => Assert.Contains("-an", command.Arguments));
        Assert.All(plan.SegmentCommands, command => Assert.DoesNotContain("-c:a", command.Arguments));
    }

    [Fact]
    public void CommandLineFormatterQuotesPathsWithSpacesAndUnicode()
    {
        var command = new FfmpegCommand("ffmpeg", "-i", "/tmp/한글 source.mp4", "/tmp/output file.mp4");

        var formatted = FfmpegCommandLineFormatter.FormatCommand(command);

        Assert.Contains("'/tmp/한글 source.mp4'", formatted);
        Assert.Contains("'/tmp/output file.mp4'", formatted);
    }

    [Fact]
    public void ConcatListEscapesSingleQuotes()
    {
        var escaped = FfmpegConcatList.EscapeFilePath("/tmp/source's clip.mp4");

        Assert.Equal("'/tmp/source'\\''s clip.mp4'", escaped);
    }
}
