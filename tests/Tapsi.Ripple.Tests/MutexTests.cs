using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Xunit;

namespace Tapsi.Ripple.Tests;

public class MutexTests
{
    private static TaskCompletionSource NewGate() => new(TaskCreationOptions.RunContinuationsAsynchronously);

    [RefFact("mutex", 1)]
    public async Task AllowsSingleTaskToRunImmediately()
    {
        var mutex = new AsyncMutex();
        var executed = false;

        await mutex.RunAtomicAsync(async () =>
        {
            executed = true;
            await Task.Yield();
        });

        Assert.True(executed);
    }

    [RefFact("mutex", 2)]
    public async Task SerializesConcurrentTasks()
    {
        var mutex = new AsyncMutex();
        var results = new List<int>();
        var gate = NewGate();

        var task1 = mutex.RunAtomicAsync(async () =>
        {
            await gate.Task;
            results.Add(1);
        });
        var task2 = mutex.RunAtomicAsync(async () =>
        {
            results.Add(2);
            await Task.Yield();
        });

        await Task.Yield();
        Assert.Empty(results);

        gate.SetResult();
        await Task.WhenAll(task1, task2);

        Assert.Equal([1, 2], results);
    }

    [RefFact("mutex", 3)]
    public async Task HandlesMultipleQueuedTasks()
    {
        var mutex = new AsyncMutex();
        var results = new List<int>();

        var tasks = Enumerable.Range(1, 5).Select(n => mutex.RunAtomicAsync(async () =>
        {
            await Task.Yield();
            results.Add(n);
        })).ToArray();

        await Task.WhenAll(tasks);

        Assert.Equal([1, 2, 3, 4, 5], results);
    }

    [RefFact("mutex", 4)]
    public async Task ReleasesLockEvenIfTaskThrowsError()
    {
        var mutex = new AsyncMutex();

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => mutex.RunAtomicAsync(() => throw new InvalidOperationException("Task failed")));

