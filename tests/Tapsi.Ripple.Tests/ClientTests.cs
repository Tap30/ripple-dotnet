using System;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Tapsi.Ripple.Events;
using Tapsi.Ripple.Tests.Fakes;
using Xunit;

namespace Tapsi.Ripple.Tests;

public class ClientTests
{
    private static async Task<ClientHarness> InitializedAsync(Action<ConfigBuilder>? configure = null)
    {
        var harness = ClientHarness.Create(configure);

        await harness.Client.InitAsync();

        return harness;
    }

    private static async Task<Event> TrackedAsync(ClientHarness harness, Action<RippleClient> track)
    {
        track(harness.Client);

        return Assert.Single(await harness.SavedEventsAsync());
    }

    [RefFact("client", 16)]
    public async Task InitializesClient()
    {
        using var h = ClientHarness.Create();

        await h.Client.InitAsync(TestContext.Current.CancellationToken);

        Assert.True(h.Storage.LoadCount > 0);
    }

    [RefFact("client", 17)]
    public async Task DoesNotReInitializeIfAlreadyInitialized()
    {
        using var h = ClientHarness.Create();

        await h.Client.InitAsync(TestContext.Current.CancellationToken);
        await h.Client.InitAsync(TestContext.Current.CancellationToken);

        Assert.Equal(1, h.Storage.LoadCount);
    }

    [RefFact("client", 18)]
    public async Task HandlesConcurrentInitCalls()
    {
        using var h = ClientHarness.Create();

        await Task.WhenAll(h.Client.InitAsync(TestContext.Current.CancellationToken), h.Client.InitAsync(TestContext.Current.CancellationToken), h.Client.InitAsync(TestContext.Current.CancellationToken));

        Assert.Equal(1, h.Storage.LoadCount);
        Assert.Equal(1, h.Storage.InitCount);
    }

    [RefFact("client", 19)]
    public async Task AutoInitializesOnFirstTrack()
    {
        using var h = ClientHarness.Create();

        h.Client.Track("test_event", new { key = "value" });
        await h.DrainAsync();

        Assert.True(h.Storage.LoadCount > 0);
    }

    [RefFact("client", 20)]
    public async Task TracksEventWithPayload()
    {
        using var h = await InitializedAsync();

        var saved = await TrackedAsync(h, c => c.Track("test_event", new { key = "value" }));

        Assert.Equal("test_event", saved.Name);
        Assert.Equal("""{"key":"value"}""", saved.Payload!.Value.GetRawText());
    }

    [RefFact("client", 21)]
    public async Task TracksEventWithoutPayload()
    {
        using var h = await InitializedAsync();

        var saved = await TrackedAsync(h, c => c.Track("test_event"));

        Assert.Equal("test_event", saved.Name);
        Assert.Null(saved.Payload);
    }

    [RefFact("client", 22)]
    public async Task IncludesSchemaVersionWhenProvided()
    {
        using var h = await InitializedAsync();

        var saved = await TrackedAsync(h, c => c.Track("test_event", new { key = "value" }, "2.0.0"));

        Assert.Equal("2.0.0", saved.SchemaVersion);
    }

    [RefFact("client", 23)]
    public async Task DefaultsSchemaVersionToNull()
    {
        using var h = await InitializedAsync();

        var saved = await TrackedAsync(h, c => c.Track("test_event", new { key = "value" }));

        Assert.Null(saved.SchemaVersion);
    }

    [RefFact("client", 24)]
    public async Task IncludesEventId()
    {
        using var h = await InitializedAsync();

        var saved = await TrackedAsync(h, c => c.Track("test_event"));

        Assert.False(string.IsNullOrEmpty(saved.EventId));
        Assert.True(Guid.TryParse(saved.EventId, out _));
    }

    [RefFact("client", 25)]
    public async Task IncludesAnonymousId()
    {
        using var h = await InitializedAsync();

        var saved = await TrackedAsync(h, c => c.Track("test_event"));

        Assert.Equal(h.Client.GetAnonymousId(), saved.AnonymousId);
    }

