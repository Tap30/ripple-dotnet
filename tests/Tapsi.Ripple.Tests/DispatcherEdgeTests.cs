using System;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Tapsi.Ripple.Adapters;
using Tapsi.Ripple.Telemetry;
using Tapsi.Ripple.Tests.Fakes;
using Xunit;

namespace Tapsi.Ripple.Tests;

/// <summary>Delivery guarantees and lifecycle races that the reference suites do not spell out.</summary>
public class DispatcherEdgeTests
{
    private static HttpResponse Status(int status) => new() { Status = status };

    private static string[] Names(Event[] events) => [.. events.Select(e => e.Name)];

    [Fact]
    public async Task DropsEventsOn429WithoutRetry()
    {
        using var h = DispatcherHarness.Create();

        h.Http.Default = (_, _) => Task.FromResult(Status(429));
        await h.EnqueueAsync(h.Event("e1"));
        await h.Dispatcher.FlushAsync(TestContext.Current.CancellationToken);

        Assert.Equal(1, h.Http.CallCount);
        Assert.Equal([new DropInfo(1, DropReason.ClientError)], h.Recorder.Drops.Items);
        Assert.Equal(0, h.Dispatcher.BufferSize);
        Assert.Empty(h.Storage.LastSave!);
    }

    [Fact]
    public async Task ASingleEventLargerThanTheMaxPayloadSizeIsStillSentAlone()
    {
        using var h = DispatcherHarness.Create(o => o.MaxPayloadSize = 1);

        await h.EnqueueAsync(h.Event("big"));
        await h.Dispatcher.FlushAsync(TestContext.Current.CancellationToken);

        Assert.Equal(["big"], Names([.. Assert.Single(h.Http.Calls).Events]));
        Assert.Equal(0, h.Dispatcher.BufferSize);
    }

    [Fact]
    public async Task AFailedBatchIsSentAheadOfNewerEventsOnTheNextFlush()
    {
        using var h = DispatcherHarness.Create(o => o.MaxAttempts = 0);

        h.Http.EnqueueStatus(503);
        await h.EnqueueAsync(h.Event("e1"));
        await h.EnqueueAsync(h.Event("e2"));
        await h.Dispatcher.FlushAsync(TestContext.Current.CancellationToken);

        Assert.Equal(["e1", "e2"], Names(h.Storage.LastSave!));

        await h.EnqueueAsync(h.Event("e3"));
        await h.Dispatcher.FlushAsync(TestContext.Current.CancellationToken);

        Assert.Equal(["e1", "e2", "e3"], Names([.. h.Http.Calls[^1].Events]));
        Assert.Empty(h.Storage.LastSave!);
    }

    [Fact]
    public async Task AFlushWaitingOnTheMutexCompletesQuietlyWhenTheDispatcherIsDisposed()
    {
        using var h = DispatcherHarness.Create(o => o.Size = 1);
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        h.Http.EnqueueStep(async (_, _) =>
        {
            entered.TrySetResult();
            await release.Task;

            return Status(200);
        });

        h.Dispatcher.Enqueue(h.Event("one"));
        await entered.Task;

        var waiting = h.Dispatcher.FlushAsync(TestContext.Current.CancellationToken);

        Assert.False(waiting.IsCompleted);

        h.Dispatcher.Dispose();
        await waiting;
        release.SetResult();
        await h.Dispatcher.DrainAsync();

        Assert.Equal(1, h.Http.CallCount);
    }

