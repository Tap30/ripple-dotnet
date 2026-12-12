using System;
using Tapsi.Ripple.Adapters;
using Tapsi.Ripple.Telemetry;

namespace Tapsi.Ripple;

/// <summary>The fully resolved configuration used by the <see cref="Dispatcher"/>: every default is applied.</summary>
internal sealed class DispatcherConfig
{
    internal const string DefaultApiKeyHeader = "X-API-Key";
    internal const int DefaultMaxBufferSize = 50;
    internal const int DefaultBatchSize = 10;
    internal const int DefaultMaxPayloadSize = 64 * 1024;
    internal const int DefaultMaxAttempts = 3;
    internal const double DefaultBackoffFactor = 2;
    internal static readonly TimeSpan DefaultBatchInterval = TimeSpan.FromSeconds(10);
    internal static readonly TimeSpan DefaultMinDelay = TimeSpan.FromSeconds(1);
    internal static readonly TimeSpan DefaultMaxDelay = TimeSpan.FromSeconds(360);

    internal required string ApiKey { get; init; }

    internal string ApiKeyHeader { get; init; } = DefaultApiKeyHeader;

    internal required string Endpoint { get; init; }

    internal TimeSpan BatchInterval { get; init; } = DefaultBatchInterval;

    internal int BatchSize { get; init; } = DefaultBatchSize;

    internal int MaxPayloadSize { get; init; } = DefaultMaxPayloadSize;

    internal int RetryMaxAttempts { get; init; } = DefaultMaxAttempts;

    internal TimeSpan RetryMinDelay { get; init; } = DefaultMinDelay;

    internal TimeSpan RetryMaxDelay { get; init; } = DefaultMaxDelay;

    internal double RetryBackoffFactor { get; init; } = DefaultBackoffFactor;

    internal int MaxBufferSize { get; init; } = DefaultMaxBufferSize;

    internal TimeSpan? EventTtl { get; init; }

    internal ILoggerAdapter Logger { get; init; } = new NoOpLoggerAdapter();

    internal TelemetryHooks Hooks { get; init; } = new();

    internal TimeProvider TimeProvider { get; init; } = TimeProvider.System;

    internal Func<double> Random { get; init; } = System.Random.Shared.NextDouble;
}
