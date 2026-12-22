namespace VoidBloat.Core.Startup;

public static class CommandLine
{
    /// <summary>Extracts the executable path from a Run-key command such as <c>"C:\App\a.exe" --silent</c>.</summary>
    public static string? ExtractExecutable(string command)
    {
        if (string.IsNullOrWhiteSpace(command)) return null;
        command = Environment.ExpandEnvironmentVariables(command.Trim());

        if (command[0] == '"')
        {
            var end = command.IndexOf('"', 1);
            return end > 1 ? command[1..end] : null;
        }

        var exe = command.IndexOf(".exe", StringComparison.OrdinalIgnoreCase);
        if (exe > 0) return command[..(exe + 4)];

        var space = command.IndexOf(' ');
        return space > 0 ? command[..space] : command;
    }
}
