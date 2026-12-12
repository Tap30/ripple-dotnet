using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Time.Testing;
using Tapsi.Ripple.Telemetry;

namespace Tapsi.Ripple.Tests.Fakes;

/// <summary>A dispatcher wired to fakes and a fake clock, with the defaults of the TypeScript dispatcher tests.</summary>
internal sealed class DispatcherHarness : IDisposable
{
    internal const long StartMilliseconds = 1_700_000_000_000;

    private DispatcherHarness(Options options)
    {
        Time = new FakeTimeProvider(DateTimeOffset.FromUnixTimeMilliseconds(options.StartMilliseconds));
        Http = new FakeHttpAdapter();
        Storage = new FakeStorageAdapter();
        Logger = new FakeLogger();
        Recorder = new HookRecorder();

        var config = new DispatcherConfig
        {
            ApiKey = "key",
            ApiKeyHeader = options.ApiKeyHeader,
            Endpoint = "https://api.test.com/events",
            BatchInterval = options.Interval,
            BatchSize = options.Size,
            MaxPayloadSize = options.MaxPayloadSize,
            RetryMaxAttempts = options.MaxAttempts,
            RetryMinDelay = options.MinDelay,
            RetryMaxDelay = options.MaxDelay,
            RetryBackoffFactor = options.BackoffFactor,
            MaxBufferSize = options.MaxBufferSize,
            EventTtl = options.EventTtl,
            Logger = Logger,
            Hooks = options.Hooks ?? Recorder.Hooks,
            TimeProvider = Time,
            Random = () => 0,
        };

        Config = config;
        Dispatcher = new Dispatcher(config, Http, Storage);
    }

    internal FakeTimeProvider Time { get; }

    internal FakeHttpAdapter Http { get; }

    internal FakeStorageAdapter Storage { get; }

    internal FakeLogger Logger { get; }

    internal HookRecorder Recorder { get; }

    internal DispatcherConfig Config { get; }

    internal Dispatcher Dispatcher { get; }

    internal static DispatcherHarness Create(Action<Options>? configure = null)
    {
        var options = new Options();

        configure?.Invoke(options);

        return new DispatcherHarness(options);
    }

    /// <summary>Creates an event issued "now" on the fake clock, named like the TypeScript tests' <c>createEvent</c>.</summary>
    internal Event Event(string name, long? issuedAt = null) =>
        TestEvents.Create(name, issuedAt ?? Time.GetUtcNow().ToUnixTimeMilliseconds(), $"evt-{name}", "user-1", new { test = "data" });

    /// <summary>Enqueues an event and waits for any triggered flush and persistence to finish.</summary>
    internal async Task EnqueueAsync(Event value)
    {
        Dispatcher.Enqueue(value);
        await Dispatcher.DrainAsync();
    }

    /// <summary>
    /// Completes <paramref name="task"/> while advancing the fake clock past retry backoff delays. The step must be
    /// larger than the configured retry delay and smaller than the batch interval.
    /// </summary>
    internal async Task PumpAsync(Task task, TimeSpan? step = null)
    {
        var advance = step ?? TimeSpan.FromSeconds(2);

        for (var i = 0; i < 100_000 && !task.IsCompleted; i++)
        {
            await Task.Yield();

            if (!task.IsCompleted)
            {
                Time.Advance(advance);
            }
        }

        await task;
    }

    public void Dispose() => Dispatcher.Dispose();

    internal sealed class Options
    {
        internal long StartMilliseconds { get; set; } = DispatcherHarness.StartMilliseconds;

        internal string ApiKeyHeader { get; set; } = "X-API-Key";

        internal TimeSpan Interval { get; set; } = TimeSpan.FromMilliseconds(5000);

        internal int Size { get; set; } = 10;

        internal int MaxPayloadSize { get; set; } = 65536;

        internal int MaxAttempts { get; set; } = 3;

        internal TimeSpan MinDelay { get; set; } = TimeSpan.FromMilliseconds(1000);

        internal TimeSpan MaxDelay { get; set; } = TimeSpan.FromMilliseconds(360000);

        internal double BackoffFactor { get; set; } = 2;

        internal int MaxBufferSize { get; set; } = 50;

        internal TimeSpan? EventTtl { get; set; }

        internal TelemetryHooks? Hooks { get; set; }

        /// <summary>Uses a fixed 1 ms retry delay so a short pump step is enough.</summary>
        internal void FastRetry(int attempts)
        {
            MaxAttempts = attempts;
            MinDelay = TimeSpan.FromMilliseconds(1);
            MaxDelay = TimeSpan.FromMilliseconds(1);
            BackoffFactor = 1;
        }
    }
}
