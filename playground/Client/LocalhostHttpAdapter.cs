using Tapsi.Ripple.Adapters;

namespace Playground.Client;

/// <summary>
/// The SDK only accepts HTTPS endpoints, but the playground server speaks plain HTTP. This adapter keeps the
/// configured endpoint HTTPS (<c>https://localhost:PORT</c>) and downgrades the request to HTTP on the wire.
/// </summary>
internal sealed class LocalhostHttpAdapter : IHttpAdapter
{
    private readonly HttpClientAdapter _inner = new(new HttpClient(new Rewrite()));

    public Task<HttpResponse> SendAsync(HttpAdapterContext context, CancellationToken cancellationToken) =>
        _inner.SendAsync(context, cancellationToken);

    private sealed class Rewrite : DelegatingHandler
    {
        public Rewrite() : base(new HttpClientHandler())
        {
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (request.RequestUri is { Host: "localhost" } uri)
            {
                request.RequestUri = new UriBuilder(uri) { Scheme = Uri.UriSchemeHttp }.Uri;
            }

            return base.SendAsync(request, cancellationToken);
        }
    }
}
