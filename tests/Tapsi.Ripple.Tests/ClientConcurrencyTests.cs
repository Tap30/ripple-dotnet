using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Tapsi.Ripple.Tests.Fakes;
using Xunit;

namespace Tapsi.Ripple.Tests;

public class ClientConcurrencyTests
{
    private static void Large(ConfigBuilder c, int events)
    {
        c.Batch = new BatchOptions { Size = events + 1, Interval = TimeSpan.FromMinutes(1) };
        c.MaxBufferSize = events + 1;
    }

    [RefFact("kt-concurrency", 1)]
    public async Task ConcurrentTrackCallsInitializeOnceAndPreserveAllEvents()
    {
        const int total = 200;
        using var h = ClientHarness.Create(c => Large(c, total));

        await DispatcherConcurrencyTests.RunConcurrentlyAsync(
            8,
            25,
            (worker, iteration) => h.Client.Track($"concurrent.{worker}.{iteration}", new Dictionary<string, object?> { ["worker"] = worker, ["iteration"] = iteration }));

        await h.DrainAsync();

        Assert.Equal(total, h.Client.QueueSize);
        Assert.Equal(1, h.Storage.InitCount);

        await h.Client.FlushAsync(TestContext.Current.CancellationToken);

        var sent = h.SentEvents();

        Assert.Equal(total, sent.Length);
        Assert.Equal(total, sent.Select(e => e.Name).Distinct().Count());
        Assert.Equal(total, sent.Select(e => e.EventId).Distinct().Count());
        Assert.All(sent, e => Assert.False(string.IsNullOrWhiteSpace(e.AnonymousId)));
    }

    [RefFact("kt-concurrency", 2)]
    public async Task ConcurrentMetadataWritesAndTracksKeepCompleteMetadataSnapshot()
    {
        const int workers = 6;
        const int iterations = 20;
        const int totalKeys = workers * iterations;
        using var h = ClientHarness.Create(c => Large(c, totalKeys));

        await DispatcherConcurrencyTests.RunConcurrentlyAsync(workers, iterations, (worker, iteration) =>
        {
            h.Client.SetMetadata($"key-{worker}-{iteration}", $"{worker}-{iteration}");

            foreach (var (key, value) in h.Client.GetMetadata() ?? new Dictionary<string, object?>())
            {
                Assert.StartsWith("key-", key, StringComparison.Ordinal);
                Assert.IsType<string>(value);
            }

            h.Client.Track($"metadata.{worker}.{iteration}");
        });

        await h.DrainAsync();

        var metadata = h.Client.GetMetadata()!;
        var expected = Enumerable.Range(0, workers).SelectMany(w => Enumerable.Range(0, iterations).Select(i => $"key-{w}-{i}")).ToHashSet();

        Assert.Equal(totalKeys, h.Client.QueueSize);
        Assert.Equal(totalKeys, metadata.Count);
        Assert.True(expected.SetEquals(metadata.Keys));
    }

    [RefFact("kt-concurrency", 6)]
    public async Task TrackRacingWithDisposeDoesNotThrowOrLeakQueuedEvents()
    {
        using var h = ClientHarness.Create(c => Large(c, 500));

        await DispatcherConcurrencyTests.RunConcurrentlyAsync(10, 20, (worker, iteration) =>
        {
            if (worker == 0 && iteration % 5 == 0)
            {
                h.Client.Dispose();
            }
            else
            {
                h.Client.Track($"client.race.{worker}.{iteration}");
            }
        });

        h.Client.Dispose();
        await h.DrainAsync();

        Assert.Equal(0, h.Client.QueueSize);
        Assert.All(h.Storage.Saves, saved => Assert.True(saved.Length <= 500));
    }
}
