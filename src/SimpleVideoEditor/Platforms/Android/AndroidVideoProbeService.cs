#if ANDROID
using Android.Media;
using SimpleVideoEditor.Core;
using SimpleVideoEditor.Video;

namespace SimpleVideoEditor.Platforms.Android;

public sealed class AndroidVideoProbeService : IVideoProbeService
{
    public Task<VideoSource> ProbeAsync(string filePath, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException("A file path is required.", nameof(filePath));
        }

        cancellationToken.ThrowIfCancellationRequested();

        using var retriever = new MediaMetadataRetriever();
        retriever.SetDataSource(filePath);

        var durationText = retriever.ExtractMetadata(MetadataKey.Duration);
        var hasAudioText = retriever.ExtractMetadata(MetadataKey.HasAudio);

        if (!long.TryParse(durationText, out var durationMilliseconds) || durationMilliseconds <= 0)
        {
            throw new InvalidOperationException("Android media metadata did not return a usable duration.");
        }

        var source = VideoSource.Create(
            filePath,
            Path.GetFileName(filePath),
            TimeSpan.FromMilliseconds(durationMilliseconds),
            string.Equals(hasAudioText, "yes", StringComparison.OrdinalIgnoreCase));

        return Task.FromResult(source);
    }
}
#endif
