using System;
using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Tapsi.Ripple.Tests.Integration;

/// <summary>An in-process HTTP server on 127.0.0.1 (BCL only) that records requests and answers with scripted statuses.</summary>
internal sealed class LoopbackServer : IDisposable
{
    private readonly HttpListener _listener = new();
    private readonly CancellationTokenSource _stop = new();
    private readonly Task _loop;

    internal LoopbackServer()
    {
        Port = FreePort();
        _listener.Prefixes.Add($"http://127.0.0.1:{Port}/");
        _listener.Start();
        _loop = Task.Run(AcceptAsync);
    }

    internal int Port { get; }

    internal ConcurrentQueue<Received> Requests { get; } = new();

    /// <summary>Gets or sets the status for the n-th (1-based) request. Defaults to 200.</summary>
    internal Func<int, int> StatusFor { get; set; } = _ => 200;

    /// <summary>When set, every response waits for it first (a stalled server).</summary>
    internal Task? Stall { get; set; }

    internal int RequestCount => Requests.Count;

    public void Dispose()
    {
        _stop.Cancel();
        _listener.Close();

        try
        {
            _loop.Wait(TimeSpan.FromSeconds(5));
        }
        catch (AggregateException)
        {
            // The accept loop ends with an exception when the listener closes.
        }

        _stop.Dispose();
    }

    /// <summary>Reserves and releases a free port, so a closed port can also be used to simulate a network error.</summary>
    internal static int FreePort()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);

        listener.Start();

        var port = ((IPEndPoint)listener.LocalEndpoint).Port;

        listener.Stop();

        return port;
    }

    private async Task AcceptAsync()
    {
        while (!_stop.IsCancellationRequested)
        {
            HttpListenerContext context;

            try
            {
                context = await _listener.GetContextAsync();
            }
            catch (Exception ex) when (ex is HttpListenerException or ObjectDisposedException or InvalidOperationException)
            {
                return;
            }

            _ = Task.Run(() => HandleAsync(context));
        }
    }

    private async Task HandleAsync(HttpListenerContext context)
    {
        try
        {
            using var reader = new System.IO.StreamReader(context.Request.InputStream, Encoding.UTF8);
            var body = await reader.ReadToEndAsync();
            var headers = new System.Collections.Generic.Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            foreach (var key in context.Request.Headers.AllKeys)
            {
                if (key is not null)
                {
                    headers[key] = context.Request.Headers[key] ?? string.Empty;
                }
            }

            var number = Interlocked.Increment(ref _count);

            Requests.Enqueue(new Received(context.Request.HttpMethod, context.Request.Url!.PathAndQuery, headers, body, number));

            if (Stall is { } stall)
            {
                await stall;
            }

            context.Response.StatusCode = StatusFor(number);

            var payload = Encoding.UTF8.GetBytes("{\"success\":true}");

            context.Response.ContentType = "application/json";
            context.Response.ContentLength64 = payload.Length;
            await context.Response.OutputStream.WriteAsync(payload);
            context.Response.Close();
        }
        catch (Exception ex) when (ex is HttpListenerException or ObjectDisposedException or InvalidOperationException)
        {
            // The client went away or the listener closed.
        }
    }

    private int _count;

    internal sealed record Received(string Method, string PathAndQuery, System.Collections.Generic.Dictionary<string, string> Headers, string Body, int Number);
}
