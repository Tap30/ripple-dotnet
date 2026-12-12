using System;

namespace Tapsi.Ripple.Adapters;

/// <summary>Thrown by a storage adapter when its quota is exceeded and the oldest events were dropped.</summary>
public sealed class StorageQuotaExceededException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="StorageQuotaExceededException"/> class.</summary>
    /// <param name="saved">The number of events that were saved.</param>
    /// <param name="dropped">The number of oldest events that were dropped.</param>
    public StorageQuotaExceededException(int saved, int dropped)
        : base($"Storage quota exceeded: dropped {dropped} oldest events, saved {saved}")
    {
        Saved = saved;
        Dropped = dropped;
    }

    /// <summary>Gets the number of events that were saved.</summary>
    public int Saved { get; }

    /// <summary>Gets the number of oldest events that were dropped.</summary>
    public int Dropped { get; }
}
