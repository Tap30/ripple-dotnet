using System.Threading;
using System.Threading.Tasks;

namespace Tapsi.Ripple.Adapters;

/// <summary>Sends batches of events to the Ripple endpoint. Implement this interface to use a custom HTTP stack.</summary>
public interface IHttpAdapter
{
    /// <summary>Sends a batch of events.</summary>
    /// <param name="context">The endpoint, events, and headers to send.</param>
    /// <param name="cancellationToken">Cancelled when the client is disposed or the flush is cancelled.</param>
    /// <returns>The HTTP response. Throw for network errors (they are retried); return the status for any HTTP response.</returns>
    Task<HttpResponse> SendAsync(HttpAdapterContext context, CancellationToken cancellationToken);
}
