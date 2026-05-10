using SimpleVideoEditor.Core;

namespace SimpleVideoEditor.Video;

public interface IVideoExportService
{
    Task<ExportResult> ExportAsync(
        IReadOnlyList<ClipSegment> clips,
        string outputPath,
        IProgress<ExportProgress>? progress,
        CancellationToken cancellationToken);
}
