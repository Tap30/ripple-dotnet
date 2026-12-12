using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Tapsi.Ripple.Adapters;
using Tapsi.Ripple.Events;
using Tapsi.Ripple.Tests.Fakes;
using Xunit;

namespace Tapsi.Ripple.Tests;

/// <summary>Ports of the Kotlin <c>RippleClientTest</c> cases that are not already covered by the TypeScript suite.</summary>
public class ClientKotlinParityTests
{
    private static ClientHarness CreateBatchOfOne() => ClientHarness.Create(c => c.Batch = new BatchOptions { Size = 1 });

    [RefFact("kt-client", 1)]
    public async Task TrackInitializesClientAndSendsTypedEventWithMetadataIdsPlatformAndSdk()
    {
        using var h = CreateBatchOfOne();

        h.Client.SetMetadata("global", "metadata");
        h.Client.Track("typed", new { key = "value" }, "schema-1");
        await h.DrainAsync();

        var sent = Assert.Single(h.SentEvents());

        Assert.Equal("typed", sent.Name);
        Assert.Equal("value", sent.Payload!.Value.GetProperty("key").GetString());
        Assert.Equal("metadata", Assert.Single(sent.Metadata!).Value.GetString());
        Assert.Equal(Platform.Server, sent.Platform);
        Assert.Equal("ripple-dotnet", sent.Sdk.Name);
        Assert.Equal(h.Client.GetAnonymousId(), sent.AnonymousId);
        Assert.False(string.IsNullOrEmpty(sent.EventId));
        Assert.Equal("schema-1", sent.SchemaVersion);
        Assert.False(string.IsNullOrEmpty(h.Client.GetAnonymousId()));
        Assert.Equal(1, h.Storage.InitCount);
    }

    [RefFact("kt-client", 2)]
    public async Task UntypedTrackConvertsMapPayloadToJsonObject()
    {
        using var h = CreateBatchOfOne();

        h.Client.Track("untyped", new Dictionary<string, object?> { ["nested"] = new Dictionary<string, object?> { ["count"] = 2 } });
        await h.DrainAsync();

        var sent = Assert.Single(h.SentEvents());

        Assert.Equal("untyped", sent.Name);
        Assert.Equal(2, sent.Payload!.Value.GetProperty("nested").GetProperty("count").GetInt32());
    }

    [RefFact("kt-client", 3)]
    public async Task UntypedTrackAcceptsNameOnlyAndNullPayload()
    {
        using var h = CreateBatchOfOne();

        h.Client.Track("name.only");
        await h.DrainAsync();

        var sent = Assert.Single(h.SentEvents());

        Assert.Equal("name.only", sent.Name);
        Assert.Null(sent.Payload);
        Assert.Null(sent.SchemaVersion);
    }

    [RefFact("kt-client", 4)]
    public async Task ADefaultClientUsesGeneratedIdsTheDotNetSdkInfoAndTheServerPlatform()
    {
        using var h = CreateBatchOfOne();

        h.Client.Track("created", new { source = "factory" });
        await h.DrainAsync();

        var sent = Assert.Single(h.SentEvents());

        Assert.Equal("created", sent.Name);
        Assert.Equal("factory", sent.Payload!.Value.GetProperty("source").GetString());
        Assert.Equal(Platform.Server, sent.Platform);
        Assert.Equal("ripple-dotnet", sent.Sdk.Name);
        Assert.False(string.IsNullOrEmpty(sent.AnonymousId));
        Assert.False(string.IsNullOrEmpty(sent.EventId));
    }

    [RefFact("kt-client", 5)]
    public async Task ACreatedClientCanDisposeAndReinitializeWithTheAnonymousIdStayingEmpty()
    {
        using var h = ClientHarness.Create();

        await h.Client.InitAsync(TestContext.Current.CancellationToken);

        var first = h.Client.GetAnonymousId();

        h.Client.Dispose();
        await h.Client.InitAsync(TestContext.Current.CancellationToken);

        Assert.False(string.IsNullOrEmpty(first));

        // Per the contract (and TypeScript), dispose clears the anonymous ID and init does not regenerate it.
        Assert.Equal(string.Empty, h.Client.GetAnonymousId());
    }

    [RefFact("kt-client", 6)]
    public async Task IdentifyStoresUserIdAndEmitsPredefinedEvent()
    {
        using var h = CreateBatchOfOne();

        h.Client.Identify("user-1", new UserTraits { Email = "u@example.test" });
        await h.DrainAsync();

        var sent = Assert.Single(h.SentEvents());

        Assert.Equal("user-1", h.Client.GetUserId());
        Assert.Equal("user_identified", sent.Name);
        Assert.Equal("user-1", sent.UserId);
        Assert.Equal("user-1", sent.Payload!.Value.GetProperty("userId").GetString());
        Assert.Equal("u@example.test", sent.Payload.Value.GetProperty("traits").GetProperty("email").GetString());
    }