    [Fact]
    public async Task ASendCancelledByTheCallerRequeuesTheEventsAndThrows()
    {
        using var h = DispatcherHarness.Create();
        using var source = new CancellationTokenSource();

        h.Http.Default = async (_, token) =>
        {
            await Task.Delay(Timeout.Infinite, token);

            return Status(200);
        };
        await h.EnqueueAsync(h.Event("e1"));

        var flush = h.Dispatcher.FlushAsync(source.Token);

        await source.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => flush);
        Assert.Equal(1, h.Dispatcher.BufferSize);
        Assert.Equal(["e1"], Names(h.Storage.LastSave!));
    }

    [Fact]
    public async Task ASendInterruptedByDisposeIsNotRequeued()
    {
        using var h = DispatcherHarness.Create();

        h.Http.Default = async (_, token) =>
        {
            await Task.Delay(Timeout.Infinite, token);

            return Status(200);
        };
        await h.EnqueueAsync(h.Event("e1"));

        var flush = h.Dispatcher.FlushAsync(TestContext.Current.CancellationToken);

        Assert.False(flush.IsCompleted);

        h.Dispatcher.Dispose();
        await flush;

        Assert.Equal(0, h.Dispatcher.BufferSize);
    }

    [Fact]
    public async Task DisposeWhilePersistsAreWaitingAbandonsThemAndAllowsLaterPersists()
    {
        using var h = DispatcherHarness.Create(o => o.Size = 50);
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        h.Storage.SaveGate = gate.Task;

        // The first persist is stuck inside SaveAsync, holding the storage mutex.
        h.Dispatcher.Enqueue(h.Event("e1"));

        // The second enqueue schedules another persist that queues behind it, and the flush's post-send
        // persist queues too.
        h.Dispatcher.Enqueue(h.Event("e2"));

        var flush = h.Dispatcher.FlushAsync(TestContext.Current.CancellationToken);

        h.Dispatcher.Dispose();
        gate.SetResult();
        await flush;
        await h.Dispatcher.DrainAsync();

        // After a restore the dispatcher persists again (the coalescing flag was not left stuck), and what the
        // first persist managed to store comes back with the new event.
        h.Storage.SaveGate = null;
        await h.Dispatcher.RestoreAsync();

        var savesBefore = h.Storage.Saves.Count;

        await h.EnqueueAsync(h.Event("e3"));

        Assert.True(h.Storage.Saves.Count > savesBefore);
        Assert.Equal("e3", Names(h.Storage.LastSave!)[^1]);
    }

    [Fact]
    public async Task AnEventThatCannotBeSerializedIsDroppedAndTheRestAreSent()
    {
        using var h = DispatcherHarness.Create();
        var poison = h.Event("poison") with { Payload = default(JsonElement) };

        await h.EnqueueAsync(h.Event("good-1"));
        await h.EnqueueAsync(poison);
        await h.EnqueueAsync(h.Event("good-2"));
        await h.Dispatcher.FlushAsync(TestContext.Current.CancellationToken);

        Assert.Equal(["good-1", "good-2"], Names([.. Assert.Single(h.Http.Calls).Events]));
        Assert.True(h.Logger.Has(LogLevel.Error, "Dropping an event that cannot be serialized"));
        Assert.Equal(0, h.Dispatcher.BufferSize);
    }

    [Fact]
    public async Task ABurstOfEnqueuesCoalescesIntoFewSavesAndTheLastSaveHoldsEverything()
    {
        using var h = DispatcherHarness.Create(o =>
        {
            o.Size = 5000;
            o.MaxBufferSize = 5000;
        });
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        // Hold the first save so the rest of the burst has to queue behind it.
        h.Storage.SaveGate = gate.Task;

        foreach (var i in Enumerable.Range(0, 1000))
        {
            h.Dispatcher.Enqueue(h.Event($"e{i}"));
        }

        gate.SetResult();
        await h.Dispatcher.DrainAsync();

        Assert.True(h.Storage.Saves.Count <= 3, $"expected a coalesced burst, saw {h.Storage.Saves.Count} saves");
        Assert.Equal(1000, h.Storage.LastSave!.Length);
    }

    [Fact]
    public async Task TheDefaultHeadersCarryTheApiKeyUnderTheDefaultHeaderName()
    {
        using var h = DispatcherHarness.Create();

        await h.EnqueueAsync(h.Event("e1"));
        await h.Dispatcher.FlushAsync(TestContext.Current.CancellationToken);

        var call = Assert.Single(h.Http.Calls);

        Assert.Equal("X-API-Key", call.ApiKeyHeader);
        Assert.Equal("key", call.Headers["X-API-Key"]);
        Assert.Equal("https://api.test.com/events", call.Endpoint);
    }

    [Fact]
    public async Task ANetworkErrorMessageIsReportedInTheFailureHook()
    {
        using var h = DispatcherHarness.Create(o => o.FastRetry(0));

        h.Http.Default = (_, _) => Task.FromException<HttpResponse>(new HttpRequestException("socket closed"));
        await h.EnqueueAsync(h.Event("e1"));
        await h.Dispatcher.FlushAsync(TestContext.Current.CancellationToken);

        Assert.Equal(new SendFailureInfo(1, "socket closed", 0), Assert.Single(h.Recorder.SendFailures.Items));
    }
}
