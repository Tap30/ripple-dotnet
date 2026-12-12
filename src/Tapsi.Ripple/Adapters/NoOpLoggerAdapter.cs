namespace Tapsi.Ripple.Adapters;

/// <summary>A logger that discards every message.</summary>
public sealed class NoOpLoggerAdapter : ILoggerAdapter
{
    /// <inheritdoc />
    public void Debug(string message, params object?[] args)
    {
    }

    /// <inheritdoc />
    public void Info(string message, params object?[] args)
    {
    }

    /// <inheritdoc />
    public void Warn(string message, params object?[] args)
    {
    }

    /// <inheritdoc />
    public void Error(string message, params object?[] args)
    {
    }
}
