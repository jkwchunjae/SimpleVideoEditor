namespace SimpleVideoEditor.Video;

public static class FfmpegConcatList
{
    public static string EscapeFilePath(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException("A concat file path is required.", nameof(filePath));
        }

        return $"'{filePath.Replace("'", "'\\''", StringComparison.Ordinal)}'";
    }
}
