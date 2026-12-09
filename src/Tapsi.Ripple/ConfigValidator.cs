using System;
using Tapsi.Ripple.Adapters;
using Tapsi.Ripple.Telemetry;

namespace Tapsi.Ripple;

/// <summary>Validates a <see cref="RippleConfig"/> and resolves its defaults.</summary>
internal static class ConfigValidator
{
    /// <summary>Throws <see cref="ArgumentException"/> for the first invalid or missing option.</summary>
    internal static void Validate(RippleConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);

        Require(config.StorageAdapter is not null, "`storageAdapter` must be provided in `config`.");
        Require(!string.IsNullOrEmpty(config.ApiKey), "`apiKey` must be provided in `config`.");
        Require(!string.IsNullOrEmpty(config.Endpoint), "`endpoint` must be provided in `config`.");
        Require(IsHttpsUrl(config.Endpoint), "`endpoint` must be a valid HTTPS URL.");

        var batch = config.BatchOptions;

        Require(batch?.Interval is not { } interval || interval > TimeSpan.Zero, "`batchOptions.interval` must be a positive number.");
        Require(batch?.Size is not { } size || size > 0, "`batchOptions.size` must be a positive number.");
        Require(batch?.MaxPayloadSize is not { } payload || payload > 0, "`batchOptions.maxPayloadSize` must be a positive number.");

        var retry = config.RetryOptions;

        Require(retry?.MaxAttempts is not { } attempts || attempts >= 0, "`retryOptions.maxAttempts` must be a non-negative number.");
        Require(retry?.MinDelay is not { } min || min > TimeSpan.Zero, "`retryOptions.minDelay` must be a positive number.");
        Require(retry?.MaxDelay is not { } max || max > TimeSpan.Zero, "`retryOptions.maxDelay` must be a positive number.");
        Require(retry?.BackoffFactor is not { } factor || factor > 0, "`retryOptions.backoffFactor` must be a positive number.");

        Require(config.MaxBufferSize is not { } buffer || buffer > 0, "`maxBufferSize` must be a positive number.");
        Require(config.EventTtl is not { } ttl || ttl >= TimeSpan.Zero, "`eventTtl` must be a non-negative number.");

        if (config.TelemetryOptions is { } telemetry)
        {
            Require(
                telemetry.FlushInterval is not { } flush || flush > TimeSpan.Zero,
                "`telemetryOptions.flushInterval` must be a positive number.");
        }
    }

    /// <summary>Applies every default and returns the configuration the dispatcher runs with.</summary>
    internal static DispatcherConfig Resolve(
        RippleConfig config,
        TelemetryHooks hooks,
        ILoggerAdapter logger,
        TimeProvider timeProvider,
        Func<double> random)
    {
        var batch = config.BatchOptions;
        var retry = config.RetryOptions;

        return new DispatcherConfig
        {
            ApiKey = config.ApiKey,
            Endpoint = config.Endpoint,
            ApiKeyHeader = config.ApiKeyHeader ?? DispatcherConfig.DefaultApiKeyHeader,
            BatchInterval = batch?.Interval ?? DispatcherConfig.DefaultBatchInterval,
            BatchSize = batch?.Size ?? DispatcherConfig.DefaultBatchSize,
            MaxPayloadSize = batch?.MaxPayloadSize ?? DispatcherConfig.DefaultMaxPayloadSize,
            RetryMaxAttempts = retry?.MaxAttempts ?? DispatcherConfig.DefaultMaxAttempts,
            RetryMinDelay = retry?.MinDelay ?? DispatcherConfig.DefaultMinDelay,
            RetryMaxDelay = retry?.MaxDelay ?? DispatcherConfig.DefaultMaxDelay,
            RetryBackoffFactor = retry?.BackoffFactor ?? DispatcherConfig.DefaultBackoffFactor,
            MaxBufferSize = config.MaxBufferSize ?? DispatcherConfig.DefaultMaxBufferSize,
            EventTtl = config.EventTtl,
            Logger = logger,
            Hooks = hooks,
            TimeProvider = timeProvider,
            Random = random,
        };
    }

    private static bool IsHttpsUrl(string endpoint) =>
        Uri.TryCreate(endpoint, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps && !string.IsNullOrEmpty(uri.Host);

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new ArgumentException(message);
        }
    }
}
