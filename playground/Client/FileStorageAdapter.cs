using System.Text.Json;
using Tapsi.Ripple;
using Tapsi.Ripple.Adapters;

namespace Playground.Client;

/// <summary>Persists events to a JSON file, so unsent events survive a restart.</summary>
internal sealed class FileStorageAdapter(string path) : IStorageAdapter
{
    private readonly SemaphoreSlim _lock = new(1, 1);

    public Task InitAsync() => Task.CompletedTask;

    public async Task SaveAsync(IReadOnlyList<Event> events)
    {
        await _lock.WaitAsync();

        try
        {
            await File.WriteAllTextAsync(path, JsonSerializer.Serialize(events));
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<IReadOnlyList<Event>> LoadAsync()
    {
        await _lock.WaitAsync();

        try
        {
            if (!File.Exists(path))
            {
                return [];
            }

            try
            {
                return JsonSerializer.Deserialize<Event[]>(await File.ReadAllTextAsync(path)) ?? [];
            }
            catch (JsonException)
            {
                return [];
            }
        }
        finally
        {
            _lock.Release();
        }
    }

    public Task ClearAsync()
    {
        File.Delete(path);

        return Task.CompletedTask;
    }

    public Task CloseAsync() => Task.CompletedTask;
}
