using System;
using System.Linq;
using System.Threading.Tasks;
using Tapsi.Ripple.Adapters;
using Tapsi.Ripple.Tests.Fakes;
using Xunit;

namespace Tapsi.Ripple.Tests;

public class DispatcherConcurrencyTests
{
    /// <summary>Runs <paramref name="work"/> from <paramref name="workers"/> concurrent tasks, started together.</summary>
    internal static async Task RunConcurrentlyAsync(int workers, int iterations, Action<int, int> work)
    {
        using var start = new System.Threading.Barrier(workers);

        var tasks = Enumerable.Range(0, workers).Select(worker => Task.Factory.StartNew(
            () =>
            {
                start.SignalAndWait();

                for (var iteration = 0; iteration < iterations; iteration++)
                {
                    work(worker, iteration);
                }
            },
            System.Threading.CancellationToken.None,
            TaskCreationOptions.LongRunning,
            TaskScheduler.Default));

        await Task.WhenAll(tasks);
    }

    [RefFact("kt-concurrency", 3)]
    public async Task ConcurrentDispatcherEnqueueKeepsQueueConsistentBeforeFlush()
    {
        const int total = 300;
        using var h = DispatcherHarness.Create(o =>
        {
            o.Size = total + 1;
            o.MaxBufferSize = total + 1;
            o.Interval = TimeSpan.FromMinutes(1);
        });

        await RunConcurrentlyAsync(10, 30, (worker, iteration) => h.Dispatcher.Enqueue(h.Event($"queued.{worker}.{iteration}")));
        await h.Dispatcher.DrainAsync();

        Assert.Equal(total, h.Dispatcher.BufferSize);
        Assert.Equal(total, h.Recorder.Enqueues.Count);
        Assert.Equal(total, h.Recorder.Enqueues.Items.Max(info => info.BufferSize));
    }

    [RefFact("kt-concurrency", 4)]
    public async Task ConcurrentForcedFlushesSendAQueuedBatchOnce()
    {
        using var h = DispatcherHarness.Create(o =>
        {
            o.Size = 100;
            o.MaxBufferSize = 100;
            o.Interval = TimeSpan.FromMinutes(1);
        });
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        h.Http.EnqueueStep(async (_, _) =>
        {
            entered.TrySetResult();
            await release.Task;

            return new HttpResponse { Status = 200 };
        });

        for (var i = 0; i < 20; i++)
        {
            h.Dispatcher.Enqueue(h.Event($"flush-{i}"));
        }

        var flushes = Enumerable.Range(0, 8).Select(_ => Task.Run(() => h.Dispatcher.FlushAsync())).ToArray();

        await entered.Task;
        release.SetResult();
        await Task.WhenAll(flushes);
        await h.Dispatcher.DrainAsync();

        Assert.Equal(1, h.Http.CallCount);
        Assert.Equal(20, h.Http.Calls[0].Events.Count);
        Assert.Equal(0, h.Dispatcher.BufferSize);
    }

    [RefFact("kt-concurrency", 5)]
    public async Task DisposeRacingWithEnqueueIsIdempotentAndLeavesDispatcherDrained()
    {
        using var h = DispatcherHarness.Create(o =>
        {
            o.Size = 500;
            o.MaxBufferSize = 500;
            o.Interval = TimeSpan.FromMinutes(1);
        });

        await RunConcurrentlyAsync(12, 25, (worker, iteration) =>
        {
            if (worker % 4 == 0 && iteration == 0)
            {
                h.Dispatcher.Dispose();
            }
            else
            {
                h.Dispatcher.Enqueue(h.Event($"race.{worker}.{iteration}"));
            }
        });

        h.Dispatcher.Dispose();
        await h.Dispatcher.DrainAsync();

        Assert.Equal(0, h.Dispatcher.BufferSize);
        Assert.All(h.Storage.Saves, saved => Assert.True(saved.Length <= 500));
    }
}
