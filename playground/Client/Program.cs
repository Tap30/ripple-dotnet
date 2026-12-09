using Playground.Client;
using Tapsi.Ripple;
using Tapsi.Ripple.Adapters;
using Tapsi.Ripple.Events;

var port = Environment.GetEnvironmentVariable("PORT") ?? "3000";
var storagePath = Environment.GetEnvironmentVariable("RIPPLE_EVENTS_FILE") ?? "ripple_events.json";

using var client = new RippleClient(new RippleConfig
{
    ApiKey = "playground-key",
    Endpoint = $"https://localhost:{port}/events",
    HttpAdapter = new LocalhostHttpAdapter(),
    StorageAdapter = new FileStorageAdapter(storagePath),
    LoggerAdapter = new ConsoleLoggerAdapter(LogLevel.Info),
    BatchOptions = new BatchOptions { Size = 10, Interval = TimeSpan.FromSeconds(5) },
});

await client.InitAsync();

Console.WriteLine($"Ripple playground (anonymous id: {client.GetAnonymousId()}, events file: {storagePath})");

var counter = 0;

while (true)
{
    Console.WriteLine();
    Console.WriteLine("1) Track custom event      5) Screen");
    Console.WriteLine("2) Identify demo user      6) Product viewed");
    Console.WriteLine("3) Clicked                 7) Set metadata");
    Console.WriteLine("4) Viewed                  8) Flush");
    Console.WriteLine("0) Flush and exit");
    Console.Write("> ");

    var choice = Console.ReadLine()?.Trim();

    switch (choice)
    {
        case "1":
            client.Track("playground.custom", new { sequence = ++counter });
            break;
        case "2":
            client.Identify("demo-user", new UserTraits { Email = "demo@example.test", FullName = "Demo User" });
            break;
        case "3":
            client.Clicked(new ClickedPayload { ElementId = "buy_button", ElementType = "button" });
            break;
        case "4":
            client.Viewed(new ViewedPayload { ElementId = "hero_section" });
            break;
        case "5":
            client.Screen(new ScreenPayload { Title = "Home", Url = "https://example.test/" });
            break;
        case "6":
            client.Events.ProductViewed(new ProductViewedPayload
            {
                Product = new Product { ProductId = "sku-1", ProductTitle = "T-Shirt", Price = new Money { Amount = 19.99m, Currency = "USD" }, Quantity = 1 },
            });
            break;
        case "7":
            client.SetMetadata("service", "playground");
            break;
        case "8":
            await client.FlushAsync();
            break;
        case "0" or null:
            await client.FlushAsync();
            Console.WriteLine("Bye");
            return;
        default:
            Console.WriteLine("Unknown option");
            break;
    }
}
