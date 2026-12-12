using System;
using Tapsi.Ripple.Telemetry;
using Tapsi.Ripple.Tests.Fakes;
using Xunit;

namespace Tapsi.Ripple.Tests;

public class ConfigValidationTests
{
    private static void AssertRejected(Action<ConfigBuilder> configure, string message)
    {
        var builder = new ConfigBuilder();

        configure(builder);

        var error = Assert.Throws<ArgumentException>(() => new RippleClient(builder.Build()));

        Assert.Equal(message, error.Message);
    }

    private static DispatcherConfig Resolve(RippleConfig config) =>
        ConfigValidator.Resolve(config, new TelemetryHooks(), new Tapsi.Ripple.Adapters.NoOpLoggerAdapter(), TimeProvider.System, () => 0);

    [RefFact("client", 1)]
    public void ThrowsErrorIfStorageAdapterIsMissing() =>
        AssertRejected(c => c.Storage = null!, "`storageAdapter` must be provided in `config`.");

    [RefFact("client", 2)]
    public void ThrowsErrorIfApiKeyIsMissing() =>
        AssertRejected(c => c.ApiKey = string.Empty, "`apiKey` must be provided in `config`.");

    [RefFact("client", 3)]
    public void ThrowsErrorIfEndpointIsMissing() =>
        AssertRejected(c => c.Endpoint = string.Empty, "`endpoint` must be provided in `config`.");

    [RefFact("client", 4)]
    public void ThrowsErrorIfBatchIntervalIsZero() =>
        AssertRejected(c => c.Batch = new BatchOptions { Interval = TimeSpan.Zero }, "`batchOptions.interval` must be a positive number.");

    [RefFact("client", 5)]
    public void ThrowsErrorIfBatchIntervalIsNegative() =>
        AssertRejected(c => c.Batch = new BatchOptions { Interval = TimeSpan.FromMilliseconds(-1) }, "`batchOptions.interval` must be a positive number.");

    [RefFact("client", 6)]
    public void ThrowsErrorIfBatchSizeIsZero() =>
        AssertRejected(c => c.Batch = new BatchOptions { Size = 0 }, "`batchOptions.size` must be a positive number.");

    [RefFact("client", 7)]
    public void ThrowsErrorIfBatchSizeIsNegative() =>
        AssertRejected(c => c.Batch = new BatchOptions { Size = -1 }, "`batchOptions.size` must be a positive number.");

    [RefFact("client", 8)]
    public void ThrowsErrorIfBatchMaxPayloadSizeIsZero() =>
        AssertRejected(c => c.Batch = new BatchOptions { MaxPayloadSize = 0 }, "`batchOptions.maxPayloadSize` must be a positive number.");

    [RefFact("client", 9)]
    public void ThrowsErrorIfRetryMaxAttemptsIsNegative() =>
        AssertRejected(c => c.Retry = new RetryOptions { MaxAttempts = -1 }, "`retryOptions.maxAttempts` must be a non-negative number.");

    [RefFact("client", 10)]
    public void ThrowsErrorIfRetryMinDelayIsZero() =>
        AssertRejected(c => c.Retry = new RetryOptions { MinDelay = TimeSpan.Zero }, "`retryOptions.minDelay` must be a positive number.");

    [RefFact("client", 11)]
    public void ThrowsErrorIfRetryMaxDelayIsZero() =>
        AssertRejected(c => c.Retry = new RetryOptions { MaxDelay = TimeSpan.Zero }, "`retryOptions.maxDelay` must be a positive number.");

    [RefFact("client", 12)]
    public void ThrowsErrorIfRetryBackoffFactorIsZero() =>
        AssertRejected(c => c.Retry = new RetryOptions { BackoffFactor = 0 }, "`retryOptions.backoffFactor` must be a positive number.");

    [RefFact("client", 13)]
    public void ThrowsErrorIfMaxBufferSizeIsZero() =>
        AssertRejected(c => c.MaxBufferSize = 0, "`maxBufferSize` must be a positive number.");

    [RefFact("client", 14)]
    public void ThrowsErrorIfMaxBufferSizeIsNegative() =>
        AssertRejected(c => c.MaxBufferSize = -1, "`maxBufferSize` must be a positive number.");

    [RefFact("kt-config", 1)]
    public void ResolvesDefaultsWhenBatchAndRetryOptionsAreAbsent()
    {
        var resolved = Resolve(new ConfigBuilder { Batch = new BatchOptions(), Retry = new RetryOptions() }.Build());

        Assert.Equal(TimeSpan.FromSeconds(10), resolved.BatchInterval);
        Assert.Equal(10, resolved.BatchSize);
        Assert.Equal(65_536, resolved.MaxPayloadSize);
        Assert.Equal(3, resolved.RetryMaxAttempts);
        Assert.Equal(TimeSpan.FromSeconds(1), resolved.RetryMinDelay);
        Assert.Equal(TimeSpan.FromSeconds(360), resolved.RetryMaxDelay);
        Assert.Equal(2, resolved.RetryBackoffFactor);
        Assert.Equal(50, resolved.MaxBufferSize);
        Assert.Equal("X-API-Key", resolved.ApiKeyHeader);
        Assert.Null(resolved.EventTtl);
    }

