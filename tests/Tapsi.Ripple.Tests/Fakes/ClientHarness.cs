using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Time.Testing;

namespace Tapsi.Ripple.Tests.Fakes;

/// <summary>A client wired to fakes and a fake clock, so tests never wait on real time.</summary>
internal sealed class ClientHarness : IDisposable
{
    internal const long StartMilliseconds = 1_700_000_000_000;

    private ClientHarness(ConfigBuilder config)
    {
        Config = config;
        Http = (FakeHttpAdapter)config.Http!;
        Storage = (FakeStorageAdapter)config.Storage;
        Logger = new FakeLogger();
        config.Logger = Logger;
        Time = new FakeTimeProvider(DateTimeOffset.FromUnixTimeMilliseconds(StartMilliseconds));
        Client = new RippleClient(config.Build(), Time, () => 0);
    }

    internal ConfigBuilder Config { get; }

    internal FakeHttpAdapter Http { get; }

    internal FakeStorageAdapter Storage { get; }

    internal FakeLogger Logger { get; }

    internal FakeTimeProvider Time { get; }

    internal RippleClient Client { get; }

    internal static ClientHarness Create(Action<ConfigBuilder>? configure = null)
    {
        var config = new ConfigBuilder();

        configure?.Invoke(config);

        return new ClientHarness(config);
    }

    /// <summary>Initializes the client, so later tracks go straight to the dispatcher.</summary>
    internal async Task<ClientHarness> InitializedAsync()
    {
        await Client.InitAsync();

        return this;
    }

    /// <summary>Waits for automatic initialization, background flushes, and persistence to finish.</summary>
    internal Task DrainAsync() => Client.DrainAsync();

    /// <summary>Gets the events from the most recent storage save, after draining background work.</summary>
    internal async Task<Event[]> SavedEventsAsync()
    {
        await DrainAsync();

        return Storage.LastSave ?? [];
    }

    /// <summary>Gets every event delivered through the HTTP adapter, in order.</summary>
    internal Event[] SentEvents() => [.. Http.Calls.SelectMany(call => call.Events)];

    public void Dispose() => Client.Dispose();
}
