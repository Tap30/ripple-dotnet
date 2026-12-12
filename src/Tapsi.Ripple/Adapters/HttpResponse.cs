using System.Text.Json;

namespace Tapsi.Ripple.Adapters;

/// <summary>The response returned by an <see cref="IHttpAdapter"/>.</summary>
public sealed record HttpResponse
{
    /// <summary>Gets the HTTP status code.</summary>
    public required int Status { get; init; }

    /// <summary>Gets the optional parsed response body.</summary>
    public JsonElement? Data { get; init; }
}
