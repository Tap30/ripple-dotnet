using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Tapsi.Ripple.Adapters;

namespace Tapsi.Ripple.Tests.Fakes;

/// <summary>An HTTP adapter with scripted responses: dequeues one scripted step per call, then falls back to <see cref="Default"/>.</summary>
internal sealed class FakeHttpAdapter : IHttpAdapter
{
    private readonly object _gate = new();
    private readonly Queue<Func<HttpAdapterContext, CancellationToken, Task<HttpResponse>>> _script = new();
    private readonly List<HttpAdapterContext> _calls = [];

    /// <summary>Gets or sets the behavior used when no scripted step remains. Defaults to HTTP 200.</summary>
    internal Func<HttpAdapterContext, CancellationToken, Task<HttpResponse>> Default { get; set; } =
        (_, _) => Task.FromResult(new HttpResponse { Status = 200 });

    internal IReadOnlyList<HttpAdapterContext> Calls
    {
        get
        {
            lock (_gate)
            {
                return [.. _calls];
            }
        }
    }

    internal int CallCount => Calls.Count;

    internal void EnqueueStatus(params int[] statuses)
    {
        foreach (var status in statuses)
        {
            EnqueueStep((_, _) => Task.FromResult(new HttpResponse { Status = status }));
        }
    }

    internal void EnqueueException(Exception exception) => EnqueueStep((_, _) => Task.FromException<HttpResponse>(exception));

    internal void EnqueueStep(Func<HttpAdapterContext, CancellationToken, Task<HttpResponse>> step)
    {
        lock (_gate)
        {
            _script.Enqueue(step);
        }
    }

    public Task<HttpResponse> SendAsync(HttpAdapterContext context, CancellationToken cancellationToken)
    {
        Func<HttpAdapterContext, CancellationToken, Task<HttpResponse>> step;

        lock (_gate)
        {
            _calls.Add(context);
            step = _script.Count > 0 ? _script.Dequeue() : Default;
        }

        return step(context, cancellationToken);
    }
}
