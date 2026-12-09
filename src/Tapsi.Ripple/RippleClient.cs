using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Tapsi.Ripple.Adapters;
using Tapsi.Ripple.Events;
using Tapsi.Ripple.Json;
using Tapsi.Ripple.Telemetry;

namespace Tapsi.Ripple;

/// <summary>
/// The Ripple client: tracks events, attaches identity and metadata, and delivers them in batches with retries.
/// All members are thread-safe. Create one client per process and share it.
/// </summary>
/// <remarks>
/// <see cref="Track(string, IReadOnlyDictionary{string, object?}?, string?)"/> and the other tracking methods never
/// wait on network or storage. For a graceful shutdown, call <c>await client.FlushAsync()</c> before
/// <see cref="Dispose"/>; disposing sends nothing.
/// </remarks>
public sealed class RippleClient : IDisposable
{
    private readonly object _gate = new();
    private readonly Dispatcher _dispatcher;
    private readonly IStorageAdapter _storage;
    private readonly ILoggerAdapter _logger;
    private readonly Func<Event, bool> _sampler;
    private readonly TimeProvider _time;
    private readonly MetadataManager _metadata = new();
    private readonly AsyncMutex _initMutex = new();
    private readonly RingBuffer<Event> _pending;
    private readonly TelemetryReporter? _telemetry;
    private string _anonymousId;
    private string? _userId;
    private bool _initialized;
    private bool _disposed;
    private Task? _autoInit;

    /// <summary>Initializes a new instance of the <see cref="RippleClient"/> class.</summary>
    /// <param name="config">The client configuration.</param>
    /// <exception cref="ArgumentException">A required option is missing or an option is invalid.</exception>
    public RippleClient(RippleConfig config)
        : this(config, TimeProvider.System, null)
    {
    }

    internal RippleClient(RippleConfig config, TimeProvider timeProvider, Func<double>? random)
    {
        ConfigValidator.Validate(config);

        _time = timeProvider;
        _logger = config.LoggerAdapter ?? new ConsoleLoggerAdapter(LogLevel.Warn);
        _sampler = config.EventSampler ?? (_ => true);
        _storage = config.StorageAdapter;
        _anonymousId = IdGenerator.Generate();

        var http = config.HttpAdapter ?? new HttpClientAdapter();
        var userHooks = config.Hooks ?? new TelemetryHooks();

        _telemetry = TelemetryReporter.Create(
            config.TelemetryOptions,
            config.ApiKey,
            config.ApiKeyHeader ?? DispatcherConfig.DefaultApiKeyHeader,
            http,
            _logger,
            timeProvider,
            new TelemetryReporter.Context
            {
                GetAnonymousId = GetAnonymousId,
                GetUserId = GetUserId,
                GetMetadata = _metadata.GetJsonSnapshot,
            });

        var hooks = _telemetry is null ? userHooks : _telemetry.Wrap(userHooks);
        var resolved = ConfigValidator.Resolve(config, hooks, _logger, timeProvider, random ?? Random.Shared.NextDouble);

        _pending = new RingBuffer<Event>(resolved.MaxBufferSize);
        _dispatcher = new Dispatcher(resolved, http, _storage);

        Events = new EventsNamespace(this, _logger);
    }

    /// <summary>Gets the typed namespace for predefined events, such as <c>client.Events.ProductViewed(...)</c>.</summary>
    public EventsNamespace Events { get; }

    /// <summary>
    /// Initializes the client: initializes storage and restores persisted events. Safe to call repeatedly and
    /// concurrently, and again after <see cref="Dispose"/>. Tracking before initialization completes is allowed:
    /// events are queued and processed in order afterwards.
    /// </summary>
    /// <param name="cancellationToken">Cancels waiting before initialization starts.</param>
    /// <returns>A task that completes when the client is initialized.</returns>
    public Task InitAsync(CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromCanceled(cancellationToken);
        }

        lock (_gate)
        {
            if (_initialized)
            {
                return Task.CompletedTask;
            }

            if (_disposed)
            {
                _disposed = false;
                _initMutex.Reset();
            }
        }

