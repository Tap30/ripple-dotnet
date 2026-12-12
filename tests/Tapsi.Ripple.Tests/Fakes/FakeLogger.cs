using System.Collections.Generic;
using System.Linq;
using Tapsi.Ripple.Adapters;

namespace Tapsi.Ripple.Tests.Fakes;

internal sealed class FakeLogger : ILoggerAdapter
{
    private readonly object _gate = new();
    private readonly List<(LogLevel Level, string Message, object?[] Args)> _entries = [];

    internal IReadOnlyList<(LogLevel Level, string Message, object?[] Args)> Entries
    {
        get
        {
            lock (_gate)
            {
                return [.. _entries];
            }
        }
    }

    public void Debug(string message, params object?[] args) => Add(LogLevel.Debug, message, args);

    public void Info(string message, params object?[] args) => Add(LogLevel.Info, message, args);

    public void Warn(string message, params object?[] args) => Add(LogLevel.Warn, message, args);

    public void Error(string message, params object?[] args) => Add(LogLevel.Error, message, args);

    internal bool Has(LogLevel level, string messageContains) =>
        Entries.Any(entry => entry.Level == level && entry.Message.Contains(messageContains, System.StringComparison.Ordinal));

    internal int Count(LogLevel level, string messageContains) =>
        Entries.Count(entry => entry.Level == level && entry.Message.Contains(messageContains, System.StringComparison.Ordinal));

    private void Add(LogLevel level, string message, object?[] args)
    {
        lock (_gate)
        {
            _entries.Add((level, message, args));
        }
    }
}
