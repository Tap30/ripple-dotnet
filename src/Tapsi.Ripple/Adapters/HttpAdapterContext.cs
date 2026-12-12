using System.Collections.Generic;

namespace Tapsi.Ripple.Adapters;

/// <summary>Everything an <see cref="IHttpAdapter"/> needs to perform one request.</summary>
public sealed record HttpAdapterContext
{
    /// <summary>Gets the API endpoint URL.</summary>
    public required string Endpoint { get; init; }

    /// <summary>Gets the events to send.</summary>
    public required IReadOnlyList<Event> Events { get; init; }

    /// <summary>Gets the headers to include, including the API key header.</summary>
    public required IReadOnlyDictionary<string, string> Headers { get; init; }

    /// <summary>Gets the name of the header that carries the API key.</summary>
    public required string ApiKeyHeader { get; init; }
}