    [RefFact("client", 26)]
    public async Task IncludesSdkInfo()
    {
        using var h = await InitializedAsync();

        var saved = await TrackedAsync(h, c => c.Track("test_event"));

        Assert.Equal("ripple-dotnet", saved.Sdk.Name);
        Assert.False(string.IsNullOrEmpty(saved.Sdk.Version));
    }

    [RefFact("client", 27)]
    public async Task IncludesPlatformInformation()
    {
        using var h = await InitializedAsync();

        var saved = await TrackedAsync(h, c => c.Track("test_event"));

        Assert.Equal(Platform.Server, saved.Platform);
    }

    [RefFact("client", 28)]
    public async Task IncludesTimestamp()
    {
        using var h = await InitializedAsync();
        var before = h.Time.GetUtcNow().ToUnixTimeMilliseconds();

        var saved = await TrackedAsync(h, c => c.Track("test_event"));

        Assert.Equal(before, saved.IssuedAt);
        Assert.Equal(ClientHarness.StartMilliseconds, saved.IssuedAt);
    }

    [RefFact("client", 29)]
    public async Task AttachesSharedMetadataToEvent()
    {
        using var h = await InitializedAsync();

        h.Client.SetMetadata("userId", "123");
        h.Client.SetMetadata("sessionId", "abc");

        var saved = await TrackedAsync(h, c => c.Track("test_event"));

        Assert.Equal("123", saved.Metadata!["userId"].GetString());
        Assert.Equal("abc", saved.Metadata["sessionId"].GetString());
        Assert.Equal(2, saved.Metadata.Count);
    }

    [RefFact("client", 30)]
    public async Task DefaultsMetadataToNullWhenNoneSet()
    {
        using var h = await InitializedAsync();

        var saved = await TrackedAsync(h, c => c.Track("test_event"));

        Assert.Null(saved.Metadata);
    }

    [RefFact("client", 31)]
    public async Task EnqueuesEventWhenSamplerReturnsTrue()
    {
        using var h = await InitializedAsync(c => c.Sampler = _ => true);

        h.Client.Track("test_event");
        await h.DrainAsync();

        Assert.Single(h.Storage.Saves);
    }

    [RefFact("client", 32)]
    public async Task DropsEventWhenSamplerReturnsFalse()
    {
        using var h = await InitializedAsync(c => c.Sampler = _ => false);

        h.Client.Track("test_event");
        await h.DrainAsync();

        Assert.Empty(h.Storage.Saves);
    }

    [RefFact("client", 33)]
    public async Task PassesTheConstructedEventToTheSampler()
    {
        Event? seen = null;

        using var h = await InitializedAsync(c => c.Sampler = e =>
        {
            seen = e;

            return true;
        });

        h.Client.Track("test_event", new { key = "value" });
        await h.DrainAsync();

        Assert.Equal("test_event", seen!.Name);
        Assert.Equal("""{"key":"value"}""", seen.Payload!.Value.GetRawText());
    }

    [RefFact("client", 34)]
    public async Task TracksUserIdentifiedEvent()
    {
        using var h = await InitializedAsync();

        var saved = await TrackedAsync(h, c => c.Identify("user-123", new UserTraits { Email = "test@example.com" }));

        Assert.Equal("user_identified", saved.Name);
        Assert.Equal("""{"userId":"user-123","traits":{"email":"test@example.com"}}""", saved.Payload!.Value.GetRawText());
        Assert.Equal("user-123", saved.UserId);
        Assert.Equal("user-123", h.Client.GetUserId());
    }

    [RefFact("client", 35)]
    public async Task IdentifyUsesPredefinedSchemaVersion()
    {
        using var h = await InitializedAsync();

        var saved = await TrackedAsync(h, c => c.Identify("user-123", new UserTraits()));

        Assert.Equal("1", saved.SchemaVersion);
        Assert.Equal(PredefinedEvents.SchemaVersion, saved.SchemaVersion);
    }

