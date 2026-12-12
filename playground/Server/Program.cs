using System.Text.Json;

var port = Environment.GetEnvironmentVariable("PORT") ?? "3000";
var builder = WebApplication.CreateBuilder(args);

builder.WebHost.UseUrls($"http://localhost:{port}");

var app = builder.Build();
var received = 0;

app.MapPost("/events", async (HttpRequest request) =>
{
    var apiKey = request.Headers["X-API-Key"].ToString();

    using var body = await JsonDocument.ParseAsync(request.Body);

    if (!body.RootElement.TryGetProperty("events", out var events) || events.ValueKind != JsonValueKind.Array)
    {
        return Results.BadRequest(new { error = "Body must be {\"events\": [...]}" });
    }

    Console.WriteLine($"Received {events.GetArrayLength()} event(s) (API key: {apiKey})");

    foreach (var evt in events.EnumerateArray())
    {
        Interlocked.Increment(ref received);
        Console.WriteLine($"  event: {evt.GetProperty("name").GetString()}");
        Console.WriteLine($"    {evt.GetRawText()}");
    }

    return Results.Ok(new { success = true });
});

app.MapGet("/count", () => Results.Ok(new { received }));

Console.WriteLine($"Playground server listening on http://localhost:{port} (POST /events, GET /count)");

app.Run();
