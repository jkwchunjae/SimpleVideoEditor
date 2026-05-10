using System.Text;

namespace SimpleVideoEditor.Video;

public static class FfmpegCommandLineFormatter
{
    public static string FormatArguments(IEnumerable<string> arguments)
    {
        return string.Join(" ", arguments.Select(EscapeArgument));
    }

    public static string FormatCommand(FfmpegCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        return $"{EscapeArgument(command.Tool)} {FormatArguments(command.Arguments)}";
    }

    private static string EscapeArgument(string argument)
    {
        if (argument.Length > 0 && argument.All(IsSafeCharacter))
        {
            return argument;
        }

        var builder = new StringBuilder(argument.Length + 2);
        builder.Append('\'');

        foreach (var character in argument)
        {
            if (character == '\'')
            {
                builder.Append("'\\''");
            }
            else
            {
                builder.Append(character);
            }
        }

        builder.Append('\'');
        return builder.ToString();
    }

    private static bool IsSafeCharacter(char character)
    {
        return character is >= 'a' and <= 'z'
            or >= 'A' and <= 'Z'
            or >= '0' and <= '9'
            or '_' or '-' or '.' or '/' or ':' or '=' or ',' or '+';
    }
}
