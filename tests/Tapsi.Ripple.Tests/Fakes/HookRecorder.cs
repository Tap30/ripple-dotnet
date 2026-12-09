using System;
using System.Collections.Generic;
using Tapsi.Ripple.Telemetry;

namespace Tapsi.Ripple.Tests.Fakes;

/// <summary>Records every hook invocation, thread-safely.</summary>
internal sealed class HookRecorder
{
    internal Recorded<FlushInfo> Flushes { get; } = new();

    internal Recorded<SendSuccessInfo> SendSuccesses { get; } = new();

    internal Recorded<SendFailureInfo> SendFailures { get; } = new();

    internal Recorded<RetryInfo> Retries { get; } = new();

    internal Recorded<DropInfo> Drops { get; } = new();

    internal Recorded<EnqueueInfo> Enqueues { get; } = new();

    internal TelemetryHooks Hooks =>
        new()
        {
            OnFlush = Flushes.Add,
            OnSendSuccess = SendSuccesses.Add,
            OnSendFailure = SendFailures.Add,
            OnRetry = Retries.Add,
            OnDrop = Drops.Add,
            OnEnqueue = Enqueues.Add,
        };

    internal sealed class Recorded<T>
    {
        private readonly object _gate = new();
        private readonly List<T> _items = [];

        internal IReadOnlyList<T> Items
        {
            get
            {
                lock (_gate)
                {
                    return [.. _items];
                }
            }
        }

        internal int Count => Items.Count;

        internal void Add(T item)
        {
            lock (_gate)
            {
                _items.Add(item);
            }
        }
    }
}

/// <summary>An exception whose message is empty, to check that errors fall back to the exception type name.</summary>
internal sealed class SilentException : Exception
{
    public override string Message => string.Empty;
}