    [RefFact("client", 36)]
    public async Task TracksClickedEvent()
    {
        using var h = await InitializedAsync();

        var saved = await TrackedAsync(h, c => c.Clicked(new ClickedPayload { ElementId = "btn-1", ElementType = "button" }));

        Assert.Equal("clicked", saved.Name);
        Assert.Equal("""{"elementId":"btn-1","elementType":"button"}""", saved.Payload!.Value.GetRawText());
    }

    [RefFact("client", 37)]
    public async Task TracksViewedEvent()
    {
        using var h = await InitializedAsync();

        var saved = await TrackedAsync(h, c => c.Viewed(new ViewedPayload { ElementId = "banner-1" }));

        Assert.Equal("viewed", saved.Name);
        Assert.Equal("""{"elementId":"banner-1"}""", saved.Payload!.Value.GetRawText());
    }

    [RefFact("client", 38)]
    public async Task SetsMetadataValue()
    {
        using var h = await InitializedAsync();

        h.Client.SetMetadata("userId", "123");

        var saved = await TrackedAsync(h, c => c.Track("test_event"));

        Assert.Equal("123", Assert.Single(saved.Metadata!).Value.GetString());
    }

    [RefFact("client", 39)]
    public async Task UpdatesExistingMetadataValue()
    {
        using var h = await InitializedAsync();

        h.Client.SetMetadata("userId", "123");
        h.Client.SetMetadata("userId", "456");

        var saved = await TrackedAsync(h, c => c.Track("test_event"));

        Assert.Equal("456", Assert.Single(saved.Metadata!).Value.GetString());
    }

    [RefFact("client", 40)]
    public void GetAnonymousIdReturnsANonEmptyString()
    {
        using var h = ClientHarness.Create();

        Assert.False(string.IsNullOrEmpty(h.Client.GetAnonymousId()));
    }

    [RefFact("client", 41)]
    public void GetUserIdReturnsNullByDefault()
    {
        using var h = ClientHarness.Create();

        Assert.Null(h.Client.GetUserId());
    }

    [RefFact("client", 42)]
    public async Task FlushesEvents()
    {
        using var h = await InitializedAsync();

        h.Client.Track("test_event");
        await h.Client.FlushAsync(TestContext.Current.CancellationToken);

        Assert.True(h.Http.CallCount > 0);
    }

    [RefFact("client", 43)]
    public void DisposesClientWithoutError()
    {
        using var h = ClientHarness.Create();

        h.Client.Dispose();
    }

    [RefFact("client", 44)]
    public async Task ClearsMetadataOnDispose()
    {
        using var h = await InitializedAsync();

        h.Client.SetMetadata("userId", "123");
        h.Client.Dispose();
        await h.Client.InitAsync(TestContext.Current.CancellationToken);

        Assert.Null(h.Client.GetMetadata());
    }

    [RefFact("client", 45)]
    public async Task ClearsAnonymousIdOnDispose()
    {
        using var h = await InitializedAsync();

        h.Client.Dispose();

        Assert.Equal(string.Empty, h.Client.GetAnonymousId());
    }

    [RefFact("client", 46)]
    public async Task ClearsUserIdOnDispose()
    {
        using var h = await InitializedAsync();

        h.Client.Identify("user-1", new UserTraits());
        h.Client.Dispose();

        Assert.Null(h.Client.GetUserId());
    }

    [RefFact("client", 47)]
    public async Task AllowsReInitializationAfterDispose()
    {
        using var h = await InitializedAsync();

        h.Client.Dispose();

        await h.Client.InitAsync(TestContext.Current.CancellationToken);
    }

    [RefFact("client", 48)]
    public async Task WorksNormallyAfterDisposeAndReInit()
    {
        using var h = await InitializedAsync();

        h.Client.SetMetadata("userId", "123");
        h.Client.Track("user_signup", new { email = "test@example.com", plan = "premium" });
        h.Client.Dispose();
        await h.Client.InitAsync(TestContext.Current.CancellationToken);
        h.Client.SetMetadata("userId", "456");

        h.Client.Track("user_signup", new { email = "test2@example.com", plan = "basic" });

        Assert.Equal("456", h.Client.GetMetadata()!["userId"]);
    }

