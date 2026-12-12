using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Tapsi.Ripple.Adapters;

/// <summary>A storage adapter that persists nothing. Events live only in memory.</summary>
public sealed class NoOpStorageAdapter : IStorageAdapter
{
    /// <inheritdoc />
    public Task InitAsync() => Task.CompletedTask;

    /// <inheritdoc />
    public Task SaveAsync(IReadOnlyList<Event> events) => Task.CompletedTask;

    /// <inheritdoc />
    public Task<IReadOnlyList<Event>> LoadAsync() => Task.FromResult<IReadOnlyList<Event>>(Array.Empty<Event>());

    /// <inheritdoc />
    public Task ClearAsync() => Task.CompletedTask;

    /// <inheritdoc />
    public Task CloseAsync() => Task.CompletedTask;
}
