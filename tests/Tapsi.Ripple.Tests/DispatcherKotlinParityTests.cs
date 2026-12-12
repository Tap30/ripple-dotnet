using System;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Tapsi.Ripple.Adapters;
using Tapsi.Ripple.Telemetry;
using Tapsi.Ripple.Tests.Fakes;
using Xunit;

namespace Tapsi.Ripple.Tests;

/// <summary>Ports of the Kotlin <c>DispatcherTest</c> cases that are not already covered by the TypeScript suite.</summary>
public class DispatcherKotlinParityTests
{
    private static string[] Names(Event[] events) => [.. events.Select(e => e.Name)];

    private static HttpResponse Status(int status) => new() { Status = status };

    private static TaskCompletionSource NewGate() => new(TaskCreationOptions.RunContinuationsAsynchronously);

    [RefFact("kt-dispatcher", 1)]
    public void ConfigRejectsImpossibleBufferAndBatchSizes()
    {
        static void AssertInvalid(Action<ConfigBuilder> configure)
        {
            var builder = new ConfigBuilder();

            configure(builder);

            Assert.Throws<ArgumentException>(() => ConfigValidator.Validate(builder.Build()));
        }

        AssertInvalid(c => c.Batch = new BatchOptions { Size = 0 });
        AssertInvalid(c => c.Batch = new BatchOptions { MaxPayloadSize = 0 });
        AssertInvalid(c => c.MaxBufferSize = 0);

        // The size relationship is enforced when the dispatcher is created.
        Assert.Throws<ArgumentException>(() => DispatcherHarness.Create(o =>
        {
            o.Size = 2;
            o.MaxBufferSize = 1;
        }));
    }

    [RefFact("kt-dispatcher", 2)]
    public void ConfigDefaultsAreUsable()
    {
        var config = new DispatcherConfig { ApiKey = "api-key", Endpoint = "https://example.test/events" };

        Assert.Equal(64 * 1024, config.MaxPayloadSize);
        Assert.Equal(50, config.MaxBufferSize);
        Assert.Null(config.EventTtl);
        Assert.Equal(3, config.RetryMaxAttempts);
        Assert.Equal(TimeSpan.FromSeconds(1), config.RetryMinDelay);
        Assert.Equal(TimeSpan.FromSeconds(360), config.RetryMaxDelay);
        Assert.Equal(2, config.RetryBackoffFactor);
        Assert.Equal("X-API-Key", config.ApiKeyHeader);
        Assert.Null(config.Hooks.OnFlush);
        Assert.Null(config.Hooks.OnEnqueue);
    }

    [RefFact("kt-dispatcher", 3)]
    public async Task FlushOnEmptyQueueAndFlushAfterDisposeAreNoOps()
    {
        using var h = DispatcherHarness.Create(o => o.Size = 1);

        await h.Dispatcher.FlushAsync();

        Assert.Equal(0, h.Dispatcher.BufferSize);

        h.Dispatcher.Dispose();
        await h.Dispatcher.FlushAsync();

        Assert.Equal(0, h.Http.CallCount);
    }

    [RefFact("kt-dispatcher", 4)]
    public async Task EnqueueBelowBatchSizePersistsSnapshotWithoutSendingImmediately()
    {
        using var h = DispatcherHarness.Create(o => o.Size = 2);

        await h.EnqueueAsync(h.Event("one"));

        Assert.NotEmpty(h.Storage.Saves);
        Assert.Equal(1, h.Dispatcher.BufferSize);
        Assert.Equal(0, h.Http.CallCount);
    }

    [RefFact("kt-dispatcher", 5)]
    public async Task BatchThresholdSendsEventsWithHeadersAndSuccessHook()
    {
        using var h = DispatcherHarness.Create(o =>
        {
            o.Size = 2;
            o.ApiKeyHeader = "X-Test-Key";
        });

        await h.EnqueueAsync(h.Event("one"));
        await h.EnqueueAsync(h.Event("two"));

        var request = Assert.Single(h.Http.Calls);

        Assert.Equal(["one", "two"], Names([.. request.Events]));
        Assert.Equal("key", request.Headers["X-Test-Key"]);
        Assert.Equal("application/json", request.Headers["Content-Type"]);
        Assert.Equal("X-Test-Key", request.ApiKeyHeader);
        Assert.Equal(new SendSuccessInfo(2, 200), Assert.Single(h.Recorder.SendSuccesses.Items));
        Assert.Equal(new FlushInfo(2, 1), Assert.Single(h.Recorder.Flushes.Items));
        Assert.Equal(0, h.Dispatcher.BufferSize);
    }

