using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace Tapsi.Ripple.Tests.Fakes;

/// <summary>A message handler that returns a scripted response and records what was sent.</summary>
internal sealed class StubHttpMessageHandler : HttpMessageHandler
{
    private readonly Func<HttpRequestMessage, HttpResponseMessage> _respond;

    internal StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) => _respond = respond;

    internal StubHttpMessageHandler(HttpStatusCode status, string? body = null)
        : this(_ => new HttpResponseMessage(status) { Content = new StringContent(body ?? string.Empty) })
    {
    }

    internal List<RecordedRequest> Requests { get; } = [];

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var header in request.Headers)
        {
            headers[header.Key] = string.Join(",", header.Value);
        }

        string? body = null;
        string? contentType = null;

        if (request.Content is { } content)
        {
            body = await content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            contentType = content.Headers.ContentType?.MediaType;
        }

        Requests.Add(new RecordedRequest(request.Method, request.RequestUri!, headers, body, contentType));

        return _respond(request);
    }

    internal sealed record RecordedRequest(HttpMethod Method, Uri Uri, Dictionary<string, string> Headers, string? Body, string? ContentType);
}
