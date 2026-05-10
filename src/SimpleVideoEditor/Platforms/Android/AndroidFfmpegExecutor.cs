#if ANDROID
using FFMpegKit.Droid;
using System.Reflection;
using SimpleVideoEditor.Video;

namespace SimpleVideoEditor.Platforms.Android;

public sealed class AndroidFfmpegExecutor : IFfmpegExecutor
{
    public Task<FfmpegExecutionResult> ExecuteAsync(FfmpegCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (!string.Equals(command.Tool, "ffmpeg", StringComparison.OrdinalIgnoreCase))
        {
            throw new NotSupportedException($"Android FFmpegKit executor only supports ffmpeg commands, not '{command.Tool}'.");
        }

        var commandLine = FfmpegCommandLineFormatter.FormatArguments(command.Arguments);

        return Task.Run(
            () =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                var session = FFmpegKit.Execute(commandLine);
                var logs = ReadStringMember(session, "AllLogsAsString", "GetAllLogsAsString");
                var returnCode = ReadMember(session, "ReturnCode", "GetReturnCode");
                var exitCode = IsSuccessReturnCode(returnCode) ? 0 : 1;

                return new FfmpegExecutionResult(exitCode, logs, logs);
            },
            cancellationToken);
    }

    private static object? ReadMember(object? instance, string propertyName, string methodName)
    {
        if (instance is null)
        {
            return null;
        }

        var type = instance.GetType();
        return type.GetProperty(propertyName, BindingFlags.Instance | BindingFlags.Public)?.GetValue(instance)
            ?? type.GetMethod(methodName, BindingFlags.Instance | BindingFlags.Public, Type.EmptyTypes)?.Invoke(instance, null);
    }

    private static string ReadStringMember(object? instance, string propertyName, string methodName)
    {
        return ReadMember(instance, propertyName, methodName)?.ToString() ?? string.Empty;
    }

    private static bool IsSuccessReturnCode(object? returnCode)
    {
        if (returnCode is null)
        {
            return false;
        }

        var type = returnCode.GetType();
        var isSuccessMethod = type.GetMethod("IsSuccess", BindingFlags.Static | BindingFlags.Public | BindingFlags.IgnoreCase);
        return isSuccessMethod?.Invoke(null, [returnCode]) as bool? ?? false;
    }
}
#endif
