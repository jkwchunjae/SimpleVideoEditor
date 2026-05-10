using SimpleVideoEditor.Core;

namespace SimpleVideoEditor.Video;

public interface IVideoProbeService
{
    Task<VideoSource> ProbeAsync(string filePath, CancellationToken cancellationToken);
}
