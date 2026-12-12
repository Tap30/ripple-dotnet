using System.Text.Json;
using System.Threading.Tasks;
using Tapsi.Ripple.Events;
using Tapsi.Ripple.Tests.Fakes;
using Xunit;

namespace Tapsi.Ripple.Tests;

public class ServerClientTests
{
    private static async Task<Event> TrackAndFlushAsync(ClientHarness harness, System.Action<RippleClient> track)
    {
        await harness.Client.InitAsync();
        track(harness.Client);
        await harness.Client.FlushAsync();

        return Assert.Single(harness.SentEvents());
    }

    [RefFact("node-client", 1)]
    public void CreatesInstance()
    {
        using var harness = ClientHarness.Create();

        Assert.NotNull(harness.Client);
    }

    [RefFact("node-client", 2)]
    public async Task InitializesAndLoadsEvents()
    {
        using var harness = ClientHarness.Create();

        await harness.Client.InitAsync();

        Assert.True(harness.Storage.LoadCount > 0);
    }

    [RefFact("node-client", 3)]
    public async Task DoesNotReInitialize()
    {
        using var harness = ClientHarness.Create();

        await harness.Client.InitAsync();
        await harness.Client.InitAsync();

        Assert.Equal(1, harness.Storage.LoadCount);
    }

    [RefFact("node-client", 4)]
    public async Task ReportsServerPlatform()
    {
        using var harness = ClientHarness.Create();

        var sent = await TrackAndFlushAsync(harness, c => c.Track("test_event", new { key = "value" }));

        Assert.Equal("test_event", sent.Name);
        Assert.Equal(Platform.Server, sent.Platform);
        Assert.Equal("""{"type":"server"}""", JsonSerializer.Serialize(sent.Platform));
    }

    [RefFact("node-client", 5)]
    public async Task TracksCustomEventsWithPayload()
    {
        using var harness = ClientHarness.Create();

        var sent = await TrackAndFlushAsync(harness, c => c.Track("api.request", new { endpoint = "/users", method = "GET" }));

        Assert.Equal("api.request", sent.Name);
        Assert.Equal("""{"endpoint":"/users","method":"GET"}""", sent.Payload!.Value.GetRawText());
    }

    [RefFact("node-client", 6)]
    public async Task IncludesSchemaVersion()
    {
        using var harness = ClientHarness.Create();

        var sent = await TrackAndFlushAsync(harness, c => c.Track("test_event", new { key = "v" }, "2.0.0"));

        Assert.Equal("2.0.0", sent.SchemaVersion);
    }

    [RefFact("node-client", 7)]
    public async Task IncludesMetadataFromSetMetadata()
    {
        using var harness = ClientHarness.Create();

        var sent = await TrackAndFlushAsync(harness, c =>
        {
            c.SetMetadata("environment", "production");
            c.SetMetadata("serverId", "srv-1");
            c.Track("simple_event");
        });

        Assert.Equal("production", sent.Metadata!["environment"].GetString());
        Assert.Equal("srv-1", sent.Metadata["serverId"].GetString());
        Assert.Equal(2, sent.Metadata.Count);
    }

    [RefFact("node-client", 8)]
    public async Task IncludesAnonymousId()
    {
        using var harness = ClientHarness.Create();

        var sent = await TrackAndFlushAsync(harness, c => c.Track("test_event", new { key = "v" }));

        Assert.False(string.IsNullOrEmpty(sent.AnonymousId));
        Assert.Equal(harness.Client.GetAnonymousId(), sent.AnonymousId);
    }

    [RefFact("node-client", 9)]
    public async Task TracksScreenedEventWithPayload()
    {
        using var harness = ClientHarness.Create();

        var sent = await TrackAndFlushAsync(harness, c => c.Screen(new ScreenPayload { Title = "Home", Url = "https://example.com" }));

        Assert.Equal("screened", sent.Name);
        Assert.Equal("""{"title":"Home","url":"https://example.com"}""", sent.Payload!.Value.GetRawText());
    }

    [RefFact("node-client", 10)]
    public void DisposesWithoutError()
    {
        using var harness = ClientHarness.Create();

        harness.Client.Dispose();
    }

    [RefFact("node-client", 11)]
    public async Task AllowsReInitAfterDispose()
    {
        using var harness = ClientHarness.Create();

        await harness.Client.InitAsync();
        harness.Client.Dispose();

        await harness.Client.InitAsync();

        Assert.Equal(2, harness.Storage.InitCount);
    }

    [RefFact("node-client", 12)]
    public async Task WorksNormallyAfterReInit()
    {
        using var harness = ClientHarness.Create();

        await harness.Client.InitAsync();
        harness.Client.SetMetadata("environment", "dev");
        harness.Client.Dispose();
        await harness.Client.InitAsync();
        harness.Client.SetMetadata("environment", "prod");

        harness.Client.Track("test_event", new { key = "v" });

        Assert.Equal("prod", harness.Client.GetMetadata()!["environment"]);
    }
}
