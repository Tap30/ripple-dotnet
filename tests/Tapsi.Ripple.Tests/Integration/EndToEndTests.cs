using System;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using Tapsi.Ripple.Adapters;
using Tapsi.Ripple.Events;
using Xunit;

namespace Tapsi.Ripple.Tests.Integration;

/// <summary>The integrator scenario of <c>specs/002-add-dotnet-sdk/quickstart.md</c> section 4.</summary>
public class EndToEndTests
{
    [Fact]
    public async Task AnIntegratorCanUseEveryOperationAgainstARealServer()
    {
        using var server = new LoopbackServer();
        using var client = new RippleClient(new RippleConfig
        {
            ApiKey = "e2e-key",
            Endpoint = "https://localhost/events",
            StorageAdapter = new NoOpStorageAdapter(),
            HttpAdapter = new HttpClientAdapter(new HttpClient(new SchemeRewriteHandler(server.Port))),
            LoggerAdapter = new NoOpLoggerAdapter(),
        });

        client.SetMetadata("service", "checkout-api");
        client.Identify("user-42", new UserTraits { Email = "e2e@example.test", FullName = "E2E User" });
        client.Clicked(new ClickedPayload { ElementId = "checkout_button", ElementType = "button" });
        client.Viewed(new ViewedPayload { ElementId = "services_section" });
        client.Screen(new ScreenPayload { Title = "Checkout", Url = "https://shop.example.com/checkout" });
        client.Events.ProductViewed(new ProductViewedPayload
        {
            Product = new Product { ProductId = "sku-1", ProductTitle = "T-Shirt", Price = new Money { Amount = 19.99m, Currency = "USD" }, Quantity = 1 },
        });
        client.Track("order.created", new { orderId = "o-1", total = 39.98 });

        await client.FlushAsync(TestContext.Current.CancellationToken);

        using var body = JsonDocument.Parse(Assert.Single(server.Requests).Body);
        var events = body.RootElement.GetProperty("events").EnumerateArray().ToArray();

        Assert.Equal(
            ["user_identified", "clicked", "viewed", "screened", "product_viewed", "order.created"],
            events.Select(e => e.GetProperty("name").GetString()));

        foreach (var e in events)
        {
            Assert.False(string.IsNullOrEmpty(e.GetProperty("eventId").GetString()));
            Assert.Equal(client.GetAnonymousId(), e.GetProperty("anonymousId").GetString());
            Assert.Equal("user-42", e.GetProperty("userId").GetString());
            Assert.Equal("checkout-api", e.GetProperty("metadata").GetProperty("service").GetString());
            Assert.Equal("ripple-dotnet", e.GetProperty("sdk").GetProperty("name").GetString());
            Assert.False(string.IsNullOrEmpty(e.GetProperty("sdk").GetProperty("version").GetString()));
            Assert.Equal("""{"type":"server"}""", e.GetProperty("platform").GetRawText());
            Assert.True(e.GetProperty("issuedAt").GetInt64() > 1_600_000_000_000);
        }

        var product = events[4].GetProperty("payload").GetProperty("product");

        Assert.Equal("sku-1", product.GetProperty("productId").GetString());
        Assert.Equal(19.99m, product.GetProperty("price").GetProperty("amount").GetDecimal());
        Assert.Equal(JsonValueKind.Null, events[5].GetProperty("schemaVersion").ValueKind);
        Assert.Equal("1", events[4].GetProperty("schemaVersion").GetString());
    }

    [Fact]
    public async Task GracefulShutdownFlushesBeforeDisposing()
    {
        using var server = new LoopbackServer();
        var client = new RippleClient(new RippleConfig
        {
            ApiKey = "k",
            Endpoint = "https://localhost/events",
            StorageAdapter = new NoOpStorageAdapter(),
            HttpAdapter = new HttpClientAdapter(new HttpClient(new SchemeRewriteHandler(server.Port))),
            LoggerAdapter = new NoOpLoggerAdapter(),
        });

        client.Track("last.event");

        // The documented shutdown pattern.
        await client.FlushAsync(TestContext.Current.CancellationToken);
        client.Dispose();

        Assert.Single(server.Requests);
        Assert.Contains("last.event", server.Requests.Single().Body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task DisposingWithoutFlushingSendsNothing()
    {
        using var server = new LoopbackServer();
        var client = new RippleClient(new RippleConfig
        {
            ApiKey = "k",
            Endpoint = "https://localhost/events",
            StorageAdapter = new NoOpStorageAdapter(),
            HttpAdapter = new HttpClientAdapter(new HttpClient(new SchemeRewriteHandler(server.Port))),
            LoggerAdapter = new NoOpLoggerAdapter(),
            BatchOptions = new BatchOptions { Size = 10 },
        });

        client.Track("never.sent");
        await client.DrainAsync();
        client.Dispose();
        await client.DrainAsync();

        Assert.Equal(0, server.RequestCount);
    }
}
