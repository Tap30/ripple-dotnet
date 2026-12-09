using System;
using System.Net.Http;
using System.Threading.Tasks;
using Tapsi.Ripple.Adapters;
using Tapsi.Ripple.Telemetry;
using Tapsi.Ripple.Tests.Fakes;
using Xunit;

namespace Tapsi.Ripple.Tests;

public class HookTests
{
    private static TelemetryHooks ThrowingHooks() =>
        new()
        {
            OnFlush = _ => throw new InvalidOperationException("OnFlush failed"),
            OnSendSuccess = _ => throw new InvalidOperationException("OnSendSuccess failed"),
            OnSendFailure = _ => throw new InvalidOperationException("OnSendFailure failed"),
            OnRetry = _ => throw new InvalidOperationException("OnRetry failed"),
            OnDrop = _ => throw new InvalidOperationException("OnDrop failed"),
            OnEnqueue = _ => throw new InvalidOperationException("OnEnqueue failed"),
        };

    [Fact]
    public void InvokingANullHookDoesNothing()
    {
        var logger = new FakeLogger();

        HookInvoker.Invoke<int>(null, 1, logger, "OnTest");

        Assert.Empty(logger.Entries);
    }

    [Fact]
    public void InvokingAHookPassesItsInfo()
    {
        var logger = new FakeLogger();
        var seen = 0;

        HookInvoker.Invoke<int>(value => seen = value, 7, logger, "OnTest");

        Assert.Equal(7, seen);
        Assert.Empty(logger.Entries);
    }

    [Fact]
    public void AThrowingHookIsLoggedAndNeverPropagates()
    {
        var logger = new FakeLogger();

        HookInvoker.Invoke<int>(_ => throw new InvalidOperationException("boom"), 1, logger, "OnTest");

        var entry = Assert.Single(logger.Entries);

        Assert.Equal(LogLevel.Error, entry.Level);
        Assert.Equal("Telemetry hook OnTest threw", entry.Message);
        Assert.Contains("boom", entry.Args);
    }

    [Fact]
    public async Task ThrowingHooksNeverBreakTrackingOrFlushing()
    {
        using var h = DispatcherHarness.Create(o =>
        {
            o.Hooks = ThrowingHooks();
            o.FastRetry(1);
            o.Size = 1;
        });

        // Success path: enqueue, flush, send success.
        await h.EnqueueAsync(h.Event("ok"));

        Assert.Equal(1, h.Http.CallCount);

        // Retry then failure path.
        h.Http.Default = (_, _) => Task.FromException<HttpResponse>(new HttpRequestException("down"));
        h.Dispatcher.Enqueue(h.Event("fails"));
        await h.PumpAsync(h.Dispatcher.DrainAsync(), TimeSpan.FromMilliseconds(5));

        // Client error (drop) and expired (drop) paths.
        h.Http.Default = (_, _) => Task.FromResult(new HttpResponse { Status = 400 });
        await h.Dispatcher.FlushAsync(TestContext.Current.CancellationToken);

        Assert.True(h.Logger.Has(LogLevel.Error, "Telemetry hook OnFlush threw"));
        Assert.True(h.Logger.Has(LogLevel.Error, "Telemetry hook OnSendSuccess threw"));
        Assert.True(h.Logger.Has(LogLevel.Error, "Telemetry hook OnEnqueue threw"));
        Assert.True(h.Logger.Has(LogLevel.Error, "Telemetry hook OnRetry threw"));
        Assert.True(h.Logger.Has(LogLevel.Error, "Telemetry hook OnSendFailure threw"));
        Assert.True(h.Logger.Has(LogLevel.Error, "Telemetry hook OnDrop threw"));
    }

    [Fact]
    public async Task EachHookFiresOncePerOccurrenceWithTheContractPayload()
    {
        using var h = DispatcherHarness.Create(o =>
        {
            o.FastRetry(1);
            o.Size = 1;
            o.EventTtl = TimeSpan.FromMilliseconds(500);
        });

        // enqueue + flush + success
        await h.EnqueueAsync(h.Event("a"));

        // expired drop
        h.Dispatcher.Enqueue(h.Event("old", h.Time.GetUtcNow().ToUnixTimeMilliseconds() - 10_000));
        await h.Dispatcher.DrainAsync();

        // 5xx: retry then failure
        h.Http.Default = (_, _) => Task.FromResult(new HttpResponse { Status = 503 });
        h.Dispatcher.Enqueue(h.Event("b"));
        await h.PumpAsync(h.Dispatcher.DrainAsync(), TimeSpan.FromMilliseconds(5));

        Assert.Equal(3, h.Recorder.Enqueues.Count);
        Assert.Equal(new SendSuccessInfo(1, 200), Assert.Single(h.Recorder.SendSuccesses.Items));
        Assert.Equal(new RetryInfo(1, 1), Assert.Single(h.Recorder.Retries.Items));
        Assert.Equal(new SendFailureInfo(1, "5xx: 503", 1), Assert.Single(h.Recorder.SendFailures.Items));
        Assert.Equal(new DropInfo(1, DropReason.Expired), Assert.Single(h.Recorder.Drops.Items));
        Assert.Equal(2, h.Recorder.Flushes.Count);
    }
}
