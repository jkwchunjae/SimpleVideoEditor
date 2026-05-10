using System.Globalization;
using System.Text.Json;
using SimpleVideoEditor.Core;

namespace SimpleVideoEditor.Video;

public sealed class FfmpegVideoProbeService(IFfmpegExecutor executor) : IVideoProbeService
{
    public async Task<VideoSource> ProbeAsync(string filePath, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException("A file path is required.", nameof(filePath));
        }

        var command = new FfmpegCommand(
            "ffprobe",
            "-v",
            "error",
            "-print_format",
            "json",
            "-show_entries",
            "format=duration:stream=codec_type",
            filePath);

        var result = await executor.ExecuteAsync(command, cancellationToken).ConfigureAwait(false);
        result.EnsureSuccess(command);

        using var document = JsonDocument.Parse(result.StandardOutput);
        var root = document.RootElement;

        var durationText = root
            .GetProperty("format")
            .GetProperty("duration")
            .GetString();

        if (!double.TryParse(durationText, NumberStyles.Float, CultureInfo.InvariantCulture, out var durationSeconds))
        {
            throw new InvalidOperationException("ffprobe did not return a usable video duration.");
        }

        var hasAudio = root.TryGetProperty("streams", out var streams)
            && streams.EnumerateArray().Any(stream =>
                stream.TryGetProperty("codec_type", out var codecType)
                && string.Equals(codecType.GetString(), "audio", StringComparison.OrdinalIgnoreCase));

        return VideoSource.Create(
            filePath,
            Path.GetFileName(filePath),
            TimeSpan.FromSeconds(durationSeconds),
            hasAudio);
    }
}
