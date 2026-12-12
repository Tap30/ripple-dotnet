using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Tapsi.Ripple.Adapters;
using Tapsi.Ripple.Json;
using Tapsi.Ripple.Telemetry;

namespace Tapsi.Ripple;

/// <summary>
/// Owns the event buffer: enqueue, batching, serialized flush, retry with backoff, TTL, eviction, and persistence.
/// Enqueue never waits on network or storage; flushes and persistence run in the background.
/// </summary>
internal sealed class Dispatcher : IDisposable
{
    private readonly DispatcherConfig _config;
    private readonly IHttpAdapter _http;
    private readonly IStorageAdapter _storage;
    private readonly ILoggerAdapter _logger;
    private readonly TimeProvider _time;
    private readonly RingBuffer<Event> _buffer;
    private readonly object _gate = new();
    private readonly AsyncMutex _flushMutex = new();
    private readonly AsyncMutex _storageMutex = new();
    private readonly HashSet<Task> _background = [];
    private CancellationTokenSource _retryCts = new();
    private ITimer? _timer;
    private bool _persistQueued;
    private volatile bool _disposed;

    internal Dispatcher(DispatcherConfig config, IHttpAdapter http, IStorageAdapter storage)
    {
        if (config.MaxBufferSize < config.BatchSize)
        {
            throw new ArgumentException(
                $"Invalid configuration: maxBufferSize ({config.MaxBufferSize}) must be >= batchOptions.size ({config.BatchSize}). " +
                "The batch size will never be reached and events will be dropped unnecessarily.",
                nameof(config));
        }

        _config = config;
        _http = http;
        _storage = storage;
        _logger = config.Logger;
        _time = config.TimeProvider;
        _buffer = new RingBuffer<Event>(config.MaxBufferSize);
    }

    private enum SendResult
    {
        Done,
        Failed,
        Cancelled,
    }

    /// <summary>Gets the number of buffered events.</summary>
    internal int BufferSize
    {
        get
        {
            lock (_gate)
            {
                return _buffer.Count;
            }
        }
    }

    /// <summary>Adds an event to the buffer. Starts a flush when the batch size is reached, otherwise arms the one-shot timer.</summary>
    internal void Enqueue(Event value)
    {
        if (_disposed)
        {
            _logger.Warn("Cannot enqueue event: Dispatcher has been disposed");

            return;
        }

        int size;

        lock (_gate)
        {
            _buffer.Enqueue(value);
            size = _buffer.Count;
        }

        HookInvoker.Invoke(_config.Hooks.OnEnqueue, new EnqueueInfo(size), _logger, nameof(TelemetryHooks.OnEnqueue));

        // The in-memory buffer is the source of truth; persistence is a best-effort durability snapshot.
        RequestPersist();

        if (size >= _config.BatchSize)
        {
            RunInBackground(() => FlushAsync());
        }
        else
        {
            ScheduleFlush();
        }
    }

    /// <summary>
    /// Sends every queued event, serialized with any other flush. Delivery failures are reported through hooks and
    /// the logger, never thrown. Throws <see cref="OperationCanceledException"/> only when
    /// <paramref name="cancellationToken"/> interrupted the send (the unsent events are re-queued first).
    /// </summary>
    internal async Task FlushAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (_disposed)
        {
            return;
        }

        var cancelled = false;

        try
        {
            await _flushMutex.RunAtomicAsync(async () => cancelled = await FlushCoreAsync(cancellationToken).ConfigureAwait(false))
                .ConfigureAwait(false);
        }
        catch (MutexDisposedException)
        {
            return;
        }

