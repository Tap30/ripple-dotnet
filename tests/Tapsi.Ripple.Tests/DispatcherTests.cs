using System;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using Tapsi.Ripple.Adapters;
using Tapsi.Ripple.Telemetry;
using Tapsi.Ripple.Tests.Fakes;
using Xunit;

namespace Tapsi.Ripple.Tests;

public class DispatcherTests
{
    private static string[] Names(Event[] events) => [.. events.Select(e => e.Name)];

    private static string[] SentNames(DispatcherHarness h) => [.. h.Http.Calls.SelectMany(call => call.Events).Select(e => e.Name)];

    [RefFact("dispatcher", 1)]
    public void ThrowsWhenMaxBufferSizeIsLessThanBatchSize()
    {
        var error = Assert.Throws<ArgumentException>(() => DispatcherHarness.Create(o =>
        {
            o.Size = 100;
            o.MaxBufferSize = 50;
        }));

        Assert.Contains("maxBufferSize", error.Message, StringComparison.Ordinal);
    }

    [RefFact("dispatcher", 2)]
    public void DoesNotThrowWhenMaxBufferSizeIsAtLeastBatchSize()
    {
        using var harness = DispatcherHarness.Create(o => o.MaxBufferSize = 10);

        Assert.NotNull(harness.Dispatcher);
    }

    [RefFact("dispatcher", 3)]
    public async Task PersistsBufferToStorage()
    {
        using var h = DispatcherHarness.Create();

        await h.EnqueueAsync(h.Event("e1"));

        Assert.Equal(["e1"], Names(h.Storage.LastSave!));
    }

    [RefFact("dispatcher", 4)]
    public async Task TriggersAutoFlushWhenBatchSizeReached()
    {
        using var h = DispatcherHarness.Create(o => o.Size = 2);

        await h.EnqueueAsync(h.Event("e1"));
        await h.EnqueueAsync(h.Event("e2"));

        var call = Assert.Single(h.Http.Calls);

        Assert.Equal(["e1", "e2"], Names([.. call.Events]));
    }

    [RefFact("dispatcher", 5)]
    public async Task SchedulesFlushWhenBatchSizeNotReached()
    {
        using var h = DispatcherHarness.Create(o => o.Interval = TimeSpan.FromMilliseconds(100));

        await h.EnqueueAsync(h.Event("e1"));
        Assert.Equal(0, h.Http.CallCount);

        h.Time.Advance(TimeSpan.FromMilliseconds(100));
        await h.Dispatcher.DrainAsync();

        Assert.Equal(1, h.Http.CallCount);
    }

    [RefFact("dispatcher", 6)]
    public async Task DoesNotEnqueueAfterDisposal()
    {
        using var h = DispatcherHarness.Create();

        h.Dispatcher.Dispose();
        await h.EnqueueAsync(h.Event("e1"));

        Assert.True(h.Logger.Has(LogLevel.Warn, "Cannot enqueue event: Dispatcher has been disposed"));
        Assert.Empty(h.Storage.Saves);
    }

    [RefFact("dispatcher", 7)]
    public async Task FiresOnEnqueueHook()
    {
        using var h = DispatcherHarness.Create();

        await h.EnqueueAsync(h.Event("e1"));

        Assert.Equal([new EnqueueInfo(1)], h.Recorder.Enqueues.Items);
    }

    [RefFact("dispatcher", 8)]
    public async Task SendsEventsAndPersistsEmptyBufferOnSuccess()
    {
        using var h = DispatcherHarness.Create();

        await h.EnqueueAsync(h.Event("e1"));
        await h.Dispatcher.FlushAsync();

        Assert.Equal(1, h.Http.CallCount);
        Assert.Empty(h.Storage.LastSave!);
    }

    [RefFact("dispatcher", 9)]
    public async Task DoesNothingWhenBufferIsEmpty()
    {
        using var h = DispatcherHarness.Create();

        await h.Dispatcher.FlushAsync();

        Assert.Equal(0, h.Http.CallCount);
    }