    [RefFact("kt-dispatcher", 6)]
    public async Task ForceFlushSendsPartialBatch()
    {
        using var h = DispatcherHarness.Create();

        await h.EnqueueAsync(h.Event("one"));
        await h.Dispatcher.FlushAsync();

        Assert.Equal(["one"], Names([.. Assert.Single(h.Http.Calls).Events]));
        Assert.Equal(0, h.Dispatcher.BufferSize);
    }

    [RefFact("kt-dispatcher", 7)]
    public async Task ScheduledFlushRunsAndALaterEnqueueBelowBatchSizeDoesNotSend()
    {
        using var h = DispatcherHarness.Create(o =>
        {
            o.Size = 2;
            o.Interval = TimeSpan.FromMilliseconds(20);
        });

        await h.EnqueueAsync(h.Event("one"));
        h.Time.Advance(TimeSpan.FromMilliseconds(20));
        await h.Dispatcher.DrainAsync();
        await h.EnqueueAsync(h.Event("two"));

        Assert.Equal(["one"], Names([.. Assert.Single(h.Http.Calls).Events]));
    }

    [RefFact("kt-dispatcher", 8)]
    public async Task AFlushWhileAnotherIsInProgressWaitsAndSendsNothingTwice()
    {
        using var h = DispatcherHarness.Create(o => o.Size = 1);
        var entered = NewGate();
        var release = NewGate();

        h.Http.EnqueueStep(async (_, _) =>
        {
            entered.TrySetResult();
            await release.Task;

            return Status(200);
        });

        h.Dispatcher.Enqueue(h.Event("one"));
        await entered.Task;

        // Serialized by the mutex (the contract), not skipped: the second flush waits for the first.
        var second = h.Dispatcher.FlushAsync();

        Assert.False(second.IsCompleted);

        release.SetResult();
        await second;
        await h.Dispatcher.DrainAsync();

        Assert.Equal(1, h.Http.CallCount);
        Assert.Equal(0, h.Dispatcher.BufferSize);
    }

    [RefFact("kt-dispatcher", 9)]
    public async Task ClientErrorDropsBatchWithoutRetry()
    {
        using var h = DispatcherHarness.Create(o => o.Size = 1);

        h.Http.EnqueueStatus(422);
        await h.EnqueueAsync(h.Event("bad"));

        Assert.Equal(1, h.Http.CallCount);
        Assert.Equal(new DropInfo(1, DropReason.ClientError), Assert.Single(h.Recorder.Drops.Items));
        Assert.Equal(0, h.Dispatcher.BufferSize);
    }

    [RefFact("kt-dispatcher", 10)]
    public async Task UnexpectedNonSuccessStatusDropsBatchAndPersistsEmptyQueue()
    {
        using var h = DispatcherHarness.Create(o => o.Size = 1);

        h.Http.EnqueueStatus(302);
        await h.EnqueueAsync(h.Event("redirect"));

        Assert.Equal(1, h.Http.CallCount);
        Assert.Equal(0, h.Dispatcher.BufferSize);
        Assert.Contains(h.Storage.Saves, saved => saved.Length == 0);
    }

    [RefFact("kt-dispatcher", 11)]
    public async Task ServerErrorRetriesThenSucceeds()
    {
        using var h = DispatcherHarness.Create(o => o.Size = 1);

        h.Http.EnqueueStatus(500, 204);
        h.Dispatcher.Enqueue(h.Event("retry"));
        await h.PumpAsync(h.Dispatcher.DrainAsync());

        Assert.Equal(2, h.Http.CallCount);
        Assert.Equal(1, h.Recorder.Retries.Count);
        Assert.Equal(0, h.Dispatcher.BufferSize);
    }

