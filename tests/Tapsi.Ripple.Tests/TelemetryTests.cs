using System;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using Tapsi.Ripple.Adapters;
using Tapsi.Ripple.Events;
using Tapsi.Ripple.Telemetry;
using Tapsi.Ripple.Tests.Fakes;
using Xunit;

namespace Tapsi.Ripple.Tests;

public class TelemetryTests
{
    private const string TelemetryEndpoint = "https://telemetry.example.test/events";

    private static ClientHarness Create(Action<ConfigBuilder>? configure = null, TimeSpan? flushInterval = null) =>
        ClientHarness.Create(c =>
        {
            c.Batch = new BatchOptions { Size = 1 };
            c.Telemetry = new TelemetryOptions { Endpoint = TelemetryEndpoint, FlushInterval = flushInterval ?? TimeSpan.FromSeconds(60) };
            configure?.Invoke(c);
        });

    private static Event[] TelemetryEvents(ClientHarness h) =>
        [.. h.Http.Calls.Where(call => call.Endpoint == TelemetryEndpoint).SelectMany(call => call.Events)];

    [RefFact("kt-client", 9)]
    public async Task AutomaticTelemetryBatchesHookEventsToTelemetryEndpoint()
    {
        using var h = Create();

        h.Client.Track("telemetry.test.1");
        h.Client.Track("telemetry.test.2");
        await h.DrainAsync();
        h.Client.Dispose();
        await h.DrainAsync();

        var events = TelemetryEvents(h);

        Assert.True(events.Length >= 2);
        Assert.DoesNotContain(events, e => e.Name == "sdk_event_enqueue");
        Assert.All(events, e => Assert.Equal("1", e.SchemaVersion));
        Assert.All(events, e => Assert.StartsWith("sdk_event_", e.Name, StringComparison.Ordinal));
        Assert.Contains(h.Http.Calls, call => call.Endpoint == "https://api.test.com/events");
    }

    [RefFact("kt-client", 10)]
    public async Task AutomaticTelemetryRespectsDisabledOption()
    {
        using var h = Create(c => c.Telemetry = new TelemetryOptions { Endpoint = TelemetryEndpoint, Disabled = true });

        h.Client.Track("telemetry.disabled");
        await h.DrainAsync();
        h.Client.Dispose();
        await h.DrainAsync();

        Assert.Contains(h.Http.Calls, call => call.Endpoint == "https://api.test.com/events");
        Assert.DoesNotContain(h.Http.Calls, call => call.Endpoint == TelemetryEndpoint);
    }

    [RefFact("kt-client", 11)]
    public async Task AutomaticTelemetryPreservesUserHooks()
    {
        var recorder = new HookRecorder();

        using var h = Create(c =>
        {
            c.Batch = new BatchOptions { Size = 10 };
            c.Hooks = recorder.Hooks;
        });

        h.Client.Track("telemetry.hook");
        await h.DrainAsync();

        Assert.Equal(new EnqueueInfo(1), Assert.Single(recorder.Enqueues.Items));
        Assert.DoesNotContain(h.Http.Calls, call => call.Endpoint == TelemetryEndpoint);
    }

    [RefFact("kt-client", 12)]
    public async Task DisposeFlushesBufferedTelemetry()
    {
        using var h = Create();

        h.Client.Track("telemetry.dispose");
        await h.DrainAsync();
        h.Client.Dispose();
        await h.DrainAsync();

        Assert.Contains(TelemetryEvents(h), e => e.Name == "sdk_event_flush");
    }

    [Fact]
    public async Task ReportedEventsCarryTheClientStateAndTheHookPayloadsAsJson()
    {
        var recorder = new HookRecorder();

        using var h = Create(c =>
        {
            c.Hooks = recorder.Hooks;
            c.Retry = new RetryOptions { MaxAttempts = 0 };
        });

        h.Http.EnqueueStatus(400);
        h.Client.SetMetadata("service", "checkout");
        h.Client.Identify("user-9", new UserTraits());
        await h.DrainAsync();
        h.Client.Dispose();
        await h.DrainAsync();

        var events = TelemetryEvents(h);
        var flush = events.First(e => e.Name == "sdk_event_flush");
        var drop = events.First(e => e.Name == "sdk_event_drop");

        Assert.Equal(1, flush.Payload!.Value.GetProperty("eventCount").GetInt32());
        Assert.Equal(1, flush.Payload.Value.GetProperty("batchCount").GetInt32());
        Assert.Equal("client_error", drop.Payload!.Value.GetProperty("reason").GetString());
        Assert.Equal(1, drop.Payload.Value.GetProperty("eventCount").GetInt32());
        Assert.Equal("ripple-dotnet", flush.Sdk.Name);
        Assert.Equal(Platform.Server, flush.Platform);
        Assert.False(string.IsNullOrEmpty(flush.AnonymousId));
        Assert.Equal("user-9", flush.UserId);
        Assert.Equal("checkout", flush.Metadata!["service"].GetString());
        Assert.Equal(1, recorder.Drops.Count);
    }

    [Fact]
    public async Task ReportsOnTheConfiguredInterval()
    {
        using var h = Create(flushInterval: TimeSpan.FromSeconds(5));

        h.Client.Track("tick");
        await h.DrainAsync();

        Assert.Empty(TelemetryEvents(h));

        h.Time.Advance(TimeSpan.FromSeconds(5));
        await h.DrainAsync();

        Assert.NotEmpty(TelemetryEvents(h));
    }

    [Fact]
    public async Task UsesTheDefaultIntervalWhenNoneIsConfigured()
    {
        using var h = ClientHarness.Create(c =>
        {
            c.Batch = new BatchOptions { Size = 1 };
            c.Telemetry = new TelemetryOptions { Endpoint = TelemetryEndpoint };
        });

        h.Client.Track("tick");
        await h.DrainAsync();
        h.Time.Advance(TelemetryReporter.DefaultFlushInterval);
        await h.DrainAsync();

        Assert.NotEmpty(TelemetryEvents(h));
    }

