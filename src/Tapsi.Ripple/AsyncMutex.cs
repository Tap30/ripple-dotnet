using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Tapsi.Ripple;

/// <summary>Thrown to waiters when an <see cref="AsyncMutex"/> is released (disposed).</summary>
internal sealed class MutexDisposedException : InvalidOperationException
{
    internal MutexDisposedException()
        : base("Mutex has been disposed")
    {
    }
}

/// <summary>
/// A FIFO asynchronous mutex. Unlike <see cref="System.Threading.SemaphoreSlim"/>, <see cref="Release"/> rejects
/// every queued waiter so that disposal can never leave a task waiting forever.
/// </summary>
internal sealed class AsyncMutex
{
    private readonly object _gate = new();
    private Queue<TaskCompletionSource> _waiters = new();
    private bool _isLocked;
    private bool _disposed;
    private int _generation;

    /// <summary>Gets a value indicating whether the mutex is currently held.</summary>
    internal bool IsLocked
    {
        get
        {
            lock (_gate)
            {
                return _isLocked;
            }
        }
    }

    /// <summary>Runs a task while holding the lock and always releases the lock afterwards.</summary>
    internal async Task<T> RunAtomicAsync<T>(Func<Task<T>> task)
    {
        var generation = await AcquireAsync().ConfigureAwait(false);

        try
        {
            return await task().ConfigureAwait(false);
        }
        finally
        {
            ReleaseLock(generation);
        }
    }

    /// <summary>Runs a task while holding the lock and always releases the lock afterwards.</summary>
    internal async Task RunAtomicAsync(Func<Task> task)
    {
        await RunAtomicAsync<object?>(async () =>
        {
            await task().ConfigureAwait(false);

            return null;
        }).ConfigureAwait(false);
    }

    /// <summary>Force-releases the mutex and rejects every queued waiter with <see cref="MutexDisposedException"/>.</summary>
    internal void Release()
    {
        Queue<TaskCompletionSource> rejected;

        lock (_gate)
        {
            _disposed = true;
            _isLocked = false;
            _generation++;
            rejected = _waiters;
            _waiters = new Queue<TaskCompletionSource>();
        }

        foreach (var waiter in rejected)
        {
            waiter.SetException(new MutexDisposedException());
        }
    }

    /// <summary>Re-arms a released mutex so it can be used again.</summary>
    internal void Reset()
    {
        lock (_gate)
        {
            _disposed = false;
            _isLocked = false;
            _generation++;
            _waiters = new Queue<TaskCompletionSource>();
        }
    }

    private Task<int> AcquireAsync()
    {
        TaskCompletionSource waiter;
        int generation;

        lock (_gate)
        {
            if (_disposed)
            {
                return Task.FromException<int>(new MutexDisposedException());
            }

            if (!_isLocked)
            {
                _isLocked = true;

                return Task.FromResult(_generation);
            }

            waiter = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            generation = _generation;
            _waiters.Enqueue(waiter);
        }

        return WaitAsync(waiter, generation);
    }

    private static async Task<int> WaitAsync(TaskCompletionSource waiter, int generation)
    {
        await waiter.Task.ConfigureAwait(false);

        return generation;
    }

    private void ReleaseLock(int generation)
    {
        TaskCompletionSource? next = null;

        lock (_gate)
        {
            // A lock acquired before Release()/Reset() belongs to a previous generation: it was already
            // force-released, so finishing late must not unlock whoever holds the mutex now.
            if (generation != _generation)
            {
                return;
            }

            if (_waiters.Count > 0)
            {
                next = _waiters.Dequeue();
            }
            else
            {
                _isLocked = false;
            }
        }

        next?.SetResult();
    }
}
