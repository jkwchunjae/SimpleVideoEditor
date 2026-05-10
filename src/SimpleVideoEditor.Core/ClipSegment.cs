namespace SimpleVideoEditor.Core;

public sealed record ClipSegment(VideoSource Source, TimeSpan Start, TimeSpan End, int Order)
{
    public TimeSpan Duration => End - Start;

    public string DisplayRange => $"{FormatTime(Start)} - {FormatTime(End)} ({FormatTime(Duration)})";

    public static ClipSegment Create(VideoSource source, TimeSpan start, TimeSpan end, int order)
    {
        ArgumentNullException.ThrowIfNull(source);

        if (start < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(start), "Clip start cannot be negative.");
        }

        if (end <= start)
        {
            throw new ArgumentException("Clip end must be greater than clip start.", nameof(end));
        }

        if (end > source.Duration)
        {
            throw new ArgumentOutOfRangeException(nameof(end), "Clip end cannot exceed the source duration.");
        }

        if (order < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(order), "Clip order cannot be negative.");
        }

        return new ClipSegment(source, start, end, order);
    }

    private static string FormatTime(TimeSpan time)
    {
        return time.ToString(time.TotalHours >= 1 ? @"hh\:mm\:ss" : @"mm\:ss");
    }
}