        return InitCoreAsync();
    }

    /// <summary>Tracks an event with an optional dictionary payload.</summary>
    /// <param name="name">The event name.</param>
    /// <param name="payload">The event data, or <see langword="null"/>.</param>
    /// <param name="schemaVersion">The schema version of the payload, or <see langword="null"/>.</param>
    /// <exception cref="ArgumentException">The name is empty or the payload cannot be serialized to a JSON object.</exception>
    public void Track(string name, IReadOnlyDictionary<string, object?>? payload = null, string? schemaVersion = null) =>
        TrackCore(RequireName(name), payload is null ? null : ToPayload(payload), schemaVersion);

    /// <summary>Tracks an event with a typed payload object.</summary>
    /// <typeparam name="TPayload">The payload type. It must serialize to a JSON object.</typeparam>
    /// <param name="name">The event name.</param>
    /// <param name="payload">The event data.</param>
    /// <param name="schemaVersion">The schema version of the payload, or <see langword="null"/>.</param>
    /// <exception cref="ArgumentException">The name is empty or the payload cannot be serialized to a JSON object.</exception>
    public void Track<TPayload>(string name, TPayload payload, string? schemaVersion = null)
        where TPayload : class =>
        TrackCore(RequireName(name), payload is null ? null : ToPayload(payload), schemaVersion);

    /// <summary>Sets a metadata value attached to every subsequent event.</summary>
    /// <param name="key">The metadata key.</param>
    /// <param name="value">The value. It must be serializable to JSON.</param>
    public void SetMetadata(string key, object? value) => _metadata.Set(key, value);

    /// <summary>Gets a shallow copy of all metadata.</summary>
    /// <returns>The metadata, or <see langword="null"/> when none is set.</returns>
    public IReadOnlyDictionary<string, object?>? GetMetadata() => _metadata.GetAll();

    /// <summary>Associates a user with the client and tracks a <c>user_identified</c> event.</summary>
    /// <param name="userId">The authenticated user's identifier.</param>
    /// <param name="traits">Profile attributes of the user.</param>
    public void Identify(string userId, UserTraits? traits = null)
    {
        ArgumentException.ThrowIfNullOrEmpty(userId);

        lock (_gate)
        {
            if (!_disposed)
            {
                _userId = userId;
            }
        }

        TrackPredefined(PredefinedEvents.UserIdentified, new UserIdentifiedPayload { UserId = userId, Traits = traits ?? new UserTraits() });
    }

    /// <summary>Gets the anonymous identifier. It is generated when the client is created and cleared by <see cref="Dispose"/>.</summary>
    /// <returns>The anonymous identifier, or an empty string after disposal.</returns>
    public string GetAnonymousId()
    {
        lock (_gate)
        {
            return _anonymousId;
        }
    }

    /// <summary>Gets the identified user's identifier.</summary>
    /// <returns>The user identifier, or <see langword="null"/> when no user is identified.</returns>
    public string? GetUserId()
    {
        lock (_gate)
        {
            return _userId;
        }
    }

    /// <summary>Tracks a click on a UI element.</summary>
    /// <param name="payload">The click data.</param>
    public void Clicked(ClickedPayload payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        TrackPredefined(PredefinedEvents.Clicked, payload);
    }

    /// <summary>Tracks a view impression of a UI element.</summary>
    /// <param name="payload">The view data.</param>
    public void Viewed(ViewedPayload payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        TrackPredefined(PredefinedEvents.Viewed, payload);
    }

    /// <summary>Tracks a screen or page view. The payload is required on the server.</summary>
    /// <param name="payload">The screen data.</param>
    public void Screen(ScreenPayload payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        TrackPredefined(PredefinedEvents.Screened, payload);
    }

    /// <summary>
    /// Sends every queued event now, serialized with any other flush. Delivery failures are reported through hooks and
    /// the logger and do not throw. Before initialization this waits for an in-flight automatic initialization.
    /// </summary>
    /// <param name="cancellationToken">Cancels the send. Unsent events are re-queued.</param>
    /// <returns>A task that completes when the flush finishes.</returns>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> interrupted the send.</exception>
    public async Task FlushAsync(CancellationToken cancellationToken = default)
    {
        Task? init;

        lock (_gate)
        {
            if (_disposed)
            {
                return;
            }

            init = _initialized ? null : _autoInit;
        }

        if (init is not null)
        {
            await init.WaitAsync(cancellationToken).ConfigureAwait(false);
        }

        await _dispatcher.FlushAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Cancels retries and timers, clears the in-memory buffer, resets identity and metadata, and closes storage.
    /// Nothing is sent: call <see cref="FlushAsync"/> first for a graceful shutdown. The client can be initialized again.
    /// </summary>
    public void Dispose()
    {
        lock (_gate)
        {
            _disposed = true;
            _initialized = false;
            _userId = null;
            _anonymousId = string.Empty;
            _autoInit = null;
            _pending.Clear();
        }

        _telemetry?.Dispose();
        _dispatcher.Dispose();
        _metadata.Clear();
        _initMutex.Release();
    }

    /// <summary>Gets the number of events waiting to be sent: those queued before initialization plus the dispatcher's buffer.</summary>
    internal int QueueSize
    {
        get
        {
            lock (_gate)
            {
                return _pending.Count + _dispatcher.BufferSize;
            }
        }
    }

    /// <summary>Tracks a predefined event with the predefined schema version.</summary>
    internal void TrackPredefined(string name, object payload) =>
        TrackCore(name, ToPayload(payload), PredefinedEvents.SchemaVersion);

    /// <summary>Waits for automatic initialization and every background delivery task. Used by tests for determinism.</summary>
    internal async Task DrainAsync()
    {
        Task? init;

        lock (_gate)
        {
            init = _autoInit;
        }

        if (init is not null)
        {
            await init.ConfigureAwait(false);
        }

        await _dispatcher.DrainAsync().ConfigureAwait(false);

        if (_telemetry is not null)
        {
            await _telemetry.DrainAsync().ConfigureAwait(false);
        }
    }

    private static string RequireName(string name)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);

        return name;
    }

    private static JsonElement ToPayload(object payload)
    {
        JsonElement element;

        try
        {
            element = RippleJson.ToElement(payload);
        }
        catch (Exception ex) when (ex is NotSupportedException or JsonException)
        {
            throw new ArgumentException("Payload cannot be serialized to JSON.", nameof(payload), ex);
        }

        if (element.ValueKind != JsonValueKind.Object)
        {
            throw new ArgumentException("Payload must serialize to a JSON object.", nameof(payload));
        }

        return element;
    }

    private Task InitCoreAsync() =>
        _initMutex.RunAtomicAsync(async () =>
        {
            lock (_gate)
            {
                if (_initialized)
                {
                    return;
                }
            }

            await _storage.InitAsync().ConfigureAwait(false);
            await _dispatcher.RestoreAsync().ConfigureAwait(false);

            lock (_gate)
            {
                if (_disposed)
                {
                    // Disposed while initializing: RestoreAsync re-armed the dispatcher, so stand it down again.
                    _dispatcher.Dispose();

                    return;
                }

                // Pending events are processed, in order, before new ones can be enqueued directly.
                while (_pending.TryDequeue(out var queued))
                {
                    _dispatcher.Enqueue(queued);
                }

                _initialized = true;
            }
        });

    private void TrackCore(string name, JsonElement? payload, string? schemaVersion)
    {
        string anonymousId;
        string? userId;

        lock (_gate)
        {
            if (_disposed)
            {
                _logger.Warn("Cannot track event: Client has been disposed");

                return;
            }

            anonymousId = _anonymousId;
            userId = _userId;
        }

        var trackedEvent = new Event
        {
            Name = name,
            Payload = payload,
            IssuedAt = _time.GetUtcNow().ToUnixTimeMilliseconds(),
            EventId = IdGenerator.Generate(),
            AnonymousId = anonymousId,
            UserId = userId,
            SchemaVersion = schemaVersion,
            Metadata = _metadata.GetJsonSnapshot(),
            Sdk = SdkVersion.Info,
            Platform = Platform.Server,
        };

        if (!ShouldTrack(trackedEvent))
        {
            return;
        }

        lock (_gate)
        {
            if (_disposed)
            {
                _logger.Warn("Cannot track event: Client has been disposed");

                return;
            }

            if (!_initialized)
            {
                // Queue until initialization completes; make sure it is running.
                _pending.Enqueue(trackedEvent);
                _autoInit ??= Task.Run(AutoInitAsync);

                return;
            }
        }

        _dispatcher.Enqueue(trackedEvent);
    }

    private bool ShouldTrack(Event trackedEvent)
    {
        try
        {
            return _sampler(trackedEvent);
        }
        catch (Exception ex)
        {
            // A faulty sampler must not lose data or break the caller: keep the event.
            _logger.Error("Event sampler threw; keeping the event", ex.Message);

            return true;
        }
    }

    private async Task AutoInitAsync()
    {
        try
        {
            await InitCoreAsync().ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.Error("Failed to initialize client", ex.Message);
        }
        finally
        {
            lock (_gate)
            {
                _autoInit = null;
            }
        }
    }
}
