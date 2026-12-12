using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace Tapsi.Ripple.Tests.Integration;

/// <summary>
/// Test-only handler that rewrites <c>https://localhost</c> to the plain-HTTP loopback server. The SDK itself stays
/// HTTPS-only: tests configure an <c>https://localhost/...</c> endpoint and this handler redirects the request.
/// </summary>
internal sealed class SchemeRewriteHandler : DelegatingHandler
{
    private readonly int _port;

    internal SchemeRewriteHandler(int port)
        : base(new HttpClientHandler())
    {
        _port = port;
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (request.RequestUri is { Host: "localhost" } uri)
        {
            request.RequestUri = new UriBuilder(uri) { Scheme = Uri.UriSchemeHttp, Host = "127.0.0.1", Port = _port }.Uri;
        }

        return base.SendAsync(request, cancellationToken);
    }
}