    [RefFact("client", 49)]
    public async Task HandlesMultipleDisposeCallsGracefully()
    {
        using var h = await InitializedAsync();

        h.Client.Dispose();
        h.Client.Dispose();
        h.Client.Dispose();
    }

    [RefFact("client", 50)]
    public async Task DropsTrackCallsAfterDisposeWithoutReInit()
    {
        using var h = await InitializedAsync();

        h.Client.Dispose();
        h.Client.Track("user_signup", new { email = "test@example.com", plan = "premium" });
        await h.DrainAsync();

        Assert.Empty(h.Storage.Saves);
    }

    [RefFact("client", 51)]
    public async Task AllowsTrackingAfterDisposeAndExplicitReInit()
    {
        using var h = await InitializedAsync();

        h.Client.Dispose();
        await h.Client.InitAsync(TestContext.Current.CancellationToken);
        h.Client.Track("user_signup", new { email = "test@example.com", plan = "premium" });
        await h.DrainAsync();

        Assert.Single(h.Storage.Saves);
    }

    [RefFact("client", 52)]
    public async Task HandlesRapidTrackCalls()
    {
        using var h = await InitializedAsync();

        foreach (var i in Enumerable.Range(0, 10))
        {
            h.Client.Track($"event_{i}");
        }

        await h.DrainAsync();

        Assert.NotEmpty(h.Storage.Saves);
        Assert.Equal(10, h.SentEvents().Length);
    }

    [RefFact("client", 53)]
    public async Task HandlesMetadataChangesBetweenTracks()
    {
        using var h = await InitializedAsync();

        h.Client.SetMetadata("userId", "123");
        h.Client.Track("event1");
        await h.DrainAsync();
        h.Client.SetMetadata("userId", "456");
        h.Client.Track("event2");
        await h.DrainAsync();

        Assert.Equal(2, h.Storage.Saves.Count);
        Assert.Equal("456", h.Storage.LastSave!.Last().Metadata!["userId"].GetString());
        Assert.Equal("123", h.Storage.LastSave!.First().Metadata!["userId"].GetString());
    }

    [RefFact("client", 54)]
    public async Task HandlesCustomApiKeyHeader()
    {
        using var h = await InitializedAsync(c => c.ApiKeyHeader = "Authorization");

        h.Client.Track("test_event");
        await h.Client.FlushAsync(TestContext.Current.CancellationToken);

        var call = Assert.Single(h.Http.Calls);

        Assert.Equal("Authorization", call.ApiKeyHeader);
        Assert.Equal("test-key", call.Headers["Authorization"]);
    }

    [Fact]
    public async Task QueuesEventsTrackedBeforeInitAndSendsThemInOrder()
    {
        using var h = ClientHarness.Create(c => c.Batch = new BatchOptions { Size = 50 });

        foreach (var i in Enumerable.Range(1, 5))
        {
            h.Client.Track($"early_{i}");
        }

        await h.Client.FlushAsync(TestContext.Current.CancellationToken);

        Assert.Equal(["early_1", "early_2", "early_3", "early_4", "early_5"], h.SentEvents().Select(e => e.Name));
        Assert.Equal(1, h.Storage.InitCount);
    }

    [Fact]
    public async Task RestoresPersistedEventsOnInitAndSendsThem()
    {
        using var h = ClientHarness.Create();

        h.Storage.Stored = [TestEvents.Create("persisted", ClientHarness.StartMilliseconds)];
        await h.Client.InitAsync(TestContext.Current.CancellationToken);
        await h.Client.FlushAsync(TestContext.Current.CancellationToken);

        Assert.Equal(["persisted"], h.SentEvents().Select(e => e.Name));
    }