    [RefFact("dispatcher", 10)]
    public async Task SerializesConcurrentFlushCallsViaMutex()
    {
        using var h = DispatcherHarness.Create();

        await h.EnqueueAsync(h.Event("e1"));
        await Task.WhenAll(h.Dispatcher.FlushAsync(), h.Dispatcher.FlushAsync());

        Assert.Equal(1, h.Http.CallCount);
    }

    [RefFact("dispatcher", 11)]
    public async Task SplitsIntoMultipleBatchesWhenBufferExceedsBatchSize()
    {
        using var h = DispatcherHarness.Create(o => o.Size = 2);

        await h.EnqueueAsync(h.Event("e1"));
        await h.EnqueueAsync(h.Event("e2"));
        await h.EnqueueAsync(h.Event("e3"));
        await h.EnqueueAsync(h.Event("e4"));
        await h.EnqueueAsync(h.Event("e5"));
        await h.Dispatcher.FlushAsync();

        Assert.Equal(3, h.Http.CallCount);
        Assert.Equal(["e1", "e2", "e3", "e4", "e5"], SentNames(h));
    }

    [RefFact("dispatcher", 12)]
    public async Task SplitsBatchWhenMaxPayloadSizeExceeded()
    {
        using var h = DispatcherHarness.Create(o =>
        {
            o.Size = 50;
            o.MaxPayloadSize = 1;
        });

        await h.EnqueueAsync(h.Event("e1"));
        await h.EnqueueAsync(h.Event("e2"));
        await h.Dispatcher.FlushAsync();

        // Each event exceeds 1 byte, so each goes in its own batch.
        Assert.Equal(2, h.Http.CallCount);
    }

    [RefFact("dispatcher", 13)]
    public async Task RequeuesFailedBatchAndRemainingEventsOnMidFlushFailure()
    {
        using var h = DispatcherHarness.Create(o =>
        {
            o.Size = 2;
            o.MaxAttempts = 0;
        });

        await h.EnqueueAsync(h.Event("e1"));
        await h.Dispatcher.FlushAsync();
        h.Http.Default = (_, _) => Task.FromResult(new HttpResponse { Status = 500 });

        await h.EnqueueAsync(h.Event("e2"));
        await h.EnqueueAsync(h.Event("e3"));
        await h.EnqueueAsync(h.Event("e4"));

        Assert.Equal(["e2", "e3", "e4"], Names(h.Storage.LastSave!));
    }

    [RefFact("dispatcher", 14)]
    public async Task RequeuesTrailingBatchOnFailure()
    {
        using var h = DispatcherHarness.Create(o => o.MaxAttempts = 0);

        h.Http.Default = (_, _) => Task.FromResult(new HttpResponse { Status = 500 });
        await h.EnqueueAsync(h.Event("e1"));
        await h.Dispatcher.FlushAsync();

        Assert.Equal(["e1"], Names(h.Storage.LastSave!));
    }

    [RefFact("dispatcher", 15)]
    public async Task FiltersExpiredEventsByTtl()
    {
        using var h = DispatcherHarness.Create(o =>
        {
            o.StartMilliseconds = 10_000;
            o.EventTtl = TimeSpan.FromMilliseconds(5000);
        });

        await h.EnqueueAsync(h.Event("old", 3000));
        await h.EnqueueAsync(h.Event("new", 8000));
        await h.Dispatcher.FlushAsync();

        Assert.Equal(["new"], SentNames(h));
    }

    [Fact]
    public async Task ZeroTtlDisablesExpiry()
    {
        using var h = DispatcherHarness.Create(o =>
        {
            o.Size = 100;
            o.MaxBufferSize = 100;
            o.EventTtl = TimeSpan.Zero;
        });

        h.Dispatcher.Enqueue(h.Event("old", h.Time.GetUtcNow().ToUnixTimeMilliseconds() - 10_000));
        await h.Dispatcher.FlushAsync(TestContext.Current.CancellationToken);
        await h.Dispatcher.DrainAsync();

        Assert.Equal(["old"], SentNames(h));
        Assert.Empty(h.Recorder.Drops.Items);
    }

