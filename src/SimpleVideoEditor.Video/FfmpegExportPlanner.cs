using System.Globalization;
using System.Text;
using SimpleVideoEditor.Core;

namespace SimpleVideoEditor.Video;

public sealed class FfmpegExportPlanner
{
    private const string VideoFilter = "scale=1280:720:force_original_aspect_ratio=decrease,pad=1280:720:(ow-iw)/2:(oh-ih)/2,setsar=1,fps=30,format=yuv420p";

    public ExportPlan CreatePlan(IReadOnlyList<ClipSegment> clips, string outputPath, string workingDirectory)
    {
        ArgumentNullException.ThrowIfNull(clips);

        if (clips.Count == 0)
        {
            throw new ArgumentException("At least one clip is required for export.", nameof(clips));
        }

        if (string.IsNullOrWhiteSpace(outputPath))
        {
            throw new ArgumentException("An output path is required.", nameof(outputPath));
        }

        if (string.IsNullOrWhiteSpace(workingDirectory))
        {
            throw new ArgumentException("A working directory is required.", nameof(workingDirectory));
        }

        var orderedClips = clips.OrderBy(clip => clip.Order).ToArray();
        var includeAudio = orderedClips.All(clip => clip.Source.HasAudio);
        var segmentPaths = orderedClips
            .Select((_, index) => Path.Combine(workingDirectory, $"segment_{index:000}.mp4"))
            .ToArray();

        var segmentCommands = orderedClips
            .Select((clip, index) => CreateSegmentCommand(clip, segmentPaths[index], includeAudio))
            .ToArray();

        var concatListPath = Path.Combine(workingDirectory, "concat.txt");
        var concatListContent = BuildConcatListContent(segmentPaths);
        var concatCommand = new FfmpegCommand(
            "ffmpeg",
            "-y",
            "-f",
            "concat",
            "-safe",
            "0",
            "-i",
            concatListPath,
            "-c",
            "copy",
            "-movflags",
            "+faststart",
            outputPath);

        return new ExportPlan(
            segmentCommands,
            concatCommand,
            segmentPaths,
            concatListPath,
            concatListContent,
            includeAudio);
    }

    private static FfmpegCommand CreateSegmentCommand(ClipSegment clip, string segmentPath, bool includeAudio)
    {
        var arguments = new List<string>
        {
            "-y",
            "-ss",
            FormatSeconds(clip.Start),
            "-t",
            FormatSeconds(clip.Duration),
            "-i",
            clip.Source.FilePath,
            "-map",
            "0:v:0",
            "-vf",
            VideoFilter,
            "-c:v",
            "mpeg4",
            "-q:v",
            "4",
            "-r",
            "30",
        };

        if (includeAudio)
        {
            arguments.AddRange(
            [
                "-map",
                "0:a:0",
                "-c:a",
                "aac",
                "-b:a",
                "160k",
                "-ar",
                "48000",
                "-ac",
                "2",
            ]);
        }
        else
        {
            arguments.Add("-an");
        }

        arguments.AddRange(["-movflags", "+faststart", segmentPath]);
        return new FfmpegCommand("ffmpeg", arguments);
    }

    private static string BuildConcatListContent(IEnumerable<string> segmentPaths)
    {
        var builder = new StringBuilder();

        foreach (var segmentPath in segmentPaths)
        {
            builder.Append("file ");
            builder.Append(FfmpegConcatList.EscapeFilePath(segmentPath));
            builder.AppendLine();
        }

        return builder.ToString();
    }

    private static string FormatSeconds(TimeSpan time)
    {
        return time.TotalSeconds.ToString("0.###", CultureInfo.InvariantCulture);
    }
}