    [RefFact("kt-dispatcher", 12)]
    public async Task NetworkErrorRetriesThenSucceeds()
    {
        using var h = DispatcherHarness.Create(o => o.Size = 1);

        h.Http.EnqueueException(new InvalidOperationException("temporary"));
        h.Http.EnqueueStatus(200);
        h.Dispatcher.Enqueue(h.Event("retry-network"));
        await h.PumpAsync(h.Dispatcher.DrainAsync());

        Assert.Equal(2, h.Http.CallCount);
        Assert.Equal(1, h.Recorder.Retries.Count);
        Assert.Equal(0, h.Dispatcher.BufferSize);
    }

    [RefFact("kt-dispatcher", 13)]
    public async Task ServerErrorAtMaxRetriesRequeuesAndPersistsFailedBatchInFifoOrder()
    {
        using var h = DispatcherHarness.Create(o =>
        {
            o.Size = 2;
            o.FastRetry(1);
        });

        h.Http.Default = (_, _) => Task.FromResult(Status(503));
        h.Dispatcher.Enqueue(h.Event("one"));
        h.Dispatcher.Enqueue(h.Event("two"));
        await h.PumpAsync(h.Dispatcher.DrainAsync(), TimeSpan.FromMilliseconds(5));

        Assert.Equal(1, h.Recorder.SendFailures.Count);
        Assert.Equal(["one", "two"], Names(h.Storage.LastSave!));
        Assert.Equal(2, h.Dispatcher.BufferSize);
    }

    [RefFact("kt-dispatcher", 14)]
    public async Task PayloadSizeBoundaryRequeuesSentBatchPlusCurrentEventOnFailure()
    {
        using var h = DispatcherHarness.Create(o =>
        {
            o.Size = 10;
            o.MaxPayloadSize = 1;
            o.FastRetry(1);
        });

        h.Http.Default = (_, _) => Task.FromResult(Status(503));
        await h.EnqueueAsync(h.Event("one"));
        await h.EnqueueAsync(h.Event("two"));
        await h.PumpAsync(h.Dispatcher.FlushAsync(), TimeSpan.FromMilliseconds(5));

        Assert.Equal(1, h.Recorder.SendFailures.Count);
        Assert.Equal(["one", "two"], Names(h.Storage.LastSave!));
        Assert.Equal(2, h.Dispatcher.BufferSize);
    }

    [RefFact("kt-dispatcher", 15)]
    public async Task NetworkErrorAtMaxRetriesRequeuesAndReportsFailure()
    {
        using var h = DispatcherHarness.Create(o =>
        {
            o.Size = 1;
            o.FastRetry(1);
        });

        h.Http.Default = (_, _) => Task.FromException<HttpResponse>(new HttpRequestException("offline"));
        h.Dispatcher.Enqueue(h.Event("offline"));
        await h.PumpAsync(h.Dispatcher.DrainAsync(), TimeSpan.FromMilliseconds(5));

        Assert.Equal("offline", Assert.Single(h.Recorder.SendFailures.Items).Error);
        Assert.Equal(1, h.Dispatcher.BufferSize);
    }

    [RefFact("kt-dispatcher", 16)]
    public async Task NetworkErrorWithoutMessageReportsExceptionTypeName()
    {
        using var h = DispatcherHarness.Create(o =>
        {
            o.Size = 1;
            o.FastRetry(1);
        });

        h.Http.Default = (_, _) => Task.FromException<HttpResponse>(new SilentException());
        h.Dispatcher.Enqueue(h.Event("offline"));
        await h.PumpAsync(h.Dispatcher.DrainAsync(), TimeSpan.FromMilliseconds(5));

        Assert.Equal(nameof(SilentException), Assert.Single(h.Recorder.SendFailures.Items).Error);
    }