        if (cancelled)
        {
            cancellationToken.ThrowIfCancellationRequested();
        }
    }

    /// <summary>Loads persisted events into the buffer and re-arms the dispatcher after a dispose.</summary>
    internal async Task RestoreAsync()
    {
        Reset();

        try
        {
            var stored = await _storage.LoadAsync().ConfigureAwait(false);
            int count;

            lock (_gate)
            {
                _buffer.FromArray(stored.ToArray());
                count = _buffer.Count;
            }

            if (count > 0)
            {
                ScheduleFlush();
            }
        }
        catch (Exception ex)
        {
            _logger.Error("Failed to restore events from storage", ex.Message);
        }
    }

    /// <summary>Cancels retries and the scheduled flush, clears the buffer, and closes storage. Sends nothing.</summary>
    public void Dispose()
    {
        _disposed = true;

        CancellationTokenSource retry;

        lock (_gate)
        {
            retry = _retryCts;
            _buffer.Clear();
            _persistQueued = false;
        }

        retry.Cancel();
        CancelTimer();
        _flushMutex.Release();
        _storageMutex.Release();
        RunInBackground(CloseStorageAsync);
    }

    /// <summary>Waits for every background flush and persistence task to finish. Used by tests for determinism.</summary>
    internal async Task DrainAsync()
    {
        while (true)
        {
            Task[] snapshot;

            lock (_background)
            {
                _background.RemoveWhere(task => task.IsCompleted);
                snapshot = [.. _background];
            }

            if (snapshot.Length == 0)
            {
                return;
            }

            await Task.WhenAll(snapshot).ConfigureAwait(false);
        }
    }

    private async Task<bool> FlushCoreAsync(CancellationToken userToken)
    {
        CancelTimer();

        if (IsBufferEmpty())
        {
            return false;
        }

        var ttl = _config.EventTtl;
        var now = ttl is null ? 0 : _time.GetUtcNow().ToUnixTimeMilliseconds();
        var totalEvents = 0;
        var totalBatches = 0;
        var dropped = 0;
        var batch = new List<Event>();
        long batchBytes = 0;

        while (TryDequeue(out var next))
        {
            if (
                ttl is { } limit
                && limit > TimeSpan.Zero
                && now - next.IssuedAt > (long)limit.TotalMilliseconds
            )
            {
                dropped++;

                continue;
            }

            long size;

            try
            {
                size = RippleJson.SerializedSize(next);
            }
            catch (Exception ex)
            {
                // An event that cannot be serialized would fail every send; drop only it and keep the rest.
                _logger.Error("Dropping an event that cannot be serialized", $"eventId={next.EventId}", Describe(ex));

                continue;
            }

            // Batch boundary: send the current batch when this event would exceed the count or payload limit.
            if (batch.Count > 0 && (batch.Count >= _config.BatchSize || batchBytes + size > _config.MaxPayloadSize))
            {
                totalEvents += batch.Count;
                totalBatches++;

                var result = await SendWithRetryAsync(batch, userToken).ConfigureAwait(false);

                if (result != SendResult.Done)
                {
                    ReportExpired(dropped);

                    // Re-queue the failed batch and the already-dequeued event; remaining buffered events are untouched.
                    await RequeueAsync([.. batch, next]).ConfigureAwait(false);

                    return result == SendResult.Cancelled;
                }

                batch = [];
                batchBytes = 0;
            }

            batch.Add(next);
            batchBytes += size;
        }

        ReportExpired(dropped);

        if (batch.Count == 0)
        {
            return false;
        }

        totalEvents += batch.Count;
        totalBatches++;

        HookInvoker.Invoke(_config.Hooks.OnFlush, new FlushInfo(totalEvents, totalBatches), _logger, nameof(TelemetryHooks.OnFlush));

        var last = await SendWithRetryAsync(batch, userToken).ConfigureAwait(false);

        if (last != SendResult.Done)
        {
            await RequeueAsync(batch).ConfigureAwait(false);

            return last == SendResult.Cancelled;
        }

        return false;
    }

    private async Task<SendResult> SendWithRetryAsync(List<Event> events, CancellationToken userToken)
    {
        CancellationToken retryToken;

        lock (_gate)
        {
            retryToken = _retryCts.Token;
        }

        using var linked = CancellationTokenSource.CreateLinkedTokenSource(retryToken, userToken);
        var token = linked.Token;

        var context = new HttpAdapterContext
        {
            Endpoint = _config.Endpoint,
            Events = events,
            Headers = new Dictionary<string, string>
            {
                [_config.ApiKeyHeader] = _config.ApiKey,
                ["Content-Type"] = "application/json",
            },
            ApiKeyHeader = _config.ApiKeyHeader,
        };

        for (var attempt = 0; ; attempt++)
        {
            int? status = null;
            Exception? error = null;

            try
            {
                var response = await _http.SendAsync(context, token).ConfigureAwait(false);

                status = response.Status;
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                return userToken.IsCancellationRequested ? SendResult.Cancelled : SendResult.Failed;
            }
            catch (Exception ex)
            {
                error = ex;
            }

            if (status is { } code)
            {
                if (code is >= 200 and < 300)
                {
                    // Awaited: storage must reflect the drained buffer before the flush completes, otherwise a
                    // crash and restore would re-send these events.
                    await PersistAsync().ConfigureAwait(false);
                    HookInvoker.Invoke(_config.Hooks.OnSendSuccess, new SendSuccessInfo(events.Count, code), _logger, nameof(TelemetryHooks.OnSendSuccess));

                    return SendResult.Done;
                }

                if (code is >= 400 and < 500)
                {
                    _logger.Warn("4xx client error, dropping events", $"status={code}", $"eventsCount={events.Count}");
                    await PersistAsync().ConfigureAwait(false);
                    HookInvoker.Invoke(_config.Hooks.OnDrop, new DropInfo(events.Count, DropReason.ClientError), _logger, nameof(TelemetryHooks.OnDrop));

                    return SendResult.Done;
                }

                if (code < 500)
                {
                    // 1xx and 3xx are unexpected: treat as a client error and drop.
                    _logger.Warn("Unexpected status code, dropping events", $"status={code}", $"eventsCount={events.Count}");
                    await PersistAsync().ConfigureAwait(false);

                    return SendResult.Done;
                }
            }

            var failure = error is null ? $"5xx: {status}" : Describe(error);

            if (error is not null)
            {
                _logger.Error("Network error occurred", failure);
            }

            if (attempt >= _config.RetryMaxAttempts)
            {
                _logger.Error(
                    error is null ? "5xx server error, max retries reached" : "Network error, max retries reached",
                    $"maxRetries={_config.RetryMaxAttempts}",
                    $"eventsCount={events.Count}");
                HookInvoker.Invoke(_config.Hooks.OnSendFailure, new SendFailureInfo(events.Count, failure, attempt), _logger, nameof(TelemetryHooks.OnSendFailure));

                return SendResult.Failed;
            }

            _logger.Warn(
                error is null ? "5xx server error, retrying" : "Network error, retrying",
                $"attempt={attempt + 1}",
                $"maxRetries={_config.RetryMaxAttempts}");

            var delayMs = Backoff.Calculate(
                attempt,
                _config.RetryMinDelay.TotalMilliseconds,
                _config.RetryMaxDelay.TotalMilliseconds,
                _config.RetryBackoffFactor,
                _config.Random);

            HookInvoker.Invoke(_config.Hooks.OnRetry, new RetryInfo(attempt + 1, delayMs), _logger, nameof(TelemetryHooks.OnRetry));

            try
            {
                await Backoff.DelayAsync(delayMs, _time, token).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                return userToken.IsCancellationRequested ? SendResult.Cancelled : SendResult.Failed;
            }
        }
    }

    /// <summary>
    /// Schedules a background persistence of the buffer, coalescing bursts: a save that is still waiting for the
    /// storage mutex snapshots the newest buffer when it runs, so a second request would only repeat its work.
    /// </summary>
    private void RequestPersist()
    {
        lock (_gate)
        {
            if (_persistQueued)
            {
                return;
            }

            _persistQueued = true;
        }

        RunInBackground(() => PersistAsync(coalesced: true));
    }

    private async Task PersistAsync(bool coalesced = false)
    {
        var snapshotTaken = false;

        try
        {
            await _storageMutex.RunAtomicAsync(async () =>
            {
                Event[] snapshot;

                lock (_gate)
                {
                    snapshot = _buffer.ToArray();
                    snapshotTaken = true;

                    if (coalesced)
                    {
                        _persistQueued = false;
                    }
                }

                await _storage.SaveAsync(snapshot).ConfigureAwait(false);
            }).ConfigureAwait(false);
        }
        catch (MutexDisposedException)
        {
            // Disposed while waiting: nothing to persist.
        }
        catch (StorageQuotaExceededException ex)
        {
            _logger.Warn(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.Error("Failed to persist events to storage", Describe(ex), $"queueSize={BufferSize}");
        }
        finally
        {
            if (coalesced && !snapshotTaken)
            {
                // Never reached the snapshot (for example the mutex was released): allow the next request through.
                lock (_gate)
                {
                    _persistQueued = false;
                }
            }
        }
    }

    /// <summary>Describes an exception by its message, or by its type name when the message is empty.</summary>
    private static string Describe(Exception exception) =>
        string.IsNullOrEmpty(exception.Message) ? exception.GetType().Name : exception.Message;

    /// <summary>Re-queues a failed batch ahead of any remaining buffered events and persists the result.</summary>
    private async Task RequeueAsync(List<Event> batch)
    {
        if (_disposed)
        {
            return;
        }

        lock (_gate)
        {
            Event[] merged = [.. batch, .. _buffer.ToArray()];

            _buffer.FromArray(merged);
        }

        await PersistAsync().ConfigureAwait(false);
    }

    private void ReportExpired(int dropped)
    {
        if (dropped > 0)
        {
            HookInvoker.Invoke(_config.Hooks.OnDrop, new DropInfo(dropped, DropReason.Expired), _logger, nameof(TelemetryHooks.OnDrop));
        }
    }

    private bool IsBufferEmpty()
    {
        lock (_gate)
        {
            return _buffer.IsEmpty;
        }
    }

    private bool TryDequeue(out Event value)
    {
        lock (_gate)
        {
            return _buffer.TryDequeue(out value!);
        }
    }

    /// <summary>Arms the one-shot flush timer unless one is already armed. The next enqueue arms a new one.</summary>
    private void ScheduleFlush()
    {
        lock (_gate)
        {
            // Checked under the lock so a dispose racing with an enqueue can never leave a timer behind.
            if (_disposed || _timer is not null)
            {
                return;
            }

            _timer = _time.CreateTimer(_ => OnTimer(), null, _config.BatchInterval, Timeout.InfiniteTimeSpan);
        }
    }

    private void OnTimer()
    {
        CancelTimer();
        RunInBackground(() => FlushAsync());
    }

    private void CancelTimer()
    {
        ITimer? timer;

        lock (_gate)
        {
            timer = _timer;
            _timer = null;
        }

        timer?.Dispose();
    }

    private void Reset()
    {
        _disposed = false;
        _flushMutex.Reset();
        _storageMutex.Reset();

        lock (_gate)
        {
            _retryCts.Dispose();
            _retryCts = new CancellationTokenSource();
        }
    }

    private async Task CloseStorageAsync()
    {
        try
        {
            await _storage.CloseAsync().ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.Error("Failed to close storage", ex.Message);
        }
    }

    /// <summary>Runs fire-and-forget work, containing every failure, and tracks it so tests can await completion.</summary>
    private void RunInBackground(Func<Task> work)
    {
        var task = ContainAsync(work);

        lock (_background)
        {
            _background.Add(task);
        }

        // Forget finished work so a long-running service does not accumulate tasks.
        _ = task.ContinueWith(
            finished =>
            {
                lock (_background)
                {
                    _background.Remove(finished);
                }
            },
            CancellationToken.None,
            TaskContinuationOptions.ExecuteSynchronously,
            TaskScheduler.Default);
    }

    // Coverage exclusion (the only one in the SDK): last-resort containment for fire-and-forget work. Every
    // operation run here already contains its own failures (send errors, storage errors, hook errors, poison
    // events), so this catch is defensive and cannot be reached without a bug; it exists so an unexpected
    // exception is logged instead of becoming an unobserved task exception.
    [ExcludeFromCodeCoverage(Justification = "Defensive last-resort containment; unreachable unless an operation has a bug.")]
    private async Task ContainAsync(Func<Task> work)
    {
        try
        {
            await work().ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.Error("Background operation failed", ex.Message);
        }
    }
}