    [RefFact("dispatcher", 16)]
    public async Task DoesNotSendWhenAllEventsExpired()
    {
        using var h = DispatcherHarness.Create(o =>
        {
            o.StartMilliseconds = 10_000;
            o.EventTtl = TimeSpan.FromMilliseconds(1000);
        });

        await h.EnqueueAsync(h.Event("old", 1000));
        await h.Dispatcher.FlushAsync();

        Assert.Equal(0, h.Http.CallCount);
        Assert.Equal([new DropInfo(1, DropReason.Expired)], h.Recorder.Drops.Items);
    }

    [RefFact("dispatcher", 17)]
    public async Task FiresOnFlushHookWithCorrectCounts()
    {
        using var h = DispatcherHarness.Create();

        await h.EnqueueAsync(h.Event("e1"));
        await h.EnqueueAsync(h.Event("e2"));
        await h.Dispatcher.FlushAsync();

        Assert.Equal([new FlushInfo(2, 1)], h.Recorder.Flushes.Items);
    }

    [RefFact("dispatcher", 18)]
    public async Task CancelsScheduledTimerOnManualFlush()
    {
        using var h = DispatcherHarness.Create(o => o.Interval = TimeSpan.FromMilliseconds(1000));

        await h.EnqueueAsync(h.Event("e1"));
        await h.Dispatcher.FlushAsync();
        h.Time.Advance(TimeSpan.FromMilliseconds(1000));
        await h.Dispatcher.DrainAsync();

        // Only one send (from the manual flush), not a second from the timer.
        Assert.Equal(1, h.Http.CallCount);
    }

    [RefFact("dispatcher", 19)]
    public async Task RetriesOn5xxAndSucceeds()
    {
        using var h = DispatcherHarness.Create();

        h.Http.EnqueueStatus(500, 200);
        await h.EnqueueAsync(h.Event("e1"));
        await h.PumpAsync(h.Dispatcher.FlushAsync());

        Assert.Equal(2, h.Http.CallCount);
    }

    [RefFact("dispatcher", 20)]
    public async Task RetriesOnNetworkErrorAndSucceeds()
    {
        using var h = DispatcherHarness.Create();

        h.Http.EnqueueException(new HttpRequestException("Network"));
        h.Http.EnqueueStatus(200);
        await h.EnqueueAsync(h.Event("e1"));
        await h.PumpAsync(h.Dispatcher.FlushAsync());

        Assert.Equal(2, h.Http.CallCount);
    }

    [RefFact("dispatcher", 21)]
    public async Task RetriesOnAnExceptionWithoutAMessage()
    {
        using var h = DispatcherHarness.Create();

        h.Http.EnqueueException(new SilentException());
        h.Http.EnqueueStatus(200);
        await h.EnqueueAsync(h.Event("e1"));
        await h.PumpAsync(h.Dispatcher.FlushAsync());

        Assert.Equal(2, h.Http.CallCount);
    }

    [RefFact("dispatcher", 22)]
    public async Task RequeuesAfterMaxRetriesExhausted5xx()
    {
        using var h = DispatcherHarness.Create(o => o.FastRetry(1));

        h.Http.Default = (_, _) => Task.FromResult(new HttpResponse { Status = 500 });
        await h.EnqueueAsync(h.Event("e1"));
        await h.PumpAsync(h.Dispatcher.FlushAsync(), TimeSpan.FromMilliseconds(5));

        Assert.Equal(2, h.Http.CallCount); // initial + 1 retry
        Assert.Equal(1, h.Recorder.SendFailures.Count);
        Assert.Equal(["e1"], Names(h.Storage.LastSave!));
    }

