# Tapsi.Ripple

A fault-tolerant event tracking SDK for server-side .NET.

Ripple is the Tap30 event tracking system. This package implements the shared Ripple contract for .NET services:
reliable delivery, batching, retries with exponential backoff, pluggable persistence, typed predefined CDP events, and
telemetry hooks. It targets `net10.0` and `net8.0`, has no third-party dependencies, and is server-only (events always
carry platform `{ "type": "server" }`).

## Documentation

- [Design and API Contract](https://github.com/Tap30/ripple/blob/main/DESIGN_AND_CONTRACTS.md): the design and API contract shared by every Ripple SDK.
- [Event Specs](https://github.com/Tap30/ripple/blob/main/EVENT_SPECS.md): typed events and shared payload types.
- [Security](https://github.com/Tap30/ripple/blob/main/guides/SECURITY.md),
  [Disaster Recovery](https://github.com/Tap30/ripple/blob/main/guides/DISASTER_RECOVERY.md),
  [Performance Tuning](https://github.com/Tap30/ripple/blob/main/guides/PERFORMANCE_TUNING.md)
- [Agent Guide](AGENTS.md): layout, commands, and conventions for working on this SDK.

## Installation

```sh
dotnet add package Tapsi.Ripple
```

## Quick start

```csharp
using Tapsi.Ripple;
using Tapsi.Ripple.Adapters;
using Tapsi.Ripple.Events;

using var client = new RippleClient(new RippleConfig
{
    ApiKey = Environment.GetEnvironmentVariable("RIPPLE_API_KEY")!,
    Endpoint = "https://api.example.com/events",
    StorageAdapter = new NoOpStorageAdapter(),
});

await client.InitAsync();

client.SetMetadata("service", "checkout-api");
client.Identify("user-1", new UserTraits { Email = "user@example.com" });
client.Clicked(new ClickedPayload { ElementId = "checkout_button" });
client.Track("checkout_started", new { step = 1 });

client.Events.ProductViewed(new ProductViewedPayload
{
    Product = new Product { ProductId = "sku-1", Price = new Money { Amount = 19.99m, Currency = "USD" } },
});

// Graceful shutdown: send what is buffered, then dispose.
await client.FlushAsync();
```

`Track`, `Identify`, `Clicked`, `Viewed`, `Screen`, and every `Events.*` method return immediately; delivery happens in
the background. Only `InitAsync` and `FlushAsync` are asynchronous.

## Configuration

`RippleConfig` properties. Omitted (`null`) options use their default; invalid values throw `ArgumentException` from the
constructor.

| Property | Default | Description |
| :--- | :--- | :--- |
| `ApiKey` | required | API authentication key. Read it from configuration, never hardcode it. |
| `Endpoint` | required | HTTPS endpoint of the Ripple API. Non-HTTPS URLs are rejected. |
| `StorageAdapter` | required | Persistence implementation. Use `NoOpStorageAdapter` to opt out. |
| `ApiKeyHeader` | `X-API-Key` | Header used to send the API key. |
| `BatchOptions.Interval` | 10 s | Auto-flush interval. |
| `BatchOptions.Size` | 10 | Events per batch; reaching it triggers a flush. |
| `BatchOptions.MaxPayloadSize` | 65536 | Maximum serialized bytes per batch. |
| `RetryOptions.MaxAttempts` | 3 | Retries per request. `0` disables retries. |
| `RetryOptions.MinDelay` | 1 s | Delay before the first retry. |
| `RetryOptions.MaxDelay` | 360 s | Backoff cap. |
| `RetryOptions.BackoffFactor` | 2 | Exponential backoff multiplier. |
| `MaxBufferSize` | 50 | Maximum events held; the oldest are evicted first. Must be at least `BatchOptions.Size`. |
| `EventTtl` | disabled | Drop events older than this at flush time. |
| `HttpAdapter` | `HttpClientAdapter` | Transport implementation. |
| `LoggerAdapter` | `ConsoleLoggerAdapter(Warn)` | Internal logging. |
| `EventSampler` | keep all | `Func<Event, bool>`; return `false` to drop an event. |
| `Hooks` | none | Telemetry hooks (below). |
| `TelemetryOptions` | none | Automatic SDK metric reporting; off unless an endpoint is set. |

## Delivery behavior

- Events are sent in order (FIFO), one flush at a time.
- `2xx`: delivered. `4xx` (including `429`): dropped, never retried. `5xx` and network errors: retried with
  exponential backoff and jitter, then re-queued and persisted for the next flush.
- When the buffer is full the oldest event is evicted. Events older than `EventTtl` are dropped at flush time.
- Events tracked before `InitAsync` completes are queued and sent in order afterwards. `InitAsync` is idempotent.
- `Dispose` stops timers and cancels in-flight work. It **sends nothing**: call `FlushAsync` first when you need delivery.
  After `Dispose`, `InitAsync` starts a fresh lifecycle with a new, empty identity.

## Adapters

Implement `IHttpAdapter`, `IStorageAdapter`, or `ILoggerAdapter` to plug in your own transport, persistence, or logging.
Storage adapters should throw `StorageQuotaExceededException` after saving what fits when a quota is exceeded.

## Telemetry hooks

```csharp
Hooks = new TelemetryHooks
{
    OnSendFailure = info => metrics.Increment("ripple.send_failure"),
    OnDrop = info => logger.LogWarning("Dropped {Count} events: {Reason}", info.EventCount, info.Reason),
},
```

Hooks: `OnFlush`, `OnSendSuccess`, `OnSendFailure`, `OnRetry`, `OnDrop`, `OnEnqueue`. A throwing hook never affects
tracking or delivery. Set `TelemetryOptions` to also report SDK metrics to a separate endpoint.

## Playground

[`playground/`](playground) has a dummy server and an interactive client with file-backed storage:

```sh
cd playground
make server   # terminal 1
make client   # terminal 2
```

## Development

```sh
make check   # format, lint, tests with the 100% coverage gate, test-map, build, pack, playground, audit
```

See [CONTRIBUTING.md](CONTRIBUTING.md). Releases are automated: the squash-merge PR title (Conventional Commits)
decides the next version.

## License

[MIT](LICENSE)
