namespace SimpleVideoEditor.Video;

public sealed record FfmpegExecutionResult(int ExitCode, string StandardOutput, string StandardError)
{
    public bool Succeeded => ExitCode == 0;

    public void EnsureSuccess(FfmpegCommand command)
    {
        if (!Succeeded)
        {
            throw new FfmpegExecutionException(command, this);
        }
    }
}