    [RefFact("kt-dispatcher", 17)]
    public async Task CancelledRetryWaitRequeuesWithoutRetryingAgain()
    {
        using var h = DispatcherHarness.Create(o =>
        {
            o.MaxAttempts = 2;
        });
        using var source = new CancellationTokenSource();

        h.Http.Default = (_, _) => Task.FromResult(Status(500));
        await h.EnqueueAsync(h.Event("interrupted"));

        var flush = h.Dispatcher.FlushAsync(source.Token);

        Assert.False(flush.IsCompleted);

        await source.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => flush);
        Assert.Equal(1, h.Http.CallCount);
        Assert.Equal(1, h.Dispatcher.BufferSize);
    }

    [RefFact("kt-dispatcher", 18)]
    public async Task EventSamplerDropsSampledOutEvents()
    {
        var recorder = new HookRecorder();
        using var h = ClientHarness.Create(c =>
        {
            c.Sampler = _ => false;
            c.Hooks = recorder.Hooks;
        });

        await h.Client.InitAsync();
        h.Client.Track("sampled");
        await h.DrainAsync();

        Assert.Equal(0, h.Http.CallCount);
        Assert.Empty(h.Storage.Saves);
        Assert.Equal(0, recorder.Drops.Count);
    }

    [RefFact("kt-dispatcher", 19)]
    public async Task EnqueueHookReceivesBufferSize()
    {
        using var h = DispatcherHarness.Create(o => o.Size = 10);

        await h.EnqueueAsync(h.Event("one"));
        await h.EnqueueAsync(h.Event("two"));

        Assert.Equal([new EnqueueInfo(1), new EnqueueInfo(2)], h.Recorder.Enqueues.Items);
    }

    [RefFact("kt-dispatcher", 20)]
    public async Task ExpiredEventsAreDroppedBeforeSend()
    {
        using var h = DispatcherHarness.Create(o =>
        {
            o.Size = 1;
            o.EventTtl = TimeSpan.FromMilliseconds(1);
        });

        h.Dispatcher.Enqueue(h.Event("old", h.Time.GetUtcNow().ToUnixTimeMilliseconds() - 10_000));
        await h.Dispatcher.FlushAsync();
        await h.Dispatcher.DrainAsync();

        Assert.Equal(new DropInfo(1, DropReason.Expired), Assert.Single(h.Recorder.Drops.Items));
        Assert.Equal(0, h.Http.CallCount);
        Assert.Equal(0, h.Dispatcher.BufferSize);
    }

    [RefFact("kt-dispatcher", 21)]
    public async Task BufferFullEvictsTheOldestEventsSilently()
    {
        using var h = DispatcherHarness.Create(o =>
        {
            o.Size = 3;
            o.MaxBufferSize = 3;
        });
        var entered = NewGate();
        var release = NewGate();

        h.Http.EnqueueStep(async (_, _) =>
        {
            entered.TrySetResult();
            await release.Task;

            return Status(200);
        });

        h.Dispatcher.Enqueue(h.Event("one"));
        h.Dispatcher.Enqueue(h.Event("two"));
        h.Dispatcher.Enqueue(h.Event("three"));
        await entered.Task;

        foreach (var name in new[] { "four", "five", "six", "seven" })
        {
            h.Dispatcher.Enqueue(h.Event(name));
        }

        Assert.Equal(3, h.Dispatcher.BufferSize);

        release.SetResult();
        await h.Dispatcher.DrainAsync();

        // Kotlin reports a BUFFER_FULL drop; TypeScript and the spec evict silently, so no hook fires here.
        Assert.Equal(0, h.Recorder.Drops.Count);
        Assert.Equal(["one", "two", "three"], Names([.. h.Http.Calls[0].Events]));
        Assert.Equal(["five", "six", "seven"], Names([.. h.Http.Calls[1].Events]));
    }

    [RefFact("kt-dispatcher", 22)]
    public async Task FailedRequeueTrimsExistingBufferWhenFull()
    {
        using var h = DispatcherHarness.Create(o =>
        {
            o.Size = 1;
            o.MaxBufferSize = 1;
            o.MaxAttempts = 0;
        });
        var entered = NewGate();
        var release = NewGate();

        h.Http.EnqueueStep(async (_, _) =>
        {
            entered.TrySetResult();
            await release.Task;

            return Status(503);
        });
        h.Http.Default = (_, _) => Task.FromResult(Status(503));

        h.Dispatcher.Enqueue(h.Event("one"));
        await entered.Task;
        h.Dispatcher.Enqueue(h.Event("two"));

        release.SetResult();
        await h.Dispatcher.DrainAsync();

        // The failed batch is re-queued ahead of the buffer, then trimmed to the newest event.
        Assert.Equal(1, h.Dispatcher.BufferSize);
        Assert.Equal(["two"], Names(h.Storage.LastSave!));
        Assert.Equal(0, h.Recorder.Drops.Count);
    }

    [RefFact("kt-dispatcher", 23)]
    public async Task RestoreLoadsPersistedEventsAndCapsToBufferSize()
    {
        using var h = DispatcherHarness.Create(o =>
        {
            o.Size = 2;
            o.MaxBufferSize = 2;
        });

        h.Storage.Stored = [h.Event("one"), h.Event("two"), h.Event("three")];
        await h.Dispatcher.RestoreAsync();

        Assert.Equal(2, h.Dispatcher.BufferSize);
    }

    [RefFact("kt-dispatcher", 24)]
    public async Task RestoreLogsAndKeepsEmptyQueueWhenStorageLoadFails()
    {
        using var h = DispatcherHarness.Create();

        h.Storage.LoadError = new InvalidOperationException("boom");
        await h.Dispatcher.RestoreAsync();

        Assert.Equal(0, h.Dispatcher.BufferSize);
        Assert.True(h.Logger.Has(LogLevel.Error, "Failed to restore events from storage"));
    }

    [RefFact("kt-dispatcher", 25)]
    public async Task DisposeClearsTheBufferAndIgnoresLaterEnqueue()
    {
        using var h = DispatcherHarness.Create();

        await h.EnqueueAsync(h.Event("queued"));

        // The contract (and TypeScript) clear the buffer on dispose instead of persisting it: the snapshot
        // taken when the event was enqueued is what storage keeps.
        Assert.Equal(["queued"], Names(h.Storage.LastSave!));

        var saves = h.Storage.Saves.Count;

        h.Dispatcher.Dispose();
        await h.EnqueueAsync(h.Event("ignored"));

        Assert.Equal(0, h.Dispatcher.BufferSize);
        Assert.Equal(saves, h.Storage.Saves.Count);
    }

    [RefFact("kt-dispatcher", 26)]
    public async Task DisposeIsIdempotent()
    {
        using var h = DispatcherHarness.Create();

        await h.EnqueueAsync(h.Event("queued"));
        h.Dispatcher.Dispose();
        h.Dispatcher.Dispose();
        await h.Dispatcher.DrainAsync();

        Assert.Equal(0, h.Dispatcher.BufferSize);
        Assert.True(h.Storage.CloseCount >= 1);
    }

    [RefFact("kt-dispatcher", 27)]
    public async Task DisposeLogsStorageCloseFailure()
    {
        using var h = DispatcherHarness.Create();

        h.Storage.CloseError = new InvalidOperationException("close failed");
        h.Dispatcher.Dispose();
        await h.Dispatcher.DrainAsync();

        Assert.True(h.Logger.Has(LogLevel.Error, "Failed to close storage"));
    }

    [RefFact("kt-dispatcher", 28)]
    public async Task AsyncBufferPersistenceLogsStorageSaveFailure()
    {
        using var h = DispatcherHarness.Create();

        h.Storage.SaveError = new InvalidOperationException("disk full");
        await h.EnqueueAsync(h.Event("queued"));

        Assert.True(h.Logger.Has(LogLevel.Error, "Failed to persist events to storage"));
    }

    [RefFact("kt-dispatcher", 29)]
    public async Task StorageSaveFailureWithoutMessageLogsExceptionTypeName()
    {
        using var h = DispatcherHarness.Create();

        h.Storage.SaveError = new SilentException();
        await h.EnqueueAsync(h.Event("queued"));

        var entry = Assert.Single(h.Logger.Entries, e => e.Message == "Failed to persist events to storage");

        Assert.Contains(nameof(SilentException), entry.Args);
    }
}