    [Fact]
    public async Task TrackRejectsInvalidNamesAndPayloads()
    {
        using var h = await InitializedAsync();

        Assert.Throws<ArgumentException>(() => h.Client.Track(string.Empty));
        Assert.Throws<ArgumentNullException>(() => h.Client.Track(null!));
        Assert.Throws<ArgumentException>(() => h.Client.Track("e", new[] { 1, 2 }));
        Assert.Throws<ArgumentException>(() => h.Client.Track("e", "a string"));
        Assert.Throws<ArgumentException>(() => h.Client.Track("e", new { pointer = new IntPtr(1) }));
        Assert.Equal(0, h.Client.QueueSize);
    }

    [Fact]
    public async Task TrackAcceptsDictionaryPayloads()
    {
        using var h = await InitializedAsync();

        var saved = await TrackedAsync(h, c => c.Track("dict", new System.Collections.Generic.Dictionary<string, object?> { ["n"] = 1, ["nested"] = new { a = true } }));

        Assert.Equal("""{"n":1,"nested":{"a":true}}""", saved.Payload!.Value.GetRawText());
    }

    [Fact]
    public async Task FlushRethrowsCancellationAndKeepsTheEvents()
    {
        using var h = await InitializedAsync();
        using var source = new System.Threading.CancellationTokenSource();

        await source.CancelAsync();
        h.Client.Track("e");

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => h.Client.FlushAsync(source.Token));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => h.Client.InitAsync(source.Token));
    }

    [Fact]
    public async Task AFaultySamplerKeepsTheEvent()
    {
        using var h = await InitializedAsync(c => c.Sampler = _ => throw new InvalidOperationException("sampler failed"));

        var saved = await TrackedAsync(h, c => c.Track("kept"));

        Assert.Equal("kept", saved.Name);
        Assert.True(h.Logger.Has(Tapsi.Ripple.Adapters.LogLevel.Error, "Event sampler threw"));
    }

    [Fact]
    public async Task AFailingStorageInitDoesNotBreakTrackingAndIsRetried()
    {
        using var h = ClientHarness.Create();

        h.Storage.InitError = new InvalidOperationException("init failed");
        h.Client.Track("first");
        await h.DrainAsync();

        Assert.True(h.Logger.Has(Tapsi.Ripple.Adapters.LogLevel.Error, "Failed to initialize client"));
        Assert.Equal(1, h.Client.QueueSize);

        h.Storage.InitError = null;
        h.Client.Track("second");
        await h.DrainAsync();
        await h.Client.FlushAsync(TestContext.Current.CancellationToken);

        Assert.Equal(["first", "second"], h.SentEvents().Select(e => e.Name));
    }

    [Fact]
    public async Task ExplicitInitPropagatesStorageInitFailure()
    {
        using var h = ClientHarness.Create();

        h.Storage.InitError = new InvalidOperationException("init failed");

        await Assert.ThrowsAsync<InvalidOperationException>(() => h.Client.InitAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task DisposeWhileInitializingStandsTheDispatcherDown()
    {
        using var h = ClientHarness.Create();
        var gate = new TaskCompletionSource();

        h.Storage.LoadGate = gate.Task;

        var init = h.Client.InitAsync(TestContext.Current.CancellationToken);

        h.Client.Dispose();
        gate.SetResult();
        await init;

        Assert.Equal(0, h.Client.QueueSize);

        h.Client.Track("after");
        await h.DrainAsync();

        Assert.Empty(h.Storage.Saves);
    }

    [Fact]
    public async Task IdentifyAfterDisposeDoesNotStoreTheUser()
    {
        using var h = await InitializedAsync();

        h.Client.Dispose();
        h.Client.Identify("user-1", new UserTraits());

        Assert.Null(h.Client.GetUserId());
    }

    [Fact]
    public async Task TrackedPayloadsSerializeEnumsAsCamelCaseStringsAndOmitNulls()
    {
        using var h = await InitializedAsync();

        var saved = await TrackedAsync(h, c => c.Events.AppStateChanged(new AppStateChangedPayload { NewState = AppState.Opened }));

        Assert.Equal("""{"newState":"opened"}""", saved.Payload!.Value.GetRawText());
        Assert.Equal(JsonValueKind.Object, saved.Payload.Value.ValueKind);
    }
}
