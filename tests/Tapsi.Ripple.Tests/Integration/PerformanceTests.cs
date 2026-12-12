using System;
using System.Diagnostics;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using Tapsi.Ripple.Adapters;
using Tapsi.Ripple.Tests.Fakes;
using Xunit;

namespace Tapsi.Ripple.Tests.Integration;

/// <summary>
/// SC-007 and SC-008. These need real time (a stalled server) or real parallelism, so they are the only tests that do
/// not run on the fake clock.
/// </summary>
[Trait("Category", "Slow")]
public class PerformanceTests
{
    [Fact]
    public async Task TrackingStaysFastWhileTheServerIsStalled()
    {
        using var server = new LoopbackServer();
        var stall = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        server.Stall = stall.Task;

        using var client = new RippleClient(new RippleConfig
        {
            ApiKey = "k",
            Endpoint = "https://localhost/events",
            StorageAdapter = new NoOpStorageAdapter(),
            HttpAdapter = new HttpClientAdapter(new HttpClient(new SchemeRewriteHandler(server.Port))),
            LoggerAdapter = new NoOpLoggerAdapter(),
            BatchOptions = new BatchOptions { Size = 10 },
            MaxBufferSize = 5000,
        });

        await client.InitAsync(TestContext.Current.CancellationToken);

        // Warm up (JIT, first request in flight), then measure.
        for (var i = 0; i < 50; i++)
        {
            client.Track("warm");
        }

        const int measured = 2000;
        var durations = new double[measured];

        for (var i = 0; i < measured; i++)
        {
            var start = Stopwatch.GetTimestamp();

            client.Track("e", new { i });
            durations[i] = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        }

        Array.Sort(durations);

        var p99 = durations[(int)(measured * 0.99)];

        Assert.True(p99 < 50, $"p99 Track latency was {p99:F2} ms with a stalled server");
        Assert.True(server.RequestCount >= 1, "batches should be in flight against the stalled server");

        stall.SetResult();
    }

    [Fact]
    public async Task OneHundredThousandEventsFromSixteenProducersLoseNoneAndDuplicateNone()
    {
        const int producers = 16;
        const int perProducer = 6250;
        const int total = producers * perProducer;

        using var h = ClientHarness.Create(c =>
        {
            c.Batch = new BatchOptions { Size = 500, MaxPayloadSize = 1_000_000, Interval = TimeSpan.FromMinutes(1) };
            c.MaxBufferSize = total + 1;
        });

        await h.Client.InitAsync(TestContext.Current.CancellationToken);
        await DispatcherConcurrencyTests.RunConcurrentlyAsync(producers, perProducer, (producer, i) => h.Client.Track($"p{producer}.{i}"));
        await h.Client.FlushAsync(TestContext.Current.CancellationToken);
        await h.DrainAsync();

        var sent = h.SentEvents();
        var buffered = h.Client.QueueSize;

        Assert.Equal(total, sent.Length + buffered);
        Assert.Equal(0, buffered);
        Assert.Equal(total, sent.Select(e => e.EventId).Distinct().Count());
        Assert.Equal(total, sent.Select(e => e.Name).Distinct().Count());
    }
}