    [RefFact("kt-config", 2)]
    public void ResolvesConfiguredOptionsBeforeDefaults()
    {
        var resolved = Resolve(new ConfigBuilder
        {
            Batch = new BatchOptions { Interval = TimeSpan.FromMilliseconds(456), Size = 3, MaxPayloadSize = 99 },
            Retry = new RetryOptions { MaxAttempts = 2, MinDelay = TimeSpan.FromMilliseconds(5), MaxDelay = TimeSpan.FromMilliseconds(50), BackoffFactor = 3 },
            MaxBufferSize = 7,
            EventTtl = TimeSpan.FromMinutes(1),
            ApiKeyHeader = "Authorization",
        }.Build());

        Assert.Equal(TimeSpan.FromMilliseconds(456), resolved.BatchInterval);
        Assert.Equal(3, resolved.BatchSize);
        Assert.Equal(99, resolved.MaxPayloadSize);
        Assert.Equal(2, resolved.RetryMaxAttempts);
        Assert.Equal(TimeSpan.FromMilliseconds(5), resolved.RetryMinDelay);
        Assert.Equal(TimeSpan.FromMilliseconds(50), resolved.RetryMaxDelay);
        Assert.Equal(3, resolved.RetryBackoffFactor);
        Assert.Equal(7, resolved.MaxBufferSize);
        Assert.Equal(TimeSpan.FromMinutes(1), resolved.EventTtl);
        Assert.Equal("Authorization", resolved.ApiKeyHeader);
    }

    [RefFact("kt-config", 3)]
    public void RejectsInvalidRequiredValues()
    {
        AssertRejected(c => c.ApiKey = string.Empty, "`apiKey` must be provided in `config`.");
        AssertRejected(c => c.Endpoint = string.Empty, "`endpoint` must be provided in `config`.");
    }

    [RefFact("kt-config", 4)]
    public void RejectsInvalidBatchRetryAndBufferValues()
    {
        AssertRejected(c => c.Batch = new BatchOptions { Interval = TimeSpan.Zero }, "`batchOptions.interval` must be a positive number.");
        AssertRejected(c => c.Batch = new BatchOptions { Size = 0 }, "`batchOptions.size` must be a positive number.");
        AssertRejected(c => c.Batch = new BatchOptions { MaxPayloadSize = 0 }, "`batchOptions.maxPayloadSize` must be a positive number.");
        AssertRejected(c => c.Retry = new RetryOptions { MaxAttempts = -1 }, "`retryOptions.maxAttempts` must be a non-negative number.");
        AssertRejected(c => c.Retry = new RetryOptions { MinDelay = TimeSpan.Zero }, "`retryOptions.minDelay` must be a positive number.");
        AssertRejected(c => c.Retry = new RetryOptions { MaxDelay = TimeSpan.Zero }, "`retryOptions.maxDelay` must be a positive number.");
        AssertRejected(c => c.Retry = new RetryOptions { BackoffFactor = 0 }, "`retryOptions.backoffFactor` must be a positive number.");
        AssertRejected(c => c.MaxBufferSize = 0, "`maxBufferSize` must be a positive number.");
    }

    [Theory]
    [InlineData("http://api.test.com/events")]
    [InlineData("ftp://api.test.com/events")]
    [InlineData("not a url")]
    [InlineData("/relative/path")]
    public void ThrowsErrorIfEndpointIsNotHttps(string endpoint) =>
        AssertRejected(c => c.Endpoint = endpoint, "`endpoint` must be a valid HTTPS URL.");

    [Fact]
    public void AcceptsAnHttpsEndpointWithQueryString()
    {
        using var client = new RippleClient(new ConfigBuilder { Endpoint = "https://api.test.com/events?foo=bar&baz=qux" }.Build());

        Assert.NotNull(client);
    }

    [Fact]
    public void ThrowsErrorIfEventTtlIsNegative() =>
        AssertRejected(c => c.EventTtl = TimeSpan.FromMilliseconds(-1), "`eventTtl` must be a non-negative number.");

    [Fact]
    public void AcceptsZeroRetriesAndZeroTtl()
    {
        using var client = new RippleClient(new ConfigBuilder
        {
            Retry = new RetryOptions { MaxAttempts = 0 },
            EventTtl = TimeSpan.Zero,
        }.Build());

        Assert.NotNull(client);
    }

    [Fact]
    public void ThrowsErrorIfTelemetryFlushIntervalIsNotPositive() =>
        AssertRejected(
            c => c.Telemetry = new TelemetryOptions { Endpoint = "https://telemetry.test.com", FlushInterval = TimeSpan.Zero },
            "`telemetryOptions.flushInterval` must be a positive number.");

    [Fact]
    public void ThrowsErrorIfMaxBufferSizeIsSmallerThanBatchSize()
    {
        var builder = new ConfigBuilder { MaxBufferSize = 5, Batch = new BatchOptions { Size = 10 } };

        var error = Assert.Throws<ArgumentException>(() => new RippleClient(builder.Build()));

        Assert.StartsWith("Invalid configuration: maxBufferSize (5) must be >= batchOptions.size (10).", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ThrowsOnANullConfig() =>
        Assert.Throws<ArgumentNullException>(() => new RippleClient(null!));
}