    [RefFact("dispatcher", 23)]
    public async Task RequeuesAfterMaxRetriesExhaustedNetworkError()
    {
        using var h = DispatcherHarness.Create(o => o.FastRetry(1));

        h.Http.Default = (_, _) => Task.FromException<HttpResponse>(new HttpRequestException("Network"));
        await h.EnqueueAsync(h.Event("e1"));
        await h.PumpAsync(h.Dispatcher.FlushAsync(), TimeSpan.FromMilliseconds(5));

        Assert.Equal(2, h.Http.CallCount);
        Assert.True(h.Logger.Has(LogLevel.Error, "Network error, max retries reached"));
    }

    [RefFact("dispatcher", 24)]
    public async Task DropsEventsOn4xxWithoutRetry()
    {
        using var h = DispatcherHarness.Create();

        h.Http.Default = (_, _) => Task.FromResult(new HttpResponse { Status = 400 });
        await h.EnqueueAsync(h.Event("e1"));
        await h.Dispatcher.FlushAsync();

        Assert.Equal(1, h.Http.CallCount);
        Assert.Equal([new DropInfo(1, DropReason.ClientError)], h.Recorder.Drops.Items);
    }

    [RefFact("dispatcher", 25)]
    public async Task DropsEventsOnUnexpectedStatus3xx()
    {
        using var h = DispatcherHarness.Create();

        h.Http.Default = (_, _) => Task.FromResult(new HttpResponse { Status = 301 });
        await h.EnqueueAsync(h.Event("e1"));
        await h.Dispatcher.FlushAsync();

        Assert.Equal(1, h.Http.CallCount);
        Assert.True(h.Logger.Has(LogLevel.Warn, "Unexpected status code, dropping events"));
        Assert.Empty(h.Storage.LastSave!);
    }

    [RefFact("dispatcher", 26)]
    public async Task FiresOnSendSuccessHook()
    {
        using var h = DispatcherHarness.Create();

        await h.EnqueueAsync(h.Event("e1"));
        await h.Dispatcher.FlushAsync();

        Assert.Equal([new SendSuccessInfo(1, 200)], h.Recorder.SendSuccesses.Items);
    }

    [RefFact("dispatcher", 27)]
    public async Task FiresOnRetryHookWithBackoffDelay()
    {
        using var h = DispatcherHarness.Create();

        h.Http.EnqueueStatus(500, 200);
        await h.EnqueueAsync(h.Event("e1"));
        await h.PumpAsync(h.Dispatcher.FlushAsync());

        // Jitter is pinned to 0, so the first retry waits exactly minDelay.
        Assert.Equal([new RetryInfo(1, 1000)], h.Recorder.Retries.Items);
    }

    [RefFact("dispatcher", 28)]
    public async Task EnqueueDuringFlushLosesNoData()
    {
        using var h = DispatcherHarness.Create(o => o.Size = 2);
        var sends = 0;

        h.Http.Default = (_, _) =>
        {
            if (Interlocked_Increment(ref sends) == 1)
            {
                // During the first send, enqueue another event.
                h.Dispatcher.Enqueue(h.Event("mid-flush"));
            }

            return Task.FromResult(new HttpResponse { Status = 200 });
        };

        await h.EnqueueAsync(h.Event("e1"));
        await h.Dispatcher.FlushAsync();

        Assert.Contains("e1", SentNames(h));

        // "mid-flush" was enqueued after the buffer drained; it stays buffered until the next flush.
        await h.Dispatcher.FlushAsync();

        Assert.Contains("mid-flush", SentNames(h));

        static int Interlocked_Increment(ref int value) => System.Threading.Interlocked.Increment(ref value);
    }

    [RefFact("dispatcher", 29)]
    public async Task EnqueueAfterFlushPreservesNewEventInStorage()
    {
        using var h = DispatcherHarness.Create();

        await h.EnqueueAsync(h.Event("e1"));
        await h.Dispatcher.FlushAsync();
        await h.EnqueueAsync(h.Event("e2"));

        Assert.Equal(["e2"], Names(h.Storage.LastSave!));
    }

