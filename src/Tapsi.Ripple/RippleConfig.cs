using System;
using Tapsi.Ripple.Adapters;
using Tapsi.Ripple.Telemetry;

namespace Tapsi.Ripple;

/// <summary>Configuration for a <see cref="RippleClient"/>. Omitted (<see langword="null"/>) options use their defaults.</summary>
public sealed class RippleConfig
{
    /// <summary>Gets the API authentication key. Read it from configuration or the environment; never hardcode it.</summary>
    public required string ApiKey { get; init; }

    /// <summary>Gets the HTTPS endpoint that receives events.</summary>
    public required string Endpoint { get; init; }

    /// <summary>Gets the adapter that persists events across failures and restarts.</summary>
    public required IStorageAdapter StorageAdapter { get; init; }

    /// <summary>Gets the name of the header that carries the API key. Defaults to <c>X-API-Key</c>.</summary>
    public string? ApiKeyHeader { get; init; }

    /// <summary>Gets the batching options.</summary>
    public BatchOptions? BatchOptions { get; init; }

    /// <summary>Gets the retry options.</summary>
    public RetryOptions? RetryOptions { get; init; }

    /// <summary>Gets the maximum number of events kept in memory and storage. Defaults to 50. The oldest events are evicted first.</summary>
    public int? MaxBufferSize { get; init; }

    /// <summary>Gets the per-event time-to-live. Events older than this are dropped at flush time. Defaults to no expiry.</summary>
    public TimeSpan? EventTtl { get; init; }

    /// <summary>Gets a custom HTTP adapter. Defaults to <see cref="HttpClientAdapter"/>.</summary>
    public IHttpAdapter? HttpAdapter { get; init; }

    /// <summary>Gets a custom logger. Defaults to a <see cref="ConsoleLoggerAdapter"/> at <see cref="LogLevel.Warn"/>.</summary>
    public ILoggerAdapter? LoggerAdapter { get; init; }

    /// <summary>Gets a synchronous function called after an event is built. Return <see langword="false"/> to drop the event.</summary>
    public Func<Event, bool>? EventSampler { get; init; }

    /// <summary>Gets the lifecycle hooks for observability.</summary>
    public TelemetryHooks? Hooks { get; init; }

    /// <summary>Gets the options for automatic SDK metric reporting. Reporting is off unless an endpoint is set.</summary>
    public TelemetryOptions? TelemetryOptions { get; init; }
}

/// <summary>Batching options.</summary>
public sealed class BatchOptions
{
    /// <summary>Gets the auto-flush interval. Defaults to 10 seconds.</summary>
    public TimeSpan? Interval { get; init; }

    /// <summary>Gets the maximum number of events per batch. Reaching it triggers an immediate flush. Defaults to 10.</summary>
    public int? Size { get; init; }

    /// <summary>Gets the maximum serialized size of a batch in bytes. Defaults to 65536 (64 KB).</summary>
    public int? MaxPayloadSize { get; init; }
}

/// <summary>Retry options for 5xx responses and network errors.</summary>
public sealed class RetryOptions
{
    /// <summary>Gets the maximum number of retries per request. Defaults to 3. Zero disables retries.</summary>
    public int? MaxAttempts { get; init; }

    /// <summary>Gets the delay before the first retry. Defaults to 1 second.</summary>
    public TimeSpan? MinDelay { get; init; }

    /// <summary>Gets the maximum delay between retries, before jitter. Defaults to 360 seconds.</summary>
    public TimeSpan? MaxDelay { get; init; }

    /// <summary>Gets the multiplier applied to the delay on each retry. Defaults to 2.</summary>
    public double? BackoffFactor { get; init; }
}

/// <summary>Options for automatic SDK metric reporting.</summary>
public sealed class TelemetryOptions
{
    /// <summary>Gets a value indicating whether automatic reporting is disabled.</summary>
    public bool Disabled { get; init; }

    /// <summary>Gets the endpoint that receives the SDK metrics.</summary>
    public required string Endpoint { get; init; }

    /// <summary>Gets the interval between metric flushes. Defaults to 10 seconds.</summary>
    public TimeSpan? FlushInterval { get; init; }
}
