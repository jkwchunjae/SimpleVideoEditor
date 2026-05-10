namespace SimpleVideoEditor.Video;

public sealed record ExportResult(string OutputPath, int ClipCount, bool IncludesAudio);