    [RefFact("dispatcher", 30)]
    public async Task LoadsPersistedEventsAndSchedulesFlush()
    {
        using var h = DispatcherHarness.Create(o => o.Interval = TimeSpan.FromMilliseconds(100));

        h.Storage.Stored = [h.Event("e1"), h.Event("e2")];
        await h.Dispatcher.RestoreAsync();
        h.Time.Advance(TimeSpan.FromMilliseconds(100));
        await h.Dispatcher.DrainAsync();

        Assert.Contains("e1", SentNames(h));
    }

    [RefFact("dispatcher", 31)]
    public async Task HandlesEmptyStorageGracefully()
    {
        using var h = DispatcherHarness.Create();

        await h.Dispatcher.RestoreAsync();
        await h.Dispatcher.FlushAsync();

        Assert.Equal(0, h.Http.CallCount);
    }

    [RefFact("dispatcher", 32)]
    public async Task LogsErrorOnLoadFailureError()
    {
        using var h = DispatcherHarness.Create();

        h.Storage.LoadError = new InvalidOperationException("Load failed");
        await h.Dispatcher.RestoreAsync();

        var entry = Assert.Single(h.Logger.Entries, e => e.Message == "Failed to restore events from storage");

        Assert.Equal(LogLevel.Error, entry.Level);
        Assert.Contains("Load failed", entry.Args);
    }

    [RefFact("dispatcher", 33)]
    public async Task LogsErrorOnLoadFailureWithoutAMessage()
    {
        using var h = DispatcherHarness.Create();

        h.Storage.LoadError = new SilentException();
        await h.Dispatcher.RestoreAsync();

        Assert.True(h.Logger.Has(LogLevel.Error, "Failed to restore events from storage"));
    }

    [RefFact("dispatcher", 34)]
    public async Task DisposeCancelsScheduledFlush()
    {
        using var h = DispatcherHarness.Create(o => o.Interval = TimeSpan.FromMilliseconds(100));

        await h.EnqueueAsync(h.Event("e1"));
        h.Dispatcher.Dispose();
        h.Time.Advance(TimeSpan.FromMilliseconds(100));
        await h.Dispatcher.DrainAsync();

        Assert.Equal(0, h.Http.CallCount);
    }

    [RefFact("dispatcher", 35)]
    public void AllowsMultipleDisposeCalls()
    {
        using var h = DispatcherHarness.Create();

        h.Dispatcher.Dispose();
        h.Dispatcher.Dispose();
    }

    [RefFact("dispatcher", 36)]
    public async Task AllowsRestoreAfterDisposal()
    {
        using var h = DispatcherHarness.Create();

        h.Storage.Stored = [h.Event("e1")];
        h.Dispatcher.Dispose();
        await h.Dispatcher.RestoreAsync();
        await h.Dispatcher.FlushAsync();

        Assert.True(h.Http.CallCount > 0);
    }

    [RefFact("dispatcher", 37)]
    public async Task AbortsInFlightRetryDelayOnDisposal5xx()
    {
        using var h = DispatcherHarness.Create(o =>
        {
            o.MaxAttempts = 3;
            o.MinDelay = TimeSpan.FromMilliseconds(5000);
            o.MaxDelay = TimeSpan.FromMilliseconds(5000);
            o.BackoffFactor = 1;
        });

        h.Http.Default = (_, _) => Task.FromResult(new HttpResponse { Status = 500 });
        await h.EnqueueAsync(h.Event("e1"));

        var flush = h.Dispatcher.FlushAsync();

        Assert.False(flush.IsCompleted);

        h.Dispatcher.Dispose();
        await flush;

        Assert.Equal(1, h.Http.CallCount);
        Assert.Equal(0, h.Dispatcher.BufferSize);
    }

