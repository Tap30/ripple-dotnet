using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tapsi.Ripple.Telemetry;

/// <summary>Serializes <see cref="DropReason"/> as <c>expired</c>, <c>sampled</c>, or <c>client_error</c>.</summary>
internal sealed class DropReasonConverter : JsonStringEnumConverter
{
    public DropReasonConverter()
        : base(JsonNamingPolicy.SnakeCaseLower)
    {
    }
}

/// <summary>Why events were dropped.</summary>
[JsonConverter(typeof(DropReasonConverter))]
public enum DropReason
{
    /// <summary>The events were older than the configured time-to-live.</summary>
    Expired,

    /// <summary>The events were rejected by the event sampler.</summary>
    Sampled,

    /// <summary>The server rejected the events with a client error (4xx).</summary>
    ClientError,
}

/// <summary>Information provided to <see cref="TelemetryHooks.OnFlush"/>.</summary>
/// <param name="EventCount">The number of events in the flush.</param>
/// <param name="BatchCount">The number of batches in the flush.</param>
public readonly record struct FlushInfo(int EventCount, int BatchCount);

/// <summary>Information provided to <see cref="TelemetryHooks.OnSendSuccess"/>.</summary>
/// <param name="BatchSize">The number of events in the batch.</param>
/// <param name="Status">The HTTP status code.</param>
public readonly record struct SendSuccessInfo(int BatchSize, int Status);

/// <summary>Information provided to <see cref="TelemetryHooks.OnSendFailure"/>.</summary>
/// <param name="BatchSize">The number of events in the batch.</param>
/// <param name="Error">A description of the failure.</param>
/// <param name="Attempt">The retry attempt on which the failure happened.</param>
public readonly record struct SendFailureInfo(int BatchSize, string Error, int Attempt);

/// <summary>Information provided to <see cref="TelemetryHooks.OnRetry"/>.</summary>
/// <param name="Attempt">The retry attempt about to be made (1-based).</param>
/// <param name="Delay">The backoff delay in milliseconds.</param>
public readonly record struct RetryInfo(int Attempt, double Delay);

/// <summary>Information provided to <see cref="TelemetryHooks.OnDrop"/>.</summary>
/// <param name="EventCount">The number of events dropped.</param>
/// <param name="Reason">Why the events were dropped.</param>
public readonly record struct DropInfo(int EventCount, DropReason Reason);

/// <summary>Information provided to <see cref="TelemetryHooks.OnEnqueue"/>.</summary>
/// <param name="BufferSize">The number of events in the buffer after the enqueue.</param>
public readonly record struct EnqueueInfo(int BufferSize);