    [RefFact("kt-client", 7)]
    public async Task PredefinedConvenienceMethodsEmitExpectedEventNames()
    {
        using var h = CreateBatchOfOne();

        h.Client.Clicked(new ClickedPayload { ElementId = "button" });
        h.Client.Viewed(new ViewedPayload { ElementId = "card" });
        h.Client.Screen(new ScreenPayload { Title = "Home", Url = "https://example.test/home" });
        h.Client.Events.AppStateChanged(new AppStateChangedPayload { NewState = AppState.Opened, PreviousState = AppState.Closed });
        h.Client.Events.AppStateChanged(new AppStateChangedPayload { NewState = AppState.Closed, PreviousState = AppState.Opened });
        await h.DrainAsync();

        var sent = h.SentEvents();

        Assert.Equal(["clicked", "viewed", "screened", "app_state_changed", "app_state_changed"], sent.Select(e => e.Name));

        var appState = sent.Where(e => e.Name == "app_state_changed").ToArray();

        Assert.Equal("opened", appState[0].Payload!.Value.GetProperty("newState").GetString());
        Assert.Equal("closed", appState[0].Payload!.Value.GetProperty("previousState").GetString());
        Assert.Equal("closed", appState[1].Payload!.Value.GetProperty("newState").GetString());
        Assert.Equal("opened", appState[1].Payload!.Value.GetProperty("previousState").GetString());
    }

    [RefFact("kt-client", 8)]
    public async Task EventsNamespaceEmitsPredefinedEventThroughClient()
    {
        using var h = CreateBatchOfOne();

        h.Client.Events.ProductClicked(new ProductClickedPayload
        {
            Product = new Product { ProductId = "p1", Price = new Money { Amount = 10, Currency = "IRR" } },
        });
        await h.DrainAsync();

        Assert.Equal("product_clicked", Assert.Single(h.SentEvents()).Name);
    }

    [RefFact("kt-client", 13)]
    public void MetadataCanBeReadAndIsClearedOnDispose()
    {
        using var h = ClientHarness.Create();

        Assert.Null(h.Client.GetMetadata());

        h.Client.SetMetadata("key", "value");
        h.Client.SetMetadata("other", 2);

        Assert.Equal(new Dictionary<string, object?> { ["key"] = "value", ["other"] = 2 }, h.Client.GetMetadata());

        h.Client.Dispose();

        Assert.Null(h.Client.GetMetadata());
    }

    [RefFact("kt-client", 14)]
    public async Task FlushBeforeInitializationIsIgnoredAndQueueSizeStartsAtZero()
    {
        using var h = ClientHarness.Create();

        await h.Client.FlushAsync(TestContext.Current.CancellationToken);

        Assert.Equal(0, h.Client.QueueSize);
        Assert.Equal(0, h.Http.CallCount);
        Assert.Equal(0, h.Storage.InitCount);
    }

    [RefFact("kt-client", 15)]
    public async Task FlushAfterInitializationSendsQueuedEvent()
    {
        using var h = ClientHarness.Create(c => c.Batch = new BatchOptions { Size = 10 });

        h.Client.Track("queued", new Dictionary<string, object?> { ["x"] = 1 });
        await h.DrainAsync();

        Assert.Equal(1, h.Client.QueueSize);

        await h.Client.FlushAsync(TestContext.Current.CancellationToken);

        Assert.Equal("queued", Assert.Single(h.SentEvents()).Name);
        Assert.Equal(0, h.Client.QueueSize);
    }

    [RefFact("kt-client", 16)]
    public async Task TrackAfterDisposeIsIgnoredAndLogged()
    {
        using var h = CreateBatchOfOne();

        h.Client.Dispose();
        h.Client.Track("ignored", new Dictionary<string, object?> { ["x"] = 1 });
        await h.DrainAsync();

        Assert.Equal(0, h.Http.CallCount);
        Assert.True(h.Logger.Has(LogLevel.Warn, "Cannot track event: Client has been disposed"));
    }

    [RefFact("kt-client", 17)]
    public async Task DisposeResetsIdentityAndKeepsAlreadyPersistedEvents()
    {
        using var h = ClientHarness.Create(c => c.Batch = new BatchOptions { Size = 10 });

        h.Client.SetMetadata("key", "value");
        h.Client.Track("queued", new Dictionary<string, object?> { ["x"] = 1 });
        await h.DrainAsync();
        h.Client.Identify("user-1", new UserTraits());
        h.Client.Dispose();

        // The contract (and TypeScript) clear identity on dispose and send nothing; the snapshot persisted when
        // the event was enqueued is what storage keeps.
        Assert.Equal(string.Empty, h.Client.GetAnonymousId());
        Assert.Null(h.Client.GetUserId());
        Assert.Null(h.Client.GetMetadata());
        Assert.Contains(h.Storage.Saves, saved => saved.Any(e => e.Name == "queued"));
        Assert.Equal(0, h.Http.CallCount);
    }

    [RefFact("kt-client", 18)]
    public async Task ExplicitInitSupportsReinitializationAfterDispose()
    {
        using var h = ClientHarness.Create();

        await h.Client.InitAsync(TestContext.Current.CancellationToken);

        var first = h.Client.GetAnonymousId();

        h.Client.Dispose();
        await h.Client.InitAsync(TestContext.Current.CancellationToken);

        Assert.False(string.IsNullOrEmpty(first));
        Assert.Equal(string.Empty, h.Client.GetAnonymousId());
        Assert.Equal(2, h.Storage.InitCount);
    }

    [RefFact("kt-client", 19)]
    public void IdGeneratorReturnsUniqueNonBlankIds()
    {
        var first = IdGenerator.Generate();
        var second = IdGenerator.Generate();

        Assert.False(string.IsNullOrWhiteSpace(first));
        Assert.NotEqual(first, second);
    }
}
