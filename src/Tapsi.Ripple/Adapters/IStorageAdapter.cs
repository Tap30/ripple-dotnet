using System.Collections.Generic;
using System.Threading.Tasks;

namespace Tapsi.Ripple.Adapters;

/// <summary>
/// Persists events across failures and restarts. All methods must be idempotent and must handle errors gracefully.
/// </summary>
public interface IStorageAdapter
{
    /// <summary>Initializes the adapter and prepares its resources. Called before persisted events are restored.</summary>
    /// <returns>A task that completes when the adapter is ready.</returns>
    Task InitAsync();

    /// <summary>Persists the given events, replacing what was stored.</summary>
    /// <param name="events">The events to save.</param>
    /// <returns>A task that completes when the events are saved.</returns>
    /// <exception cref="StorageQuotaExceededException">Quota was exceeded and the oldest events were dropped after saving the rest.</exception>
    Task SaveAsync(IReadOnlyList<Event> events);

    /// <summary>Loads the persisted events.</summary>
    /// <returns>The persisted events, or an empty list when none are stored.</returns>
    Task<IReadOnlyList<Event>> LoadAsync();

    /// <summary>Removes every persisted event.</summary>
    /// <returns>A task that completes when storage is cleared.</returns>
    Task ClearAsync();

    /// <summary>Releases resources such as file handles or database connections.</summary>
    /// <returns>A task that completes when the adapter is closed.</returns>
    Task CloseAsync();
}
