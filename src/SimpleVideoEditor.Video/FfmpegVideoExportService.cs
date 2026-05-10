using System.Text;
using SimpleVideoEditor.Core;

namespace SimpleVideoEditor.Video;

public sealed class FfmpegVideoExportService(IFfmpegExecutor executor, FfmpegExportPlanner planner) : IVideoExportService
{
    public async Task<ExportResult> ExportAsync(
        IReadOnlyList<ClipSegment> clips,
        string outputPath,
        IProgress<ExportProgress>? progress,
        CancellationToken cancellationToken)
    {
        var workingDirectory = Path.Combine(Path.GetTempPath(), "SimpleVideoEditor", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(workingDirectory);

        try
        {
            var plan = planner.CreatePlan(clips, outputPath, workingDirectory);
            await File.WriteAllTextAsync(plan.ConcatListPath, plan.ConcatListContent, Encoding.UTF8, cancellationToken)
                .ConfigureAwait(false);

            for (var index = 0; index < plan.SegmentCommands.Count; index++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                progress?.Report(new ExportProgress(index / (double)(plan.SegmentCommands.Count + 1), $"Preparing clip {index + 1} of {plan.SegmentCommands.Count}"));

                var command = plan.SegmentCommands[index];
                var result = await executor.ExecuteAsync(command, cancellationToken).ConfigureAwait(false);
                result.EnsureSuccess(command);
            }

            progress?.Report(new ExportProgress(plan.SegmentCommands.Count / (double)(plan.SegmentCommands.Count + 1), "Combining clips"));
            var concatResult = await executor.ExecuteAsync(plan.ConcatCommand, cancellationToken).ConfigureAwait(false);
            concatResult.EnsureSuccess(plan.ConcatCommand);

            progress?.Report(new ExportProgress(1, "Export complete"));
            return new ExportResult(outputPath, plan.SegmentCommands.Count, plan.IncludeAudio);
        }
        finally
        {
            if (Directory.Exists(workingDirectory))
            {
                Directory.Delete(workingDirectory, recursive: true);
            }
        }
    }
}
