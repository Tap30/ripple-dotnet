using System;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Tapsi.Ripple.Json;

namespace Tapsi.Ripple.Adapters;

/// <summary>
/// The built-in <see cref="IHttpAdapter"/>, backed by <see cref="HttpClient"/>. Pass your own client to control
/// timeouts, proxies, and handlers; otherwise a shared client with a 30 second timeout is used.
/// </summary>
public sealed class HttpClientAdapter : IHttpAdapter
{
    private static readonly HttpClient _sharedClient = new() { Timeout = TimeSpan.FromSeconds(30) };

    private readonly HttpClient _client;

    /// <summary>Initializes a new instance of the <see cref="HttpClientAdapter"/> class.</summary>
    /// <param name="httpClient">The client to use. When <see langword="null"/>, a shared default client is used.</param>
    public HttpClientAdapter(HttpClient? httpClient = null)
    {
        _client = httpClient ?? _sharedClient;
    }

    /// <inheritdoc />
    public async Task<HttpResponse> SendAsync(HttpAdapterContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        using var request = new HttpRequestMessage(HttpMethod.Post, context.Endpoint)
        {
            Content = new ByteArrayContent(RippleJson.SerializeRequest(context.Events)),
        };

        request.Content.Headers.ContentType = new("application/json");

        foreach (var (name, value) in context.Headers)
        {
            if (!string.Equals(name, "Content-Type", StringComparison.OrdinalIgnoreCase))
            {
                request.Headers.TryAddWithoutValidation(name, value);
            }
        }

        using var response = await _client.SendAsync(request, cancellationToken).ConfigureAwait(false);

        var status = (int)response.StatusCode;
        var isEmpty = status == 204 || response.Content.Headers.ContentLength == 0;

        return new HttpResponse
        {
            Status = status,
            Data = isEmpty ? null : await TryReadJsonAsync(response, cancellationToken).ConfigureAwait(false),
        };
    }

    private static async Task<JsonElement?> TryReadJsonAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
            using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken).ConfigureAwait(false);

            return document.RootElement.Clone();
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
