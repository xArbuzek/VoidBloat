namespace VoidBloat.Core.Logging;

/// <summary>Application logger. All messages are written in English.</summary>
public interface IAppLogger
{
    void Info(string message);
    void Warn(string message);
    void Error(string message, Exception? exception = null);
}

/// <summary>Logger that discards everything (used in tests).</summary>
public sealed class NullAppLogger : IAppLogger
{
    public void Info(string message) { }
    public void Warn(string message) { }
    public void Error(string message, Exception? exception = null) { }
}
