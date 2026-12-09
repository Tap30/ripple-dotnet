using System;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Text.Json;
using System.Threading.Tasks;
using Tapsi.Ripple.Adapters;
using Tapsi.Ripple.Tests.Fakes;
using Xunit;

namespace Tapsi.Ripple.Tests;

public class LifecycleTests
{
    private static AssemblyBuilder AssemblyWithVersion(string? version)
    {
        var builder = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName($"Versioned{Guid.NewGuid():N}"), AssemblyBuilderAccess.Run);

        if (version is not null)
        {
            var constructor = typeof(AssemblyInformationalVersionAttribute).GetConstructor([typeof(string)])!;

            builder.SetCustomAttribute(new CustomAttributeBuilder(constructor, [version]));
        }

        return builder;
    }

    [Fact]
    public async Task FlushAfterDisposeReturnsQuietly()
    {
        using var h = ClientHarness.Create();

        await h.Client.InitAsync(TestContext.Current.CancellationToken);
        h.Client.Dispose();

        await h.Client.FlushAsync(TestContext.Current.CancellationToken);

        Assert.Equal(0, h.Http.CallCount);
    }

    [Fact]
    public async Task InitCallsThatWaitOnTheMutexReturnOnceAnotherCallInitialized()
    {
        using var h = ClientHarness.Create();
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        h.Storage.InitGate = gate.Task;

        var first = h.Client.InitAsync(TestContext.Current.CancellationToken);
        var second = h.Client.InitAsync(TestContext.Current.CancellationToken);
        var third = h.Client.InitAsync(TestContext.Current.CancellationToken);

        gate.SetResult();
        await Task.WhenAll(first, second, third);

        Assert.Equal(1, h.Storage.InitCount);
        Assert.Equal(1, h.Storage.LoadCount);
    }

    [Fact]
    public async Task ADrainWaitsForAnInFlightTelemetrySend()
    {
        using var h = ClientHarness.Create(c =>
        {
            c.Batch = new BatchOptions { Size = 1 };
            c.Telemetry = new TelemetryOptions { Endpoint = "https://telemetry.test.com/events", FlushInterval = TimeSpan.FromSeconds(30) };
        });
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        h.Http.Default = async (context, _) =>
        {
            if (context.Endpoint == "https://telemetry.test.com/events")
            {
                await gate.Task;
            }

            return new HttpResponse { Status = 200 };
        };

        h.Client.Track("e1");
        await h.DrainAsync();
        h.Client.Dispose();

        var drain = h.DrainAsync();

        Assert.False(drain.IsCompleted);

        gate.SetResult();
        await drain;

        Assert.Contains(h.Http.Calls, call => call.Endpoint == "https://telemetry.test.com/events");
    }

    [Fact]
    public async Task ADisposeRacingWithTrackDropsTheEventAndLogsIt()
    {
        RippleClient? client = null;

        // The sampler runs between building the event and queueing it: dispose the client right there.
        using var h = ClientHarness.Create(c => c.Sampler = _ =>
        {
            client!.Dispose();

            return true;
        });

        client = h.Client;
        await client.InitAsync(TestContext.Current.CancellationToken);

        client.Track("raced");
        await h.DrainAsync();

        Assert.Empty(h.Storage.Saves);
        Assert.Equal(1, h.Logger.Count(LogLevel.Warn, "Cannot track event: Client has been disposed"));
    }

    [Fact]
    public void AClientBuildsWithTheBuiltInHttpAndLoggerAdapters()
    {
        using var client = new RippleClient(new ConfigBuilder { Http = null, Logger = null }.Build());

        Assert.False(string.IsNullOrEmpty(client.GetAnonymousId()));
    }

    [Fact]
    public void TheSdkReportsItsNameAndAVersion()
    {
        Assert.Equal("ripple-dotnet", SdkVersion.Info.Name);
        Assert.False(string.IsNullOrWhiteSpace(SdkVersion.Info.Version));
    }

    [Theory]
    [InlineData("1.2.3", "1.2.3")]
    [InlineData("1.2.3+abcdef0", "1.2.3")]
    [InlineData("2.0.0-beta.1+build.5", "2.0.0-beta.1")]
    [InlineData("0.0.0-dev", "0.0.0-dev")]
    public void TheVersionStripsBuildMetadata(string informational, string expected) =>
        Assert.Equal(expected, SdkVersion.Resolve(AssemblyWithVersion(informational)));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void AMissingOrBlankVersionFallsBackToTheDevelopmentVersion(string? informational) =>
        Assert.Equal("0.0.0-dev", SdkVersion.Resolve(AssemblyWithVersion(informational)));

    [Fact]
    public void EventsSerializeWithTheContractFieldNamesAndExplicitNulls()
    {
        var evt = TestEvents.Create("e", eventId: "id-1");

        using var document = JsonDocument.Parse(Json.RippleJson.SerializeRequest([evt]));
        var json = document.RootElement.GetProperty("events")[0];

        Assert.Equal(
            ["name", "payload", "issuedAt", "eventId", "anonymousId", "userId", "schemaVersion", "metadata", "sdk", "platform"],
            json.EnumerateObject().Select(p => p.Name));
        Assert.Equal(JsonValueKind.Null, json.GetProperty("payload").ValueKind);
        Assert.Equal(JsonValueKind.Null, json.GetProperty("userId").ValueKind);
        Assert.Equal(JsonValueKind.Null, json.GetProperty("schemaVersion").ValueKind);
        Assert.Equal(JsonValueKind.Null, json.GetProperty("metadata").ValueKind);
        Assert.Equal(JsonValueKind.Null, json.GetProperty("platform").ValueKind);
        Assert.Equal("x.y.z", json.GetProperty("sdk").GetProperty("version").GetString());
    }

    [Fact]
    public void AStorageAdapterCanRoundTripEventsWithPlainSystemTextJson()
    {
        var evt = TestEvents.Create("e", userId: "u1", payload: new { a = 1 }) with
        {
            SchemaVersion = "1",
            Platform = Platform.Server,
            Metadata = new System.Collections.Generic.Dictionary<string, JsonElement> { ["k"] = JsonSerializer.SerializeToElement("v") },
        };

        var json = JsonSerializer.Serialize(new[] { evt });
        var restored = JsonSerializer.Deserialize<Event[]>(json)!;

        var only = Assert.Single(restored);

        Assert.Equal("e", only.Name);
        Assert.Equal("u1", only.UserId);
        Assert.Equal("1", only.SchemaVersion);
        Assert.Equal("""{"a":1}""", only.Payload!.Value.GetRawText());
        Assert.Equal("v", only.Metadata!["k"].GetString());
        Assert.Equal("server", only.Platform!.Type);
        Assert.Equal(evt.EventId, only.EventId);
        Assert.Equal(evt.IssuedAt, only.IssuedAt);
    }
}
