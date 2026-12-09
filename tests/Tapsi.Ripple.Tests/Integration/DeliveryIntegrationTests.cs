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

namespace Tapsi.Ripple.Tests.Integration;

/// <summary>Real client, real <see cref="HttpClientAdapter"/>, real HTTP over loopback.</summary>
public class DeliveryIntegrationTests
{
    private static RippleClient CreateClient(
        LoopbackServer server,
        FakeStorageAdapter? storage = null,
        TelemetryHooks? hooks = null,
        int maxAttempts = 3,
        int? port = null)
    {
        var http = new HttpClient(new SchemeRewriteHandler(port ?? server.Port));

        return new RippleClient(new RippleConfig
        {
            ApiKey = "integration-key",
            Endpoint = "https://localhost/events?source=test",
            StorageAdapter = storage ?? new FakeStorageAdapter(),
            HttpAdapter = new HttpClientAdapter(http),
            LoggerAdapter = new NoOpLoggerAdapter(),
            Hooks = hooks,
            RetryOptions = new RetryOptions { MaxAttempts = maxAttempts, MinDelay = TimeSpan.FromMilliseconds(1), MaxDelay = TimeSpan.FromMilliseconds(5) },
        });
    }

    [Fact]
    public async Task ASuccessfulBatchIsDeliveredWithTheContractRequestShape()
    {
        using var server = new LoopbackServer();
        using var client = CreateClient(server);

        client.Identify("user-1", new UserTraits { Email = "u@example.test" });
        client.Clicked(new ClickedPayload { ElementId = "buy" });
        client.Track("custom", new { n = 1 }, "2");
        await client.FlushAsync(TestContext.Current.CancellationToken);

        var request = Assert.Single(server.Requests);

        Assert.Equal("POST", request.Method);
        Assert.Equal("/events?source=test", request.PathAndQuery);
        Assert.Equal("integration-key", request.Headers["X-API-Key"]);
        Assert.StartsWith("application/json", request.Headers["Content-Type"], StringComparison.Ordinal);

        using var body = JsonDocument.Parse(request.Body);
        var events = body.RootElement.GetProperty("events").EnumerateArray().ToArray();

        Assert.Equal(["user_identified", "clicked", "custom"], events.Select(e => e.GetProperty("name").GetString()));
        Assert.All(events, e => Assert.Equal("server", e.GetProperty("platform").GetProperty("type").GetString()));
        Assert.All(events, e => Assert.Equal("ripple-dotnet", e.GetProperty("sdk").GetProperty("name").GetString()));
        Assert.All(events, e => Assert.Equal(client.GetAnonymousId(), e.GetProperty("anonymousId").GetString()));
        Assert.All(events, e => Assert.Equal("user-1", e.GetProperty("userId").GetString()));
        Assert.Equal("1", events[1].GetProperty("schemaVersion").GetString());
        Assert.Equal("2", events[2].GetProperty("schemaVersion").GetString());
    }

    [Fact]
    public async Task ANoContentResponseCountsAsSuccess()
    {
        using var server = new LoopbackServer { StatusFor = _ => 204 };
        var storage = new FakeStorageAdapter();
        using var client = CreateClient(server, storage);

        client.Track("e");
        await client.FlushAsync(TestContext.Current.CancellationToken);

        Assert.Equal(1, server.RequestCount);
        Assert.Empty(storage.LastSave!);
    }

    [Theory]
    [InlineData(400)]
    [InlineData(404)]
    [InlineData(429)]
    public async Task ClientErrorsDropTheEventsWithoutRetry(int status)
    {
        using var server = new LoopbackServer { StatusFor = _ => status };
        var storage = new FakeStorageAdapter();
        var recorder = new HookRecorder();
        using var client = CreateClient(server, storage, recorder.Hooks);

        client.Track("e");
        await client.FlushAsync(TestContext.Current.CancellationToken);
        await client.DrainAsync();

        Assert.Equal(1, server.RequestCount);
        Assert.Equal(new DropInfo(1, DropReason.ClientError), Assert.Single(recorder.Drops.Items));
        Assert.Empty(storage.LastSave!);
    }