        Assert.Equal("Task failed", error.Message);
        Assert.False(mutex.IsLocked);
    }

    [RefFact("mutex", 5)]
    public async Task AllowsNextTaskAfterError()
    {
        var mutex = new AsyncMutex();
        var executed = false;

        await Assert.ThrowsAsync<InvalidOperationException>(() => mutex.RunAtomicAsync(() => throw new InvalidOperationException("First task failed")));
        await mutex.RunAtomicAsync(async () =>
        {
            executed = true;
            await Task.Yield();
        });

        Assert.True(executed);
    }

    [RefFact("mutex", 6)]
    public async Task ReturnsTaskResult()
    {
        var mutex = new AsyncMutex();

        var result = await mutex.RunAtomicAsync(() => Task.FromResult(42));

        Assert.Equal(42, result);
    }

    [RefFact("mutex", 7)]
    public async Task HandlesSynchronousTasks()
    {
        var mutex = new AsyncMutex();

        var result = await mutex.RunAtomicAsync(() => Task.FromResult("sync result"));

        Assert.Equal("sync result", result);
    }

    [RefFact("mutex", 8)]
    public async Task ReportsLockedStateCorrectly()
    {
        var mutex = new AsyncMutex();
        var started = NewGate();
        var gate = NewGate();

        Assert.False(mutex.IsLocked);

        var task = mutex.RunAtomicAsync(async () =>
        {
            Assert.True(mutex.IsLocked);
            started.SetResult();
            await gate.Task;
        });

        await started.Task;
        Assert.True(mutex.IsLocked);

        gate.SetResult();
        await task;

        Assert.False(mutex.IsLocked);
    }

    [RefFact("mutex", 9)]
    public async Task HandlesEmptyTaskQueue()
    {
        var mutex = new AsyncMutex();

        await mutex.RunAtomicAsync(() => Task.CompletedTask);

        Assert.False(mutex.IsLocked);
    }

    [RefFact("mutex", 10)]
    public async Task PreservesTaskExecutionOrderWithMixedSyncAndAsync()
    {
        var mutex = new AsyncMutex();
        var results = new List<string>();

        var task1 = mutex.RunAtomicAsync(() =>
        {
            results.Add("sync");

            return Task.CompletedTask;
        });
        var task2 = mutex.RunAtomicAsync(async () =>
        {
            await Task.Yield();
            results.Add("async");
        });
        var task3 = mutex.RunAtomicAsync(() =>
        {
            results.Add("sync2");

            return Task.CompletedTask;
        });

        await Task.WhenAll(task1, task2, task3);

        Assert.Equal(["sync", "async", "sync2"], results);
    }

    [RefFact("mutex", 11)]
    public async Task RejectsQueuedTasksWhenReleased()
    {
        var mutex = new AsyncMutex();
        var results = new List<string>();
        var started = NewGate();
        var gate = NewGate();

        var task1 = mutex.RunAtomicAsync(async () =>
        {
            started.SetResult();
            await gate.Task;
            results.Add("task1");
        });
        await started.Task;

        var task2 = mutex.RunAtomicAsync(() =>
        {
            results.Add("task2");

            return Task.CompletedTask;
        });
        var task3 = mutex.RunAtomicAsync(() =>
        {
            results.Add("task3");

            return Task.CompletedTask;
        });

        mutex.Release();
        gate.SetResult();
        await task1;

        await Assert.ThrowsAsync<MutexDisposedException>(() => task2);
        await Assert.ThrowsAsync<MutexDisposedException>(() => task3);
        Assert.Equal(["task1"], results);
        Assert.False(mutex.IsLocked);
    }

    [RefFact("mutex", 12)]
    public async Task RejectsNewTasksAfterDisposal()
    {
        var mutex = new AsyncMutex();

        mutex.Release();

        await Assert.ThrowsAsync<MutexDisposedException>(() => mutex.RunAtomicAsync(() => Task.FromResult("should not execute")));
    }

    [RefFact("mutex", 13)]
    public async Task RejectsNewTasksWithCorrectErrorMessage()
    {
        var mutex = new AsyncMutex();

        mutex.Release();

        var error = await Assert.ThrowsAsync<MutexDisposedException>(() => mutex.RunAtomicAsync(() => Task.FromResult("should not execute")));

        Assert.Equal("Mutex has been disposed", error.Message);
    }

    [RefFact("mutex", 14)]
    public async Task RejectsQueuedTasksAndNewTasksAfterDisposal()
    {
        var mutex = new AsyncMutex();
        var results = new List<string>();
        var started = NewGate();
        var gate = NewGate();

        var task1 = mutex.RunAtomicAsync(async () =>
        {
            started.SetResult();
            await gate.Task;
            results.Add("task1");
        });
        await started.Task;

        var task2 = mutex.RunAtomicAsync(() =>
        {
            results.Add("task2");

            return Task.CompletedTask;
        });

        mutex.Release();
        gate.SetResult();
        await task1;

        await Assert.ThrowsAsync<MutexDisposedException>(() => task2);
        Assert.Contains("task1", results);
        Assert.DoesNotContain("task2", results);

        await Assert.ThrowsAsync<MutexDisposedException>(() => mutex.RunAtomicAsync(() =>
        {
            results.Add("task3");

            return Task.CompletedTask;
        }));

        Assert.Single(results);
    }

    [RefFact("mutex", 15)]
    public async Task HandlesDisposalWithEmptyQueue()
    {
        var mutex = new AsyncMutex();

        mutex.Release();

        Assert.False(mutex.IsLocked);
        await Assert.ThrowsAsync<MutexDisposedException>(() => mutex.RunAtomicAsync(() => Task.FromResult("test")));
    }

    [RefFact("mutex", 16)]
    public async Task HandlesMultipleDisposalCallsSafely()
    {
        var mutex = new AsyncMutex();

        mutex.Release();
        mutex.Release();
        mutex.Release();

        await Assert.ThrowsAsync<MutexDisposedException>(() => mutex.RunAtomicAsync(() => Task.FromResult("test")));
    }

    [RefFact("mutex", 17)]
    public async Task AllowsReuseAfterReset()
    {
        var mutex = new AsyncMutex();
        var executed = false;

        mutex.Release();
        await Assert.ThrowsAsync<MutexDisposedException>(() => mutex.RunAtomicAsync(() => Task.FromResult("should not execute")));

        mutex.Reset();
        await mutex.RunAtomicAsync(() =>
        {
            executed = true;

            return Task.CompletedTask;
        });

        Assert.True(executed);
    }

    [RefFact("mutex", 18)]
    public async Task ResetsAllInternalState()
    {
        var mutex = new AsyncMutex();
        var started = NewGate();
        var gate = NewGate();

        var task1 = mutex.RunAtomicAsync(async () =>
        {
            started.SetResult();
            await gate.Task;
        });
        await started.Task;
        Assert.True(mutex.IsLocked);

        mutex.Release();
        mutex.Reset();
        Assert.False(mutex.IsLocked);

        // The task that was running when the mutex was force-released finishes late; it must not unlock
        // whoever holds the mutex afterwards.
        var secondStarted = NewGate();
        var secondGate = NewGate();
        var second = mutex.RunAtomicAsync(async () =>
        {
            secondStarted.SetResult();
            await secondGate.Task;
        });
        await secondStarted.Task;

        gate.SetResult();
        await task1;

        Assert.True(mutex.IsLocked);

        secondGate.SetResult();
        await second;

        var result = await mutex.RunAtomicAsync(() => Task.FromResult("works"));

        Assert.Equal("works", result);
    }

    [RefFact("mutex", 19)]
    public async Task HandlesResetWithoutPriorDisposal()
    {
        var mutex = new AsyncMutex();

        mutex.Reset();

        var result = await mutex.RunAtomicAsync(() => Task.FromResult("test"));

        Assert.Equal("test", result);
    }
}
