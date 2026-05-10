namespace SimpleVideoEditor.Video;

public interface IFfmpegExecutor
{
    Task<FfmpegExecutionResult> ExecuteAsync(FfmpegCommand command, CancellationToken cancellationToken);
}
