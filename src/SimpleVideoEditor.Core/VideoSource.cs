namespace SimpleVideoEditor.Core;

public sealed record VideoSource(string FilePath, string DisplayName, TimeSpan Duration, bool HasAudio)
{
    public static VideoSource Create(string filePath, string? displayName, TimeSpan duration, bool hasAudio)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException("A video source requires a file path.", nameof(filePath));
        }

        if (duration <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(duration), "A video source requires a positive duration.");
        }

        var resolvedDisplayName = string.IsNullOrWhiteSpace(displayName)
            ? Path.GetFileName(filePath)
            : displayName;

        return new VideoSource(filePath, resolvedDisplayName, duration, hasAudio);
    }
}
