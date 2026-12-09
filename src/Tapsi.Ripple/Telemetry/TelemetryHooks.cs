using System;

namespace Tapsi.Ripple.Telemetry;

/// <summary>
/// Lifecycle hooks for observability. Hooks are invoked synchronously on SDK threads and should return quickly.
/// An exception thrown by a hook is logged and never affects tracking or flushing.
/// </summary>
public sealed class TelemetryHooks
{
    /// <summary>Gets the hook invoked when a flush begins sending.</summary>
    public Action<FlushInfo>? OnFlush { get; init; }

    /// <summary>Gets the hook invoked when a batch is sent successfully (2xx).</summary>
    public Action<SendSuccessInfo>? OnSendSuccess { get; init; }

    /// <summary>Gets the hook invoked when a batch send attempt fails and no more retries remain.</summary>
    public Action<SendFailureInfo>? OnSendFailure { get; init; }

    /// <summary>Gets the hook invoked when a retry is about to be attempted.</summary>
    public Action<RetryInfo>? OnRetry { get; init; }

    /// <summary>Gets the hook invoked when events are dropped (client error, expired TTL).</summary>
    public Action<DropInfo>? OnDrop { get; init; }

    /// <summary>Gets the hook invoked when an event is added to the buffer.</summary>
    public Action<EnqueueInfo>? OnEnqueue { get; init; }
}
