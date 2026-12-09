using System.Threading.Tasks;
using Tapsi.Ripple.Adapters;
using Tapsi.Ripple.Tests.Fakes;
using Xunit;

namespace Tapsi.Ripple.Tests;

public class NoOpStorageTests
{
    [RefFact("node-noop-storage", 1)]
    public async Task InitsWithoutError()
    {
        var adapter = new NoOpStorageAdapter();

        await adapter.InitAsync();
        await adapter.InitAsync();
    }

    [RefFact("node-noop-storage", 2)]
    public async Task SavesWithoutError()
    {
        var adapter = new NoOpStorageAdapter();

        await adapter.SaveAsync([TestEvents.Create("test")]);
    }

    [RefFact("node-noop-storage", 3)]
    public async Task LoadsEmptyArray()
    {
        var adapter = new NoOpStorageAdapter();

        Assert.Empty(await adapter.LoadAsync());
    }

    [RefFact("node-noop-storage", 4)]
    public async Task ClearsWithoutError()
    {
        var adapter = new NoOpStorageAdapter();

        await adapter.ClearAsync();
    }

    [RefFact("node-noop-storage", 5)]
    public async Task ClosesWithoutError()
    {
        var adapter = new NoOpStorageAdapter();

        await adapter.CloseAsync();
        await adapter.CloseAsync();
    }
}