    [RefFact("dispatcher", 38)]
    public async Task AbortsInFlightRetryDelayOnDisposalNetworkError()
    {
        using var h = DispatcherHarness.Create(o =>
        {
            o.MaxAttempts = 3;
            o.MinDelay = TimeSpan.FromMilliseconds(5000);
            o.MaxDelay = TimeSpan.FromMilliseconds(5000);
            o.BackoffFactor = 1;
        });

        h.Http.Default = (_, _) => Task.FromException<HttpResponse>(new HttpRequestException("Network"));
        await h.EnqueueAsync(h.Event("e1"));

        var flush = h.Dispatcher.FlushAsync();

        Assert.False(flush.IsCompleted);

        h.Dispatcher.Dispose();
        await flush;

        Assert.Equal(1, h.Http.CallCount);
    }

    [RefFact("dispatcher", 39)]
    public async Task LogsErrorWhenPersistFailsDuringEnqueue()
    {
        using var h = DispatcherHarness.Create();

        h.Storage.SaveError = new InvalidOperationException("Save fail");
        await h.EnqueueAsync(h.Event("e1"));

        var entry = Assert.Single(h.Logger.Entries, e => e.Message == "Failed to persist events to storage");

        Assert.Equal(LogLevel.Error, entry.Level);
        Assert.Contains("Save fail", entry.Args);
        Assert.Contains("queueSize=1", entry.Args);
    }

    [RefFact("dispatcher", 40)]
    public async Task LogsWarningOnStorageQuotaExceeded()
    {
        using var h = DispatcherHarness.Create();

        h.Storage.SaveError = new StorageQuotaExceededException(5, 2);
        await h.EnqueueAsync(h.Event("e1"));

        Assert.True(h.Logger.Has(LogLevel.Warn, "Storage quota exceeded"));
        Assert.False(h.Logger.Has(LogLevel.Error, "Failed to persist"));
    }

    [RefFact("dispatcher", 41)]
    public async Task LogsErrorWhenPersistFailsAfterSuccessfulSend()
    {
        using var h = DispatcherHarness.Create();

        // The first save (from the enqueue) succeeds; the one after the send fails.
        h.Storage.SaveFailure = call => call == 2 ? new InvalidOperationException("Persist fail") : null;
        await h.EnqueueAsync(h.Event("e1"));
        await h.Dispatcher.FlushAsync();

        var entry = Assert.Single(h.Logger.Entries, e => e.Message == "Failed to persist events to storage");

        Assert.Contains("Persist fail", entry.Args);
    }

    [RefFact("dispatcher", 42)]
    public async Task HandlesStorageExceptionsWithoutAMessage()
    {
        using var h = DispatcherHarness.Create();

        h.Storage.SaveError = new SilentException();
        await h.EnqueueAsync(h.Event("e1"));

        var entry = Assert.Single(h.Logger.Entries, e => e.Message == "Failed to persist events to storage");

        Assert.Contains(nameof(SilentException), entry.Args);
    }

    [RefFact("dispatcher", 43)]
    public async Task EvictsOldestEventsWhenMaxBufferSizeExceeded()
    {
        using var h = DispatcherHarness.Create(o =>
        {
            o.Size = 3;
            o.MaxBufferSize = 3;
        });

        for (var i = 1; i <= 5; i++)
        {
            await h.EnqueueAsync(h.Event($"e{i}"));
        }

        Assert.Equal(3, h.Http.Calls[0].Events.Count);
    }

    [RefFact("dispatcher", 44)]
    public async Task TruncatesOnRestoreWhenStorageExceedsBufferCapacity()
    {
        using var h = DispatcherHarness.Create(o =>
        {
            o.Size = 3;
            o.MaxBufferSize = 3;
        });

        h.Storage.Stored = [.. Enumerable.Range(1, 5).Select(i => h.Event($"p{i}"))];
        await h.Dispatcher.RestoreAsync();
        await h.Dispatcher.FlushAsync();

        Assert.Equal(["p3", "p4", "p5"], Names([.. h.Http.Calls[0].Events]));
    }
}
