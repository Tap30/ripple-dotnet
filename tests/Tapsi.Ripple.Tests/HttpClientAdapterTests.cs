using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Tapsi.Ripple.Adapters;
using Tapsi.Ripple.Tests.Fakes;
using Xunit;

namespace Tapsi.Ripple.Tests;

public class HttpClientAdapterTests
{
    private const string Endpoint = "https://api.test.com/events";

    private static readonly Dictionary<string, string> _defaultHeaders = new()
    {
        ["Content-Type"] = "application/json",
        ["X-API-Key"] = "test-key",
    };

    private static HttpAdapterContext Context(
        IReadOnlyList<Event>? events = null,
        string endpoint = Endpoint,
        IReadOnlyDictionary<string, string>? headers = null) =>
        new()
        {
            Endpoint = endpoint,
            Events = events ?? [TestEvents.Create("test_event", payload: new { key = "value" })],
            Headers = headers ?? _defaultHeaders,
            ApiKeyHeader = "X-API-Key",
        };

    private static (HttpClientAdapter Adapter, StubHttpMessageHandler Handler) Create(HttpStatusCode status, string? body = "{}")
    {
        var handler = new StubHttpMessageHandler(status, body);

        return (new HttpClientAdapter(new HttpClient(handler)), handler);
    }

    [RefFact("http-client", 1)]
    public void CreatesInstance()
    {
        Assert.NotNull(new HttpClientAdapter());
        Assert.NotNull(new HttpClientAdapter(new HttpClient()));
    }

    [RefFact("http-client", 2)]
    public async Task SendsEventsUsingHttpClient()
    {
        var (adapter, handler) = Create(HttpStatusCode.OK);
        var context = Context();

        var result = await adapter.SendAsync(context, CancellationToken.None);

        var request = Assert.Single(handler.Requests);

        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal(new Uri(Endpoint), request.Uri);
        Assert.Equal("test-key", request.Headers["X-API-Key"]);
        Assert.Equal("application/json", request.ContentType);

        using var body = JsonDocument.Parse(request.Body!);
        var sent = Assert.Single(body.RootElement.GetProperty("events").EnumerateArray());

        Assert.Equal("test_event", sent.GetProperty("name").GetString());
        Assert.Equal("value", sent.GetProperty("payload").GetProperty("key").GetString());
        Assert.Equal(200, result.Status);
    }

    [RefFact("http-client", 3)]
    public async Task HandlesSuccessfulResponse()
    {
        var (adapter, _) = Create(HttpStatusCode.OK);

        var result = await adapter.SendAsync(Context(), CancellationToken.None);

        Assert.Equal(200, result.Status);
        Assert.Equal(JsonValueKind.Object, result.Data!.Value.ValueKind);
    }

    [RefFact("http-client", 4)]
    public async Task HandlesFailedResponse()
    {
        var (adapter, _) = Create(HttpStatusCode.InternalServerError);

        var result = await adapter.SendAsync(Context(), CancellationToken.None);

        Assert.Equal(500, result.Status);
    }

    [RefFact("http-client", 5)]
    public async Task HandlesJsonParsingError()
    {
        var (adapter, _) = Create(HttpStatusCode.OK, "not json");

        var result = await adapter.SendAsync(Context(), CancellationToken.None);

        Assert.Equal(200, result.Status);
        Assert.Null(result.Data);
    }

    [RefFact("http-client", 6)]
    public async Task SkipsJsonParsingFor204NoContent()
    {
        var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.NoContent) { Content = new StringContent("{}") });
        var adapter = new HttpClientAdapter(new HttpClient(handler));

        var result = await adapter.SendAsync(Context(), CancellationToken.None);

        Assert.Equal(204, result.Status);
        Assert.Null(result.Data);
    }

    [RefFact("http-client", 7)]
    public async Task SkipsJsonParsingWhenContentLengthIsZero()
    {
        var (adapter, _) = Create(HttpStatusCode.OK, string.Empty);

        var result = await adapter.SendAsync(Context(), CancellationToken.None);

        Assert.Equal(200, result.Status);
        Assert.Null(result.Data);
    }

    [RefFact("http-client", 9)]
    public async Task HandlesEmptyEventsArray()
    {
        var (adapter, handler) = Create(HttpStatusCode.OK);

        await adapter.SendAsync(Context(events: []), CancellationToken.None);

        Assert.Equal("""{"events":[]}""", Assert.Single(handler.Requests).Body);
    }

    [RefFact("http-client", 10)]
    public async Task HandlesEmptyHeaders()
    {
        var (adapter, handler) = Create(HttpStatusCode.OK);

        var result = await adapter.SendAsync(Context(events: [], headers: new Dictionary<string, string>()), CancellationToken.None);

        Assert.Equal(200, result.Status);
        Assert.Empty(Assert.Single(handler.Requests).Headers);
    }

    [RefFact("http-client", 11)]
    public async Task HandlesCustomHeaders()
    {
        var (adapter, handler) = Create(HttpStatusCode.OK);
        var custom = new Dictionary<string, string> { ["X-Custom-Header"] = "custom-value", ["X-API-Key"] = "test-key" };

        await adapter.SendAsync(Context(headers: custom), CancellationToken.None);

        var request = Assert.Single(handler.Requests);

        Assert.Equal("custom-value", request.Headers["X-Custom-Header"]);
        Assert.Equal("test-key", request.Headers["X-API-Key"]);
    }

    [RefFact("http-client", 12)]
    public async Task HandlesSpecialCharactersInEndpoint()
    {
        var (adapter, handler) = Create(HttpStatusCode.OK);
        const string special = "https://api.test.com/events?foo=bar&baz=qux";

        await adapter.SendAsync(Context(endpoint: special), CancellationToken.None);

        var request = Assert.Single(handler.Requests);

        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal(new Uri(special), request.Uri);
    }

    [Fact]
    public async Task PropagatesNetworkErrorsAndCancellation()
    {
        var failing = new HttpClientAdapter(new HttpClient(new StubHttpMessageHandler(_ => throw new HttpRequestException("boom"))));

        await Assert.ThrowsAsync<HttpRequestException>(() => failing.SendAsync(Context(), CancellationToken.None));

        using var source = new CancellationTokenSource();
        await source.CancelAsync();

        var (adapter, _) = Create(HttpStatusCode.OK);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => adapter.SendAsync(Context(), source.Token));
    }

    [Fact]
    public async Task RejectsANullContext()
    {
        var (adapter, _) = Create(HttpStatusCode.OK);

        await Assert.ThrowsAsync<ArgumentNullException>(() => adapter.SendAsync(null!, CancellationToken.None));
    }
}
