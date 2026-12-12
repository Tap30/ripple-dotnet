using System;
using System.IO;

namespace Tapsi.Ripple.Adapters;

/// <summary>
/// A logger that writes to the console, prefixed with <c>[Ripple]</c>. Debug and info go to standard output,
/// warnings and errors to standard error.
/// </summary>
public sealed class ConsoleLoggerAdapter : ILoggerAdapter
{
    private readonly LogLevel _level;
    private readonly TextWriter? _writer;

    /// <summary>Initializes a new instance of the <see cref="ConsoleLoggerAdapter"/> class.</summary>
    /// <param name="level">The minimum level to log. Defaults to <see cref="LogLevel.Warn"/>.</param>
    /// <param name="writer">An optional writer for all output. When <see langword="null"/>, the console streams are used.</param>
    public ConsoleLoggerAdapter(LogLevel level = LogLevel.Warn, TextWriter? writer = null)
    {
        _level = level;
        _writer = writer;
    }

    /// <inheritdoc />
    public void Debug(string message, params object?[] args) => Write(LogLevel.Debug, message, args);

    /// <inheritdoc />
    public void Info(string message, params object?[] args) => Write(LogLevel.Info, message, args);

    /// <inheritdoc />
    public void Warn(string message, params object?[] args) => Write(LogLevel.Warn, message, args);

    /// <inheritdoc />
    public void Error(string message, params object?[] args) => Write(LogLevel.Error, message, args);

    private void Write(LogLevel messageLevel, string message, object?[] args)
    {
        if (_level == LogLevel.None || messageLevel < _level)
        {
            return;
        }

        var line = args.Length == 0 ? $"[Ripple] {message}" : $"[Ripple] {message} {string.Join(" ", args)}";
        var writer = _writer ?? (messageLevel >= LogLevel.Warn ? Console.Error : Console.Out);

        writer.WriteLine(line);
    }
}
