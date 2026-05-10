namespace SimpleVideoEditor.Video;

public sealed record ExportPlan(
    IReadOnlyList<FfmpegCommand> SegmentCommands,
    FfmpegCommand ConcatCommand,
    IReadOnlyList<string> SegmentPaths,
    string ConcatListPath,
    string ConcatListContent,
    bool IncludeAudio);