    [Fact]
    public async Task KeepsOnlyTheNewestFiftyTelemetryEvents()
    {
        using var h = Create(c => c.Batch = new BatchOptions { Size = 1 }, TimeSpan.FromMinutes(10));

        // Each tracked event triggers two reports (flush and send success).
        foreach (var i in Enumerable.Range(0, 40))
        {
            h.Client.Track($"e{i}");
        }

        await h.DrainAsync();
        h.Client.Dispose();
        await h.DrainAsync();

        Assert.Equal(TelemetryReporter.BufferCapacity, TelemetryEvents(h).Length);
    }

    [Fact]
    public async Task StopsReportingAfterDispose()
    {
        using var h = Create();

        h.Client.Track("before");
        await h.DrainAsync();
        h.Client.Dispose();
        await h.DrainAsync();

        var sent = TelemetryEvents(h).Length;

        await h.Client.InitAsync(TestContext.Current.CancellationToken);
        h.Client.Track("after");
        await h.DrainAsync();
        h.Time.Advance(TimeSpan.FromMinutes(5));
        await h.DrainAsync();

        Assert.Equal(sent, TelemetryEvents(h).Length);
    }

    [Fact]
    public async Task ATelemetrySendFailureIsContained()
    {
        using var h = Create();

        h.Http.Default = (context, _) => context.Endpoint == TelemetryEndpoint
            ? Task.FromException<HttpResponse>(new HttpRequestException("telemetry down"))
            : Task.FromResult(new HttpResponse { Status = 200 });

        h.Client.Track("still works");
        await h.DrainAsync();
        h.Client.Dispose();
        await h.DrainAsync();

        Assert.True(h.Logger.Has(LogLevel.Debug, "Failed to send SDK telemetry"));
        Assert.Contains(h.Http.Calls, call => call.Endpoint == "https://api.test.com/events");
    }

    [Fact]
    public void CreateReturnsNothingWhenReportingIsOff()
    {
        var context = new TelemetryReporter.Context
        {
            GetAnonymousId = () => "anon",
            GetUserId = () => null,
            GetMetadata = () => null,
        };
        var http = new FakeHttpAdapter();
        var logger = new NoOpLoggerAdapter();
        var time = TimeProvider.System;

        Assert.Null(TelemetryReporter.Create(null, "k", "X-API-Key", http, logger, time, context));
        Assert.Null(TelemetryReporter.Create(new TelemetryOptions { Endpoint = "https://t", Disabled = true }, "k", "X-API-Key", http, logger, time, context));
        Assert.Null(TelemetryReporter.Create(new TelemetryOptions { Endpoint = string.Empty }, "k", "X-API-Key", http, logger, time, context));
    }

    [Fact]
    public async Task WrapForwardsEveryHookToTheUserAndPassesEnqueueThrough()
    {
        var recorder = new HookRecorder();
        var context = new TelemetryReporter.Context
        {
            GetAnonymousId = () => "anon",
            GetUserId = () => null,
            GetMetadata = () => null,
        };
        var http = new FakeHttpAdapter();
        var time = new Microsoft.Extensions.Time.Testing.FakeTimeProvider();

        using var reporter = TelemetryReporter.Create(new TelemetryOptions { Endpoint = "https://t" }, "k", "X-API-Key", http, new NoOpLoggerAdapter(), time, context)!;

        var hooks = reporter.Wrap(recorder.Hooks);

        hooks.OnFlush!(new FlushInfo(1, 1));
        hooks.OnSendSuccess!(new SendSuccessInfo(1, 200));
        hooks.OnSendFailure!(new SendFailureInfo(1, "x", 0));
        hooks.OnRetry!(new RetryInfo(1, 10));
        hooks.OnDrop!(new DropInfo(1, DropReason.Expired));
        hooks.OnEnqueue!(new EnqueueInfo(1));
        reporter.Dispose();
        await reporter.DrainAsync();

        Assert.Equal(1, recorder.Flushes.Count);
        Assert.Equal(1, recorder.SendSuccesses.Count);
        Assert.Equal(1, recorder.SendFailures.Count);
        Assert.Equal(1, recorder.Retries.Count);
        Assert.Equal(1, recorder.Drops.Count);
        Assert.Equal(1, recorder.Enqueues.Count);

        // Enqueue is not reported; the other five are.
        var names = http.Calls.SelectMany(call => call.Events).Select(e => e.Name).ToArray();

        Assert.Equal(
            ["sdk_event_flush", "sdk_event_send_success", "sdk_event_send_failure", "sdk_event_retry", "sdk_event_drop"],
            names);
        Assert.Equal("expired", http.Calls[0].Events[4].Payload!.Value.GetProperty("reason").GetString());
        Assert.Equal(JsonValueKind.Number, http.Calls[0].Events[3].Payload!.Value.GetProperty("delay").ValueKind);
    }

    [Fact]
    public void DropReasonsUseSnakeCaseOnTheWire()
    {
        Assert.Equal("\"client_error\"", JsonSerializer.Serialize(DropReason.ClientError));
        Assert.Equal("\"expired\"", JsonSerializer.Serialize(DropReason.Expired));
        Assert.Equal("\"sampled\"", JsonSerializer.Serialize(DropReason.Sampled));
    }

    [Fact]
    public async Task RejectsNothingWhenTelemetryHasNoEventsToSend()
    {
        using var h = Create();

        h.Client.Dispose();
        await h.DrainAsync();

        Assert.Empty(TelemetryEvents(h));
    }
}
