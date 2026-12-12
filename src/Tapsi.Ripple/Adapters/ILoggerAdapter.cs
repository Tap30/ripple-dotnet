namespace Tapsi.Ripple.Adapters;

/// <summary>Receives the SDK's internal log messages.</summary>
public interface ILoggerAdapter
{
    /// <summary>Logs a debug message.</summary>
    /// <param name="message">The message.</param>
    /// <param name="args">Optional values that give the message context.</param>
    void Debug(string message, params object?[] args);

    /// <summary>Logs an informational message.</summary>
    /// <param name="message">The message.</param>
    /// <param name="args">Optional values that give the message context.</param>
    void Info(string message, params object?[] args);

    /// <summary>Logs a warning.</summary>
    /// <param name="message">The message.</param>
    /// <param name="args">Optional values that give the message context.</param>
    void Warn(string message, params object?[] args);

    /// <summary>Logs an error.</summary>
    /// <param name="message">The message.</param>
    /// <param name="args">Optional values that give the message context.</param>
    void Error(string message, params object?[] args);
}
