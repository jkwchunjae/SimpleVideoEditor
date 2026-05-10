using SimpleVideoEditor.Core;

namespace SimpleVideoEditor.Tests;

public sealed class ClipSegmentTests
{
    [Fact]
    public void CreateRejectsEndBeforeStart()
    {
        var source = CreateSource(durationSeconds: 30);

        Assert.Throws<ArgumentException>(() =>
            ClipSegment.Create(source, TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(10), 0));
    }

    [Fact]
    public void CreateRejectsEndBeyondSourceDuration()
    {
        var source = CreateSource(durationSeconds: 30);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            ClipSegment.Create(source, TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(31), 0));
    }

    [Fact]
    public void CreateCalculatesDurationAndDisplayRange()
    {
        var source = CreateSource(durationSeconds: 90);

        var clip = ClipSegment.Create(source, TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(65), 0);

        Assert.Equal(TimeSpan.FromSeconds(60), clip.Duration);
        Assert.Equal("00:05 - 01:05 (01:00)", clip.DisplayRange);
    }

    private static VideoSource CreateSource(int durationSeconds)
    {
        return VideoSource.Create("/tmp/input.mp4", "input.mp4", TimeSpan.FromSeconds(durationSeconds), hasAudio: true);
    }
}
