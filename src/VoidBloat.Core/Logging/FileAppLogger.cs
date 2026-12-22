namespace VoidBloat.Core.Logging;

/// <summary>Thread-safe daily-rolling log file under %LocalAppData%\VoidBloat\logs. Never throws.</summary>
public sealed class FileAppLogger : IAppLogger
{
    private readonly object _gate = new();
    private readonly string _directory;

    public FileAppLogger(string directory)
    {
        _directory = directory;
        Directory.CreateDirectory(directory);
    }

    public void Info(string message) => Write("INFO", message, null);
    public void Warn(string message) => Write("WARN", message, null);
    public void Error(string message, Exception? exception = null) => Write("ERROR", message, exception);

    private void Write(string level, string message, Exception? exception)
    {
        var line = $"{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss.fff zzz} [{level}] {message}";
        if (exception is not null) line += Environment.NewLine + exception;
        try
        {
            lock (_gate)
                File.AppendAllText(Path.Combine(_directory, $"voidbloat-{DateTime.Now:yyyyMMdd}.log"), line + Environment.NewLine);
        }
        catch
        {
            // Logging must never crash the app.
        }
    }
}
