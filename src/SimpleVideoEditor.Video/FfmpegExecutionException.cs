namespace SimpleVideoEditor.Video;

public sealed class FfmpegExecutionException : Exception
{
    public FfmpegExecutionException(FfmpegCommand command, FfmpegExecutionResult result)
        : base($"FFmpeg command failed with exit code {result.ExitCode}: {FfmpegCommandLineFormatter.FormatCommand(command)}")
    {
        Command = command;
        Result = result;
    }

    public FfmpegCommand Command { get; }

    public FfmpegExecutionResult Result { get; }
}
