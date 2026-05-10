namespace SimpleVideoEditor.Video;

public sealed record FfmpegCommand(string Tool, IReadOnlyList<string> Arguments)
{
    public FfmpegCommand(string tool, params string[] arguments)
        : this(tool, arguments.AsReadOnly())
    {
    }
}