    [Fact]
    public async Task ServerErrorsAreRetriedThenSucceed()
    {
        using var server = new LoopbackServer { StatusFor = n => n < 3 ? 503 : 200 };
        var recorder = new HookRecorder();
        using var client = CreateClient(server, hooks: recorder.Hooks);

        client.Track("e");
        await client.FlushAsync(TestContext.Current.CancellationToken);

        Assert.Equal(3, server.RequestCount);
        Assert.Equal(2, recorder.Retries.Count);
        Assert.Equal(1, recorder.SendSuccesses.Count);
        Assert.Equal(0, recorder.SendFailures.Count);
    }

    [Fact]
    public async Task ExhaustedRetriesKeepTheEventsForTheNextFlush()
    {
        using var server = new LoopbackServer { StatusFor = n => n <= 2 ? 500 : 200 };
        var storage = new FakeStorageAdapter();
        var recorder = new HookRecorder();
        using var client = CreateClient(server, storage, recorder.Hooks, maxAttempts: 1);

        client.Track("keep-me");
        await client.FlushAsync(TestContext.Current.CancellationToken);

        Assert.Equal(2, server.RequestCount);
        Assert.Equal(1, recorder.SendFailures.Count);
        Assert.Equal(["keep-me"], storage.LastSave!.Select(e => e.Name));

        await client.FlushAsync(TestContext.Current.CancellationToken);

        Assert.Equal(3, server.RequestCount);
        Assert.Empty(storage.LastSave!);
    }

    [Fact]
    public async Task ANetworkErrorIsRetriedAndTheEventsAreKept()
    {
        using var server = new LoopbackServer();
        var storage = new FakeStorageAdapter();
        var recorder = new HookRecorder();

        // Nothing listens on this port: every send is a connection error.
        using var client = CreateClient(server, storage, recorder.Hooks, maxAttempts: 2, port: LoopbackServer.FreePort());

        client.Track("offline");
        await client.FlushAsync(TestContext.Current.CancellationToken);

        Assert.Equal(0, server.RequestCount);
        Assert.Equal(2, recorder.Retries.Count);
        Assert.Equal(1, recorder.SendFailures.Count);
        Assert.Equal(["offline"], storage.LastSave!.Select(e => e.Name));
    }

    [Fact]
    public async Task AnUnexpectedRedirectStatusIsDropped()
    {
        using var server = new LoopbackServer { StatusFor = _ => 304 };
        var storage = new FakeStorageAdapter();
        using var client = CreateClient(server, storage);

        client.Track("e");
        await client.FlushAsync(TestContext.Current.CancellationToken);

        Assert.Equal(1, server.RequestCount);
        Assert.Empty(storage.LastSave!);
    }

    [Fact]
    public async Task EventsPersistedByAPreviousRunAreDeliveredAfterARestart()
    {
        using var server = new LoopbackServer { StatusFor = _ => 500 };
        var storage = new FakeStorageAdapter();

        using (var first = CreateClient(server, storage, maxAttempts: 0))
        {
            first.Track("survives");
            await first.FlushAsync(TestContext.Current.CancellationToken);
        }

        Assert.Equal(["survives"], storage.Stored.Select(e => e.Name));

        server.StatusFor = _ => 200;

        using var second = CreateClient(server, storage);

        await second.InitAsync(TestContext.Current.CancellationToken);
        await second.FlushAsync(TestContext.Current.CancellationToken);

        using var body = JsonDocument.Parse(server.Requests.Last().Body);

        Assert.Equal("survives", body.RootElement.GetProperty("events")[0].GetProperty("name").GetString());
        Assert.Empty(storage.LastSave!);
    }
}
