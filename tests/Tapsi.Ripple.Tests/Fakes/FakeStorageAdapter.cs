using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Tapsi.Ripple.Adapters;

namespace Tapsi.Ripple.Tests.Fakes;

/// <summary>A storage adapter that records every call and can be scripted to fail or to block.</summary>
internal sealed class FakeStorageAdapter : IStorageAdapter
{
    private readonly object _gate = new();
    private readonly List<Event[]> _saves = [];
    private int _saveCalls;
    private int _initCount;
    private int _loadCount;
    private int _clearCount;
    private int _closeCount;

    internal IReadOnlyList<Event> Stored { get; set; } = [];

    internal Exception? InitError { get; set; }

    internal Exception? SaveError { get; set; }

    /// <summary>Returns the exception to throw for the n-th (1-based) save call, or <see langword="null"/> to succeed.</summary>
    internal Func<int, Exception?>? SaveFailure { get; set; }

    internal Exception? LoadError { get; set; }

    internal Exception? CloseError { get; set; }

    /// <summary>When set, <see cref="InitAsync"/> waits for it, so tests can hold initialization in flight.</summary>
    internal Task? InitGate { get; set; }

    /// <summary>When set, <see cref="LoadAsync"/> waits for it, so tests can hold initialization in flight.</summary>
    internal Task? LoadGate { get; set; }

    /// <summary>When set, <see cref="SaveAsync"/> waits for it before recording, so tests can hold a save in flight.</summary>
    internal Task? SaveGate { get; set; }

    internal int InitCount => Volatile.Read(ref _initCount);

    internal int LoadCount => Volatile.Read(ref _loadCount);

    internal int ClearCount => Volatile.Read(ref _clearCount);

    internal int CloseCount => Volatile.Read(ref _closeCount);

    internal IReadOnlyList<Event[]> Saves
    {
        get
        {
            lock (_gate)
            {
                return [.. _saves];
            }
        }
    }

    internal Event[]? LastSave
    {
        get
        {
            lock (_gate)
            {
                return _saves.Count == 0 ? null : _saves[^1];
            }
        }
    }

    public async Task InitAsync()
    {
        Interlocked.Increment(ref _initCount);

        if (InitGate is { } gate)
        {
            await gate;
        }

        if (InitError is { } error)
        {
            throw error;
        }
    }

    public async Task SaveAsync(IReadOnlyList<Event> events)
    {
        var call = Interlocked.Increment(ref _saveCalls);

        if (SaveGate is { } gate)
        {
            await gate;
        }

        if (SaveError is { } error)
        {
            throw error;
        }

        if (SaveFailure?.Invoke(call) is { } failure)
        {
            throw failure;
        }

        lock (_gate)
        {
            _saves.Add([.. events]);
            Stored = [.. events];
        }
    }

    public async Task<IReadOnlyList<Event>> LoadAsync()
    {
        Interlocked.Increment(ref _loadCount);

        if (LoadGate is { } gate)
        {
            await gate;
        }

        return LoadError is { } error ? throw error : Stored;
    }

    public Task ClearAsync()
    {
        Interlocked.Increment(ref _clearCount);

        return Task.CompletedTask;
    }

    public Task CloseAsync()
    {
        Interlocked.Increment(ref _closeCount);

        return CloseError is { } error ? Task.FromException(error) : Task.CompletedTask;
    }
}
