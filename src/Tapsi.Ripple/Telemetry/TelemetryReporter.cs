using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Tapsi.Ripple.Adapters;
using Tapsi.Ripple.Events;
using Tapsi.Ripple.Json;

namespace Tapsi.Ripple.Telemetry;

/// <summary>
/// Opt-in automatic SDK metric reporting. Hook invocations are buffered as <c>sdk_event_*</c> events (newest 50 kept)
/// and sent to the telemetry endpoint on an interval and once when the client is disposed. Reporting is
/// fire-and-forget and can never throw into the SDK.
/// </summary>
internal sealed class TelemetryReporter : IDisposable
{
    internal const int BufferCapacity = 50;
    internal static readonly TimeSpan DefaultFlushInterval = TimeSpan.FromSeconds(10);

    private readonly string _endpoint;
    private readonly string _apiKey;
    private readonly string _apiKeyHeader;
    private readonly IHttpAdapter _http;
    private readonly ILoggerAdapter _logger;
    private readonly TimeProvider _time;
    private readonly Context _context;
    private readonly object _gate = new();
    private readonly RingBuffer<Event> _buffer = new(BufferCapacity);
    private readonly HashSet<Task> _sends = [];
    private ITimer? _timer;
    private bool _disposed;

    private TelemetryReporter(
        TelemetryOptions options,
        string apiKey,
        string apiKeyHeader,
        IHttpAdapter http,
        ILoggerAdapter logger,
        TimeProvider time,
        Context context)
    {
        _endpoint = options.Endpoint;
        _apiKey = apiKey;
        _apiKeyHeader = apiKeyHeader;
        _http = http;
        _logger = logger;
        _time = time;
        _context = context;

        var interval = options.FlushInterval ?? DefaultFlushInterval;

        _timer = time.CreateTimer(_ => Flush(), null, interval, interval);
    }

    /// <summary>Provides the client state attached to every telemetry event.</summary>
    internal sealed class Context
    {
        internal required Func<string> GetAnonymousId { get; init; }

        internal required Func<string?> GetUserId { get; init; }

        internal required Func<IReadOnlyDictionary<string, JsonElement>?> GetMetadata { get; init; }
    }

    /// <summary>Creates a reporter, or returns <see langword="null"/> when reporting is off (no options, disabled, or no endpoint).</summary>
    internal static TelemetryReporter? Create(
        TelemetryOptions? options,
        string apiKey,
        string apiKeyHeader,
        IHttpAdapter http,
        ILoggerAdapter logger,
        TimeProvider time,
        Context context) =>
        options is null || options.Disabled || string.IsNullOrEmpty(options.Endpoint)
            ? null
            : new TelemetryReporter(options, apiKey, apiKeyHeader, http, logger, time, context);

    /// <summary>Returns hooks that report each occurrence and then call the user's hook.</summary>
    internal TelemetryHooks Wrap(TelemetryHooks user) =>
        new()
        {
            OnFlush = info =>
            {
                Report("sdk_event_flush", info);
                user.OnFlush?.Invoke(info);
            },
            OnSendSuccess = info =>
            {
                Report("sdk_event_send_success", info);
                user.OnSendSuccess?.Invoke(info);
            },
            OnSendFailure = info =>
            {
                Report("sdk_event_send_failure", info);
                user.OnSendFailure?.Invoke(info);
            },
            OnRetry = info =>
            {
                Report("sdk_event_retry", info);
                user.OnRetry?.Invoke(info);
            },
            OnDrop = info =>
            {
                Report("sdk_event_drop", info);
                user.OnDrop?.Invoke(info);
            },
            OnEnqueue = user.OnEnqueue,
        };

    /// <summary>Stops the timer and sends whatever is buffered. Reporting stays off afterwards.</summary>
    public void Dispose()
    {
        ITimer? timer;

        lock (_gate)
        {
            _disposed = true;
            timer = _timer;
            _timer = null;
        }

        timer?.Dispose();
        Flush();
    }

    /// <summary>Waits for every in-flight telemetry send. Used by tests for determinism.</summary>
    internal async Task DrainAsync()
    {
        while (true)
        {
            Task[] snapshot;

            lock (_gate)
            {
                _sends.RemoveWhere(task => task.IsCompleted);
                snapshot = [.. _sends];
            }

            if (snapshot.Length == 0)
            {
                return;
            }

            await Task.WhenAll(snapshot).ConfigureAwait(false);
        }
    }

    private void Report<T>(string name, T data)
        where T : notnull
    {
        lock (_gate)
        {
            if (_disposed)
            {
                return;
            }

            _buffer.Enqueue(new Event
            {
                Name = name,
                Payload = RippleJson.ToElement(data),
                IssuedAt = _time.GetUtcNow().ToUnixTimeMilliseconds(),
                EventId = IdGenerator.Generate(),
                AnonymousId = _context.GetAnonymousId(),
                UserId = _context.GetUserId(),
                SchemaVersion = PredefinedEvents.SchemaVersion,
                Metadata = _context.GetMetadata(),
                Sdk = SdkVersion.Info,
                Platform = Platform.Server,
            });
        }
    }

    private void Flush()
    {
        Event[] events;

        lock (_gate)
        {
            if (_buffer.IsEmpty)
            {
                return;
            }

            events = _buffer.ToArray();
            _buffer.Clear();
        }

        var send = SendAsync(events);

        lock (_gate)
        {
            _sends.Add(send);
        }

        // Forget finished sends so a long-running service does not accumulate tasks.
        _ = send.ContinueWith(
            finished =>
            {
                lock (_gate)
                {
                    _sends.Remove(finished);
                }
            },
            CancellationToken.None,
            TaskContinuationOptions.ExecuteSynchronously,
            TaskScheduler.Default);
    }

    private async Task SendAsync(Event[] events)
    {
        try
        {
            await _http.SendAsync(
                new HttpAdapterContext
                {
                    Endpoint = _endpoint,
                    Events = events,
                    Headers = new Dictionary<string, string> { [_apiKeyHeader] = _apiKey, ["Content-Type"] = "application/json" },
                    ApiKeyHeader = _apiKeyHeader,
                },
                CancellationToken.None).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            // Fire-and-forget: telemetry must never affect the application.
            _logger.Debug("Failed to send SDK telemetry", ex.Message);
        }
    }
}
