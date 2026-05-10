namespace SimpleVideoEditor.Core;

public sealed class EditProject
{
    private readonly List<VideoSource> sources = [];
    private readonly List<ClipSegment> clips = [];

    public IReadOnlyList<VideoSource> Sources => sources;

    public IReadOnlyList<ClipSegment> Clips => clips;

    public VideoSource AddSource(VideoSource source)
    {
        ArgumentNullException.ThrowIfNull(source);

        var existing = sources.FirstOrDefault(item =>
            string.Equals(item.FilePath, source.FilePath, StringComparison.OrdinalIgnoreCase));

        if (existing is not null)
        {
            return existing;
        }

        sources.Add(source);
        return source;
    }

    public ClipSegment AddClip(VideoSource source, TimeSpan start, TimeSpan end)
    {
        var clip = ClipSegment.Create(source, start, end, clips.Count);
        clips.Add(clip);
        return clip;
    }

    public void RemoveClip(ClipSegment clip)
    {
        ArgumentNullException.ThrowIfNull(clip);

        if (clips.Remove(clip))
        {
            ReorderClips();
        }
    }

    public void MoveClip(ClipSegment clip, int newIndex)
    {
        ArgumentNullException.ThrowIfNull(clip);

        var currentIndex = clips.IndexOf(clip);
        if (currentIndex < 0)
        {
            throw new InvalidOperationException("The clip does not exist in this project.");
        }

        if (newIndex < 0 || newIndex >= clips.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(newIndex));
        }

        clips.RemoveAt(currentIndex);
        clips.Insert(newIndex, clip);
        ReorderClips();
    }

    private void ReorderClips()
    {
        for (var index = 0; index < clips.Count; index++)
        {
            clips[index] = clips[index] with { Order = index };
        }
    }
}
