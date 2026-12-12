using System;
using Tapsi.Ripple.Adapters;
using Tapsi.Ripple.Telemetry;

namespace Tapsi.Ripple.Tests.Fakes;

/// <summary>A mutable builder for <see cref="RippleConfig"/> (the real type is init-only) with valid defaults.</summary>
internal sealed class ConfigBuilder
{
    internal string ApiKey { get; set; } = "test-key";

    internal string Endpoint { get; set; } = "https://api.test.com/events";

    internal IStorageAdapter Storage { get; set; } = new FakeStorageAdapter();

    internal IHttpAdapter? Http { get; set; } = new FakeHttpAdapter();

    internal ILoggerAdapter? Logger { get; set; } = new NoOpLoggerAdapter();

    internal string? ApiKeyHeader { get; set; }

    internal BatchOptions? Batch { get; set; }

    internal RetryOptions? Retry { get; set; }

    internal int? MaxBufferSize { get; set; }

    internal TimeSpan? EventTtl { get; set; }

    internal Func<Event, bool>? Sampler { get; set; }

    internal TelemetryHooks? Hooks { get; set; }

    internal TelemetryOptions? Telemetry { get; set; }

    internal RippleConfig Build() =>
        new()
        {
            ApiKey = ApiKey,
            Endpoint = Endpoint,
            StorageAdapter = Storage,
            HttpAdapter = Http,
            LoggerAdapter = Logger,
            ApiKeyHeader = ApiKeyHeader,
            BatchOptions = Batch,
            RetryOptions = Retry,
            MaxBufferSize = MaxBufferSize,
            EventTtl = EventTtl,
            EventSampler = Sampler,
            Hooks = Hooks,
            TelemetryOptions = Telemetry,
        };
}
