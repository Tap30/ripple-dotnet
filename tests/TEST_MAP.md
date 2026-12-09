# Test Map: .NET vs TypeScript/Kotlin

**Purpose**: map every logical case in the reference test suites to a .NET test. Reference:
`ripple-ts/internals/core/*.test.ts`, `ripple-ts/packages/node/src/**/*.test.ts`, and
`ripple-kotlin/core/src/test/kotlin/cab/tapsi/ripple/core/`.

Each .NET test's xUnit `DisplayName` is `[<file> <n>] <reference title>`, where `<file> <n>` is the row key
below (TS titles are not unique within a file, so the number makes each name unique). `scripts/check-test-map.sh` verifies every `ported`/`adapted` row exists in `tests/`.

Status: **ported** (same behavior, same case), **adapted** (same behavior, .NET mechanics differ, reason given), **n/a** (language-specific artifact with no .NET equivalent, reason given), **pending** (not yet written).

Run `make test-map-check` and `make test-cover-check` for the acceptance gates. This file is generated from the reference suites; regenerate it when a reference suite changes.

## `buffer.test.ts` (39 cases) -> `RingBufferTests`

| # | Reference case | .NET test (DisplayName) | Status |
|---|---|---|---|
| 1 | should throw if capacity is less than 1 | [buffer 01] should throw if capacity is less than 1 | ported |
| 2 | should create buffer with given capacity | [buffer 02] should create buffer with given capacity | ported |
| 3 | should add element to empty buffer | [buffer 03] should add element to empty buffer | ported |
| 4 | should add multiple elements | [buffer 04] should add multiple elements | ported |
| 5 | should maintain FIFO order | [buffer 05] should maintain FIFO order | ported |
| 6 | should evict oldest element when at capacity | [buffer 06] should evict oldest element when at capacity | ported |
| 7 | should evict multiple oldest elements as more are added | [buffer 07] should evict multiple oldest elements as more are added | ported |
| 8 | should work with capacity of 1 | [buffer 08] should work with capacity of 1 | ported |
| 9 | should return null for empty buffer | [buffer 09] should return null for empty buffer | adapted: `TryDequeue` returns false instead of null |
| 10 | should remove and return first element | [buffer 10] should remove and return first element | ported |
| 11 | should maintain FIFO order | [buffer 11] should maintain FIFO order | ported |
| 12 | should handle single element | [buffer 12] should handle single element | ported |
| 13 | should return null after all elements dequeued | [buffer 13] should return null after all elements dequeued | adapted: `TryDequeue` returns false instead of null |
| 14 | should dequeue correctly after eviction | [buffer 14] should dequeue correctly after eviction | ported |
| 15 | should return empty array for empty buffer | [buffer 15] should return empty array for empty buffer | ported |
| 16 | should return all elements in order | [buffer 16] should return all elements in order | ported |
| 17 | should not modify buffer | [buffer 17] should not modify buffer | ported |
| 18 | should work with complex types | [buffer 18] should work with complex types | ported |
| 19 | should return correct order after wraparound | [buffer 19] should return correct order after wraparound | ported |
| 20 | should populate empty buffer | [buffer 20] should populate empty buffer | ported |
| 21 | should clear existing buffer | [buffer 21] should clear existing buffer | ported |
| 22 | should handle empty array | [buffer 22] should handle empty array | ported |
| 23 | should maintain order from array | [buffer 23] should maintain order from array | ported |
| 24 | should truncate to capacity keeping newest items | [buffer 24] should truncate to capacity keeping newest items | ported |
| 25 | should clear empty buffer | [buffer 25] should clear empty buffer | ported |
| 26 | should remove all elements | [buffer 26] should remove all elements | ported |
| 27 | should allow enqueue after clear | [buffer 27] should allow enqueue after clear | ported |
| 28 | should return 0 for empty buffer | [buffer 28] should return 0 for empty buffer | ported |
| 29 | should track size correctly | [buffer 29] should track size correctly | ported |
| 30 | should not exceed capacity | [buffer 30] should not exceed capacity | ported |
| 31 | should return true for empty buffer | [buffer 31] should return true for empty buffer | ported |
| 32 | should return false for non-empty buffer | [buffer 32] should return false for non-empty buffer | ported |
| 33 | should return true after clearing | [buffer 33] should return true after clearing | ported |
| 34 | should return true after dequeuing all | [buffer 34] should return true after dequeuing all | ported |
| 35 | should handle alternating enqueue/dequeue | [buffer 35] should handle alternating enqueue/dequeue | ported |
| 36 | should handle fill-drain-refill cycle | [buffer 36] should handle fill-drain-refill cycle | ported |
| 37 | should handle large number of elements with eviction | [buffer 37] should handle large number of elements with eviction | ported |
| 38 | should work with different types | [buffer 38] should work with different types | ported |
| 39 | should correctly wrap around multiple times | [buffer 39] should correctly wrap around multiple times | ported |

## `client.test.ts` (54 cases) -> `ConfigValidationTests / ClientTests`

| # | Reference case | .NET test (DisplayName) | Status |
|---|---|---|---|
| 1 | should throw error if storageAdapter is missing | [client 01] should throw error if storageAdapter is missing | ported |
| 2 | should throw error if apiKey is missing | [client 02] should throw error if apiKey is missing | ported |
| 3 | should throw error if endpoint is missing | [client 03] should throw error if endpoint is missing | ported |
| 4 | should throw error if batchOptions.interval is zero | [client 04] should throw error if batchOptions.interval is zero | ported |
| 5 | should throw error if batchOptions.interval is negative | [client 05] should throw error if batchOptions.interval is negative | ported |
| 6 | should throw error if batchOptions.size is zero | [client 06] should throw error if batchOptions.size is zero | ported |
| 7 | should throw error if batchOptions.size is negative | [client 07] should throw error if batchOptions.size is negative | ported |
| 8 | should throw error if batchOptions.maxPayloadSize is zero | [client 08] should throw error if batchOptions.maxPayloadSize is zero | ported |
| 9 | should throw error if retryOptions.maxAttempts is negative | [client 09] should throw error if retryOptions.maxAttempts is negative | ported |
| 10 | should throw error if retryOptions.minDelay is zero | [client 10] should throw error if retryOptions.minDelay is zero | ported |
| 11 | should throw error if retryOptions.maxDelay is zero | [client 11] should throw error if retryOptions.maxDelay is zero | ported |
| 12 | should throw error if retryOptions.backoffFactor is zero | [client 12] should throw error if retryOptions.backoffFactor is zero | ported |
| 13 | should throw error if maxBufferSize is zero | [client 13] should throw error if maxBufferSize is zero | ported |
| 14 | should throw error if maxBufferSize is negative | [client 14] should throw error if maxBufferSize is negative | ported |
| 15 | should throw error if eventSampler is not a function | n/a | n/a: `EventSampler` is a typed `Func<Event, bool>`; a non-function cannot be passed in C# |
| 16 | should initialize client | [client 16] should initialize client | ported |
| 17 | should not re-initialize if already initialized | [client 17] should not re-initialize if already initialized | ported |
| 18 | should handle concurrent init calls | [client 18] should handle concurrent init calls | ported |
| 19 | should auto-initialize on first track | [client 19] should auto-initialize on first track | ported |
| 20 | should track event with payload | [client 20] should track event with payload | ported |
| 21 | should track event without payload | [client 21] should track event without payload | ported |
| 22 | should include schemaVersion when provided | [client 22] should include schemaVersion when provided | ported |
| 23 | should default schemaVersion to null | [client 23] should default schemaVersion to null | ported |
| 24 | should include eventId | [client 24] should include eventId | ported |
| 25 | should include anonymousId | [client 25] should include anonymousId | ported |
| 26 | should include sdk info | [client 26] should include sdk info | adapted: SDK name is `ripple-dotnet` |
| 27 | should include platform information | [client 27] should include platform information | ported |
| 28 | should include timestamp | [client 28] should include timestamp | adapted: timestamp is asserted against the fake clock |
| 29 | should attach shared metadata to event | [client 29] should attach shared metadata to event | ported |
| 30 | should default metadata to null when none set | [client 30] should default metadata to null when none set | ported |
| 31 | should enqueue event when sampler returns true | [client 31] should enqueue event when sampler returns true | ported |
| 32 | should drop event when sampler returns false | [client 32] should drop event when sampler returns false | ported |
| 33 | should pass the constructed event to the sampler | [client 33] should pass the constructed event to the sampler | ported |
| 34 | should track user_identified event | [client 34] should track user_identified event | ported |
| 35 | should use PREDEFINED_SCHEMA_VERSION | [client 35] should use PREDEFINED_SCHEMA_VERSION | ported |
| 36 | should track clicked event | [client 36] should track clicked event | ported |
| 37 | should track viewed event | [client 37] should track viewed event | ported |
| 38 | should set metadata value | [client 38] should set metadata value | ported |
| 39 | should update existing metadata value | [client 39] should update existing metadata value | ported |
| 40 | should return a non-empty string | [client 40] should return a non-empty string | ported |
| 41 | should return null by default | [client 41] should return null by default | ported |
| 42 | should flush events | [client 42] should flush events | ported |
| 43 | should dispose client without error | [client 43] should dispose client without error | ported |
| 44 | should clear metadata on dispose | [client 44] should clear metadata on dispose | ported |
| 45 | should clear anonymousId on dispose | [client 45] should clear anonymousId on dispose | ported |
| 46 | should clear userId on dispose | [client 46] should clear userId on dispose | ported |
| 47 | should allow re-initialization after dispose | [client 47] should allow re-initialization after dispose | ported |
| 48 | should work normally after dispose and re-init | [client 48] should work normally after dispose and re-init | ported |
| 49 | should handle multiple dispose calls gracefully | [client 49] should handle multiple dispose calls gracefully | ported |
| 50 | should drop track calls after dispose without re-init | [client 50] should drop track calls after dispose without re-init | ported |
| 51 | should allow tracking after dispose and explicit re-init | [client 51] should allow tracking after dispose and explicit re-init | ported |
| 52 | should handle rapid track calls | [client 52] should handle rapid track calls | ported |
| 53 | should handle metadata changes between tracks | [client 53] should handle metadata changes between tracks | ported |
| 54 | should handle custom apiKeyHeader | [client 54] should handle custom apiKeyHeader | ported |

## `dispatcher.test.ts` (44 cases) -> `DispatcherTests`

| # | Reference case | .NET test (DisplayName) | Status |
|---|---|---|---|
| 1 | throws when maxBufferSize < batchOptions.size | [dispatcher 01] throws when maxBufferSize < batchOptions.size | ported |
| 2 | does not throw when maxBufferSize >= batchOptions.size | [dispatcher 02] does not throw when maxBufferSize >= batchOptions.size | ported |
| 3 | persists buffer to storage (fire-and-forget) | [dispatcher 03] persists buffer to storage (fire-and-forget) | ported |
| 4 | triggers auto-flush when batch size reached | [dispatcher 04] triggers auto-flush when batch size reached | ported |
| 5 | schedules flush when batch size not reached | [dispatcher 05] schedules flush when batch size not reached | adapted: timers and backoff run on a fake clock instead of fake timers or real sleeps |
| 6 | does not enqueue after disposal | [dispatcher 06] does not enqueue after disposal | ported |
| 7 | fires onEnqueue hook | [dispatcher 07] fires onEnqueue hook | ported |
| 8 | sends events and persists empty buffer on success | [dispatcher 08] sends events and persists empty buffer on success | ported |
| 9 | does nothing when buffer is empty | [dispatcher 09] does nothing when buffer is empty | ported |
| 10 | serializes concurrent flush calls via mutex | [dispatcher 10] serializes concurrent flush calls via mutex | ported |
| 11 | splits into multiple batches when buffer > batch size | [dispatcher 11] splits into multiple batches when buffer > batch size | ported |
| 12 | splits batch when maxPayloadSize exceeded | [dispatcher 12] splits batch when maxPayloadSize exceeded | ported |
| 13 | requeues failed batch + remaining events on mid-flush failure | [dispatcher 13] requeues failed batch + remaining events on mid-flush failure | ported |
| 14 | requeues trailing batch on failure | [dispatcher 14] requeues trailing batch on failure | ported |
| 15 | filters expired events by TTL | [dispatcher 15] filters expired events by TTL | adapted: timers and backoff run on a fake clock instead of fake timers or real sleeps |
| 16 | does not send when all events expired | [dispatcher 16] does not send when all events expired | adapted: timers and backoff run on a fake clock instead of fake timers or real sleeps |
| 17 | fires onFlush hook with correct counts | [dispatcher 17] fires onFlush hook with correct counts | ported |
| 18 | cancels scheduled timer on manual flush | [dispatcher 18] cancels scheduled timer on manual flush | adapted: timers and backoff run on a fake clock instead of fake timers or real sleeps |
| 19 | retries on 5xx and succeeds | [dispatcher 19] retries on 5xx and succeeds | ported |
| 20 | retries on network error and succeeds | [dispatcher 20] retries on network error and succeeds | ported |
| 21 | retries on non-Error throw | [dispatcher 21] retries on non-Error throw | adapted: .NET can only throw `Exception`s, so the non-Error throw is an exception with an empty message |
| 22 | requeues after max retries exhausted (5xx) | [dispatcher 22] requeues after max retries exhausted (5xx) | ported |
| 23 | requeues after max retries exhausted (network error) | [dispatcher 23] requeues after max retries exhausted (network error) | ported |
| 24 | drops events on 4xx without retry | [dispatcher 24] drops events on 4xx without retry | ported |
| 25 | drops events on unexpected status (3xx) | [dispatcher 25] drops events on unexpected status (3xx) | ported |
| 26 | fires onSendSuccess hook | [dispatcher 26] fires onSendSuccess hook | ported |
| 27 | fires onRetry hook with backoff delay | [dispatcher 27] fires onRetry hook with backoff delay | adapted: timers and backoff run on a fake clock instead of fake timers or real sleeps |
| 28 | enqueue during flush — new event is consumed by flush loop | [dispatcher 28] enqueue during flush — new event is consumed by flush loop | ported |
| 29 | enqueue after flush succeeds preserves new event in storage | [dispatcher 29] enqueue after flush succeeds preserves new event in storage | ported |
| 30 | loads persisted events and schedules flush | [dispatcher 30] loads persisted events and schedules flush | adapted: timers and backoff run on a fake clock instead of fake timers or real sleeps |
| 31 | handles empty storage gracefully | [dispatcher 31] handles empty storage gracefully | ported |
| 32 | logs error on load failure (Error) | [dispatcher 32] logs error on load failure (Error) | ported |
| 33 | logs error on load failure (non-Error) | [dispatcher 33] logs error on load failure (non-Error) | adapted: .NET can only throw `Exception`s, so the non-Error throw is an exception with an empty message |
| 34 | cancels scheduled flush | [dispatcher 34] cancels scheduled flush | adapted: timers and backoff run on a fake clock instead of fake timers or real sleeps |
| 35 | allows multiple dispose calls | [dispatcher 35] allows multiple dispose calls | ported |
| 36 | allows restore after disposal | [dispatcher 36] allows restore after disposal | ported |
| 37 | aborts in-flight retry delay on disposal (5xx) | [dispatcher 37] aborts in-flight retry delay on disposal (5xx) | adapted: timers and backoff run on a fake clock instead of fake timers or real sleeps |
| 38 | aborts in-flight retry delay on disposal (network error) | [dispatcher 38] aborts in-flight retry delay on disposal (network error) | adapted: timers and backoff run on a fake clock instead of fake timers or real sleeps |
| 39 | logs error when persist fails during enqueue | [dispatcher 39] logs error when persist fails during enqueue | ported |
| 40 | logs warning on StorageQuotaExceededError | [dispatcher 40] logs warning on StorageQuotaExceededError | ported |
| 41 | logs error when persist fails after successful send | [dispatcher 41] logs error when persist fails after successful send | ported |
| 42 | handles non-Error thrown from storage | [dispatcher 42] handles non-Error thrown from storage | adapted: .NET can only throw `Exception`s, so the non-Error throw is an exception with an empty message |
| 43 | evicts oldest events when maxBufferSize exceeded | [dispatcher 43] evicts oldest events when maxBufferSize exceeded | ported |
| 44 | truncates on restore when storage exceeds buffer capacity | [dispatcher 44] truncates on restore when storage exceeds buffer capacity | ported |

## `event-specs.test.ts` (5 cases) -> `EventSpecsTests`

| # | Reference case | .NET test (DisplayName) | Status |
|---|---|---|---|
| 1 | should return true for a predefined event name | [event-specs 01] should return true for a predefined event name | ported |
| 2 | should return true for every predefined event name | [event-specs 02] should return true for every predefined event name | ported |
| 3 | should return false for a custom event name | [event-specs 03] should return false for a custom event name | ported |
| 4 | should return false for an empty event name | [event-specs 04] should return false for an empty event name | ported |
| 5 | should return false for a name that is a prefix of a predefined event | [event-specs 05] should return false for a name that is a prefix of a predefined event | ported |

## `events-namespace.test.ts` (4 cases) -> `EventsNamespaceTests`

| # | Reference case | .NET test (DisplayName) | Status |
|---|---|---|---|
| 1 | should support all event categories | [events-namespace 01] should support all event categories | ported |
| 2 | should emit deprecation warning when appStateChanged is called with 'background' | [events-namespace 02] should emit deprecation warning when appStateChanged is called with 'background' | ported |
| 3 | should emit deprecation warning when appStateChanged is called with 'foreground' | [events-namespace 03] should emit deprecation warning when appStateChanged is called with 'foreground' | ported |
| 4 | should not emit deprecation warning for 'opened' or 'closed' states | [events-namespace 04] should not emit deprecation warning for 'opened' or 'closed' states | ported |

## `http-client.test.ts` (12 cases) -> `HttpClientAdapterTests`

| # | Reference case | .NET test (DisplayName) | Status |
|---|---|---|---|
| 1 | should create instance | [http-client 01] should create instance | ported |
| 2 | should send events using fetch | [http-client 02] should send events using fetch | adapted: asserts the `HttpClient` request (method, URI, headers, JSON body) instead of `fetch` arguments |
| 3 | should handle successful response | [http-client 03] should handle successful response | ported |
| 4 | should handle failed response | [http-client 04] should handle failed response | ported |
| 5 | should handle JSON parsing error | [http-client 05] should handle JSON parsing error | ported |
| 6 | should skip JSON parsing for 204 No Content | [http-client 06] should skip JSON parsing for 204 No Content | ported |
| 7 | should skip JSON parsing when content-length is 0 | [http-client 07] should skip JSON parsing when content-length is 0 | ported |
| 8 | should use keepalive flag | n/a | n/a: the fetch `keepalive` flag (page-unload delivery) has no `HttpClient` equivalent and no server meaning |
| 9 | should handle empty events array | [http-client 09] should handle empty events array | ported |
| 10 | should handle empty headers | [http-client 10] should handle empty headers | ported |
| 11 | should handle custom headers | [http-client 11] should handle custom headers | ported |
| 12 | should handle special characters in endpoint | [http-client 12] should handle special characters in endpoint | ported |

## `logger.test.ts` (8 cases) -> `LoggerTests`

| # | Reference case | .NET test (DisplayName) | Status |
|---|---|---|---|
| 1 | should log debug messages when level is DEBUG | [logger 01] should log debug messages when level is DEBUG | adapted: output is captured through an injected `TextWriter` instead of console spies; args are appended as text |
| 2 | should log info messages when level is INFO or lower | [logger 02] should log info messages when level is INFO or lower | adapted: output is captured through an injected `TextWriter` instead of console spies; args are appended as text |
| 3 | should log warn messages when level is WARN or lower | [logger 03] should log warn messages when level is WARN or lower | adapted: output is captured through an injected `TextWriter` instead of console spies; args are appended as text |
| 4 | should log error messages when level is ERROR or lower | [logger 04] should log error messages when level is ERROR or lower | adapted: output is captured through an injected `TextWriter` instead of console spies; args are appended as text |
| 5 | should not log messages above the configured level | [logger 05] should not log messages above the configured level | adapted: output is captured through an injected `TextWriter` instead of console spies; args are appended as text |
| 6 | should use WARN level by default | [logger 06] should use WARN level by default | adapted: output is captured through an injected `TextWriter` instead of console spies; args are appended as text |
| 7 | should not log any messages when level is NONE | [logger 07] should not log any messages when level is NONE | adapted: output is captured through an injected `TextWriter` instead of console spies; args are appended as text |
| 8 | should not call any console methods | [logger 08] should not call any console methods | adapted: output is captured through an injected `TextWriter` instead of console spies; args are appended as text |

## `metadata-manager.test.ts` (9 cases) -> `MetadataManagerTests`

| # | Reference case | .NET test (DisplayName) | Status |
|---|---|---|---|
| 1 | should set metadata value | [metadata-manager 01] should set metadata value | ported |
| 2 | should set multiple metadata values | [metadata-manager 02] should set multiple metadata values | ported |
| 3 | should overwrite existing metadata value | [metadata-manager 03] should overwrite existing metadata value | ported |
| 4 | should return null when no metadata set | [metadata-manager 04] should return null when no metadata set | ported |
| 5 | should return all metadata | [metadata-manager 05] should return all metadata | ported |
| 6 | should return a frozen cached snapshot | [metadata-manager 06] should return a frozen cached snapshot | ported |
| 7 | should invalidate cache on set | [metadata-manager 07] should invalidate cache on set | ported |
| 8 | should return true when no metadata set | [metadata-manager 08] should return true when no metadata set | ported |
| 9 | should return false when metadata is set | [metadata-manager 09] should return false when metadata is set | ported |

## `mutex.test.ts` (19 cases) -> `MutexTests`

| # | Reference case | .NET test (DisplayName) | Status |
|---|---|---|---|
| 1 | should allow single task to run immediately | [mutex 01] should allow single task to run immediately | ported |
| 2 | should serialize concurrent tasks | [mutex 02] should serialize concurrent tasks | ported |
| 3 | should handle multiple queued tasks | [mutex 03] should handle multiple queued tasks | ported |
| 4 | should release lock even if task throws error | [mutex 04] should release lock even if task throws error | ported |
| 5 | should allow next task after error | [mutex 05] should allow next task after error | ported |
| 6 | should return task result | [mutex 06] should return task result | ported |
| 7 | should handle synchronous tasks | [mutex 07] should handle synchronous tasks | ported |
| 8 | should report locked state correctly | [mutex 08] should report locked state correctly | ported |
| 9 | should handle empty task queue | [mutex 09] should handle empty task queue | ported |
| 10 | should preserve task execution order with mixed sync/async | [mutex 10] should preserve task execution order with mixed sync/async | ported |
| 11 | should reject queued tasks when released | [mutex 11] should reject queued tasks when released | ported |
| 12 | should reject new tasks after disposal | [mutex 12] should reject new tasks after disposal | ported |
| 13 | should reject new tasks with correct error message | [mutex 13] should reject new tasks with correct error message | ported |
| 14 | should reject queued tasks and new tasks after disposal | [mutex 14] should reject queued tasks and new tasks after disposal | ported |
| 15 | should handle disposal with empty queue | [mutex 15] should handle disposal with empty queue | ported |
| 16 | should handle multiple disposal calls safely | [mutex 16] should handle multiple disposal calls safely | ported |
| 17 | should allow reuse after reset | [mutex 17] should allow reuse after reset | ported |
| 18 | should reset all internal state | [mutex 18] should reset all internal state | ported |
| 19 | should handle reset without prior disposal | [mutex 19] should handle reset without prior disposal | ported |

## `utils.test.ts` (19 cases) -> `UtilsTests`

| # | Reference case | .NET test (DisplayName) | Status |
|---|---|---|---|
| 1 | should calculate backoff for attempt 0 | [utils 01] should calculate backoff for attempt 0 | adapted: jitter comes from an injected `Func<double>` instead of mocking `Math.random` |
| 2 | should calculate backoff for attempt 1 | [utils 02] should calculate backoff for attempt 1 | adapted: jitter comes from an injected `Func<double>` instead of mocking `Math.random` |
| 3 | should calculate backoff for attempt 2 | [utils 03] should calculate backoff for attempt 2 | adapted: jitter comes from an injected `Func<double>` instead of mocking `Math.random` |
| 4 | should calculate backoff for attempt 3 | [utils 04] should calculate backoff for attempt 3 | adapted: jitter comes from an injected `Func<double>` instead of mocking `Math.random` |
| 5 | should cap exponential at maxDelay | [utils 05] should cap exponential at maxDelay | adapted: jitter comes from an injected `Func<double>` instead of mocking `Math.random` |
| 6 | should respect custom minDelay | [utils 06] should respect custom minDelay | adapted: jitter comes from an injected `Func<double>` instead of mocking `Math.random` |
| 7 | should respect custom backoffFactor | [utils 07] should respect custom backoffFactor | adapted: jitter comes from an injected `Func<double>` instead of mocking `Math.random` |
| 8 | should include jitter in calculation | [utils 08] should include jitter in calculation | adapted: jitter comes from an injected `Func<double>` instead of mocking `Math.random` |
| 9 | should follow exponential formula | [utils 09] should follow exponential formula | adapted: jitter comes from an injected `Func<double>` instead of mocking `Math.random` |
| 10 | should return a promise | [utils 10] should return a promise | adapted: `Backoff.DelayAsync` on `TimeProvider`/`CancellationToken` replaces the promise-based `delay` and `AbortSignal` |
| 11 | should resolve after delay | [utils 11] should resolve after delay | adapted: `Backoff.DelayAsync` on `TimeProvider`/`CancellationToken` replaces the promise-based `delay` and `AbortSignal` |
| 12 | should work with fake timers | [utils 12] should work with fake timers | adapted: `Backoff.DelayAsync` on `TimeProvider`/`CancellationToken` replaces the promise-based `delay` and `AbortSignal` |
| 13 | should reject when signal is already aborted | [utils 13] should reject when signal is already aborted | adapted: `Backoff.DelayAsync` on `TimeProvider`/`CancellationToken` replaces the promise-based `delay` and `AbortSignal` |
| 14 | should cancel delay when signal is aborted | [utils 14] should cancel delay when signal is aborted | adapted: `Backoff.DelayAsync` on `TimeProvider`/`CancellationToken` replaces the promise-based `delay` and `AbortSignal` |
| 15 | should generate a string in valid UUID v4 format | [utils 15] should generate a string in valid UUID v4 format | ported |
| 16 | should generate unique UUIDs | [utils 16] should generate unique UUIDs | ported |
| 17 | should use native crypto.randomUUID if available | n/a | n/a: TS falls back to `Math.random` when Web Crypto is missing; .NET only has `Guid.NewGuid()`, so there is no fallback path |
| 18 | should use fallback Math.random when global crypto is undefined | n/a | n/a: TS falls back to `Math.random` when Web Crypto is missing; .NET only has `Guid.NewGuid()`, so there is no fallback path |
| 19 | should use fallback Math.random when crypto.randomUUID is undefined | n/a | n/a: TS falls back to `Math.random` when Web Crypto is missing; .NET only has `Guid.NewGuid()`, so there is no fallback path |

## `ripple-client.test.ts` (12 cases) -> `ServerClientTests`

| # | Reference case | .NET test (DisplayName) | Status |
|---|---|---|---|
| 1 | should create instance | [node-client 01] should create instance | ported |
| 2 | should initialize and load events | [node-client 02] should initialize and load events | ported |
| 3 | should not re-initialize | [node-client 03] should not re-initialize | ported |
| 4 | should report server platform | [node-client 04] should report server platform | adapted: asserts the delivered event's platform instead of a mock call argument |
| 5 | should track custom events with payload | [node-client 05] should track custom events with payload | ported |
| 6 | should include schemaVersion | [node-client 06] should include schemaVersion | ported |
| 7 | should include metadata from setMetadata | [node-client 07] should include metadata from setMetadata | ported |
| 8 | should include anonymousId | [node-client 08] should include anonymousId | ported |
| 9 | should track screened event with payload | [node-client 09] should track screened event with payload | ported |
| 10 | should dispose without error | [node-client 10] should dispose without error | ported |
| 11 | should allow re-init after dispose | [node-client 11] should allow re-init after dispose | ported |
| 12 | should work normally after re-init | [node-client 12] should work normally after re-init | ported |

## `noop-storage.test.ts` (5 cases) -> `NoOpStorageTests`

| # | Reference case | .NET test (DisplayName) | Status |
|---|---|---|---|
| 1 | should init without error | [node-noop-storage 01] should init without error | ported |
| 2 | should save without error | [node-noop-storage 02] should save without error | ported |
| 3 | should load empty array | [node-noop-storage 03] should load empty array | ported |
| 4 | should clear without error | [node-noop-storage 04] should clear without error | ported |
| 5 | should close without error | [node-noop-storage 05] should close without error | ported |

## `RippleConfigTest.kt` (4 cases) -> `ConfigValidationTests`

| # | Reference case | .NET test (DisplayName) | Status |
|---|---|---|---|
| 1 | config resolves legacy values when batch and retry options are absent | [kt-config 01] config resolves legacy values when batch and retry options are absent | adapted: Kotlin's legacy flat options do not exist in .NET; the case asserts default resolution |
| 2 | config resolves v2 options before legacy values | [kt-config 02] config resolves v2 options before legacy values | adapted: asserts that configured batch and retry options resolve ahead of defaults |
| 3 | config rejects invalid required values | [kt-config 03] config rejects invalid required values | adapted: validation messages follow the TypeScript text |
| 4 | config rejects invalid batch retry and buffer values | [kt-config 04] config rejects invalid batch retry and buffer values | ported |

## `RippleClientTest.kt` (19 cases) -> `ClientKotlinParityTests / ClientTelemetryTests`

| # | Reference case | .NET test (DisplayName) | Status |
|---|---|---|---|
| 1 | track initializes client and sends typed event with metadata ids platform and sdk | [kt-client 01] track initializes client and sends typed event with metadata ids platform and sdk | adapted: .NET tracks typed payloads as objects or dictionaries; there is no `RippleEvent` interface |
| 2 | untyped track converts map payload to json object | [kt-client 02] untyped track converts map payload to json object | adapted: .NET tracks typed payloads as objects or dictionaries; there is no `RippleEvent` interface |
| 3 | untyped track overload accepts name only and null payload | [kt-client 03] untyped track overload accepts name only and null payload | adapted: .NET tracks typed payloads as objects or dictionaries; there is no `RippleEvent` interface |
| 4 | companion create uses default ids sdk and null platform | [kt-client 04] companion create uses default ids sdk and null platform | adapted: the default client reports `ripple-dotnet` and the server platform (Kotlin reports a null platform) |
| 5 | companion created client can dispose and reinitialize with anonymous id | [kt-client 05] companion created client can dispose and reinitialize with anonymous id | adapted: per the contract (spec and TypeScript) the anonymous ID stays empty after dispose and init; Kotlin regenerates or keeps it |
| 6 | identify stores user id and emits predefined event | [kt-client 06] identify stores user id and emits predefined event | ported |
| 7 | predefined convenience methods emit expected event names | [kt-client 07] predefined convenience methods emit expected event names | adapted: app state changes go through `Events.AppStateChanged` (no `appOpened` helpers) |
| 8 | events namespace emits predefined event through client | [kt-client 08] events namespace emits predefined event through client | ported |
| 9 | automatic telemetry batches dispatcher hook events to telemetry endpoint | [kt-client 09] automatic telemetry batches dispatcher hook events to telemetry endpoint | ported |
| 10 | automatic telemetry respects disabled option | [kt-client 10] automatic telemetry respects disabled option | ported |
| 11 | automatic telemetry preserves user hooks | [kt-client 11] automatic telemetry preserves user hooks | ported |
| 12 | dispose flushes buffered telemetry | [kt-client 12] dispose flushes buffered telemetry | ported |
| 13 | metadata can be read and cleared | [kt-client 13] metadata can be read and cleared | adapted: .NET has no `clearMetadata`; dispose clears metadata |
| 14 | flush before initialization is ignored and queue size starts at zero | [kt-client 14] flush before initialization is ignored and queue size starts at zero | ported |
| 15 | flush after initialization sends queued event | [kt-client 15] flush after initialization sends queued event | ported |
| 16 | track after dispose is ignored and logged | [kt-client 16] track after dispose is ignored and logged | ported |
| 17 | dispose keeps identity state and persists queued events | [kt-client 17] dispose keeps identity state and persists queued events | adapted: per the contract dispose clears identity and sends nothing; the event persisted at enqueue time is what storage keeps |
| 18 | explicit init supports reinitialization after dispose | [kt-client 18] explicit init supports reinitialization after dispose | adapted: per the contract (spec and TypeScript) the anonymous ID stays empty after dispose and init; Kotlin regenerates or keeps it |
| 19 | id generator returns unique nonblank ids | [kt-client 19] id generator returns unique nonblank ids | ported |

## `DispatcherTest.kt` (29 cases) -> `DispatcherKotlinParityTests`

| # | Reference case | .NET test (DisplayName) | Status |
|---|---|---|---|
| 1 | dispatcher config rejects impossible buffer and batch sizes | [kt-dispatcher 01] dispatcher config rejects impossible buffer and batch sizes | adapted: per-field validation lives in `ConfigValidator`; the buffer/batch relationship is checked by the dispatcher |
| 2 | dispatcher config defaults are usable | [kt-dispatcher 02] dispatcher config defaults are usable | adapted: asserts the resolved defaults of `DispatcherConfig` |
| 3 | force flush on empty queue and flush after dispose are noops | [kt-dispatcher 03] force flush on empty queue and flush after dispose are noops | ported |
| 4 | enqueue below batch size persists snapshot without sending immediately | [kt-dispatcher 04] enqueue below batch size persists snapshot without sending immediately | ported |
| 5 | batch threshold sends events with headers and success hook | [kt-dispatcher 05] batch threshold sends events with headers and success hook | ported |
| 6 | force flush sends partial batch | [kt-dispatcher 06] force flush sends partial batch | ported |
| 7 | scheduled flush task runs and later threshold flush sends queued events | [kt-dispatcher 07] scheduled flush task runs and later threshold flush sends queued events | adapted: fake clock instead of sleeping |
| 8 | flush while another flush is in progress is skipped and logged | [kt-dispatcher 08] flush while another flush is in progress is skipped and logged | adapted: per the contract concurrent flushes are serialized by the mutex, not skipped |
| 9 | client error drops batch without retry | [kt-dispatcher 09] client error drops batch without retry | ported |
| 10 | unexpected non success status drops batch and persists empty queue | [kt-dispatcher 10] unexpected non success status drops batch and persists empty queue | ported |
| 11 | server error retries then succeeds | [kt-dispatcher 11] server error retries then succeeds | ported |
| 12 | network error retries then succeeds | [kt-dispatcher 12] network error retries then succeeds | ported |
| 13 | server error at max retries requeues and persists failed batch in fifo order | [kt-dispatcher 13] server error at max retries requeues and persists failed batch in fifo order | ported |
| 14 | payload size boundary requeues sent batch plus current event on failure | [kt-dispatcher 14] payload size boundary requeues sent batch plus current event on failure | ported |
| 15 | network error at max retries requeues and reports failure | [kt-dispatcher 15] network error at max retries requeues and reports failure | ported |
| 16 | network error without message reports exception class name | [kt-dispatcher 16] network error without message reports exception class name | adapted: an exception with an empty message is reported by its type name |
| 17 | interrupted retry sleep requeues without retrying again | [kt-dispatcher 17] interrupted retry sleep requeues without retrying again | adapted: caller cancellation of `FlushAsync` replaces thread interruption: events are re-queued and the cancellation is rethrown |
| 18 | event sampler drops sampled out events | [kt-dispatcher 18] event sampler drops sampled out events | adapted: the sampler runs in the client (no hook fires when it drops an event) |
| 19 | enqueue hook receives buffer size | [kt-dispatcher 19] enqueue hook receives buffer size | ported |
| 20 | expired events are dropped before send | [kt-dispatcher 20] expired events are dropped before send | ported |
| 21 | buffer full drops oldest event | [kt-dispatcher 21] buffer full drops oldest event | adapted: Kotlin emits a `BUFFER_FULL` drop hook; TypeScript and the spec evict silently, so no hook fires (reported to the maintainers) |
| 22 | failed requeue trims existing buffer when buffer is full | [kt-dispatcher 22] failed requeue trims existing buffer when buffer is full | adapted: Kotlin emits a `BUFFER_FULL` drop hook; TypeScript and the spec evict silently, so no hook fires (reported to the maintainers) |
| 23 | restore loads persisted events and caps to buffer size | [kt-dispatcher 23] restore loads persisted events and caps to buffer size | ported |
| 24 | restore logs and keeps empty queue when storage load fails | [kt-dispatcher 24] restore logs and keeps empty queue when storage load fails | ported |
| 25 | dispose persists queued events and ignores later enqueue | [kt-dispatcher 25] dispose persists queued events and ignores later enqueue | adapted: per the contract dispose clears the buffer instead of persisting it |
| 26 | dispose is idempotent | [kt-dispatcher 26] dispose is idempotent | adapted: idempotent dispose without Kotlin's debug log line |
| 27 | dispose logs storage save failure | [kt-dispatcher 27] dispose logs storage save failure | adapted: dispose closes storage; the failure to close is logged (there is no save on dispose) |
| 28 | async buffer persistence logs storage save failure | [kt-dispatcher 28] async buffer persistence logs storage save failure | ported |
| 29 | storage save failure without message logs exception class name | [kt-dispatcher 29] storage save failure without message logs exception class name | adapted: an exception with an empty message is reported by its type name |

## `CoreConcurrencyTest.kt` (6 cases) -> `DispatcherConcurrencyTests / ClientConcurrencyTests`

| # | Reference case | .NET test (DisplayName) | Status |
|---|---|---|---|
| 1 | concurrent track calls initialize once and preserve all events | [kt-concurrency 01] concurrent track calls initialize once and preserve all events | ported |
| 2 | concurrent metadata writes and tracks keep complete metadata snapshot | [kt-concurrency 02] concurrent metadata writes and tracks keep complete metadata snapshot | ported |
| 3 | concurrent dispatcher enqueue keeps queue consistent before flush | [kt-concurrency 03] concurrent dispatcher enqueue keeps queue consistent before flush | adapted: tasks instead of thread pools; flushes are serialized, not skipped |
| 4 | concurrent forced flushes send a queued batch once | [kt-concurrency 04] concurrent forced flushes send a queued batch once | adapted: tasks instead of thread pools; flushes are serialized, not skipped |
| 5 | dispose racing with enqueue is idempotent and leaves dispatcher drained | [kt-concurrency 05] dispose racing with enqueue is idempotent and leaves dispatcher drained | adapted: tasks instead of thread pools; flushes are serialized, not skipped |
| 6 | track racing with dispose does not throw or leak queued events | [kt-concurrency 06] track racing with dispose does not throw or leak queued events | ported |

## `MetadataManagerTest.kt` (3 cases) -> `MetadataManagerTests`

| # | Reference case | .NET test (DisplayName) | Status |
|---|---|---|---|
| 1 | metadata starts empty and returns cached immutable snapshots | [kt-metadata 01] metadata starts empty and returns cached immutable snapshots | ported |
| 2 | metadata snapshot changes after mutation and clear | [kt-metadata 02] metadata snapshot changes after mutation and clear | adapted: an empty manager returns null (spec and TypeScript) instead of Kotlin's empty map |
| 3 | metadata supports concurrent writes | [kt-metadata 03] metadata supports concurrent writes | ported |

## `EventSpecsTest.kt` (11 cases) -> `EventSpecsTests`

| # | Reference case | .NET test (DisplayName) | Status |
|---|---|---|---|
| 1 | isPredefinedEvent recognizes exact predefined names only | [kt-event-specs 01] isPredefinedEvent recognizes exact predefined names only | ported |
| 2 | checkout order excludes identifiers from its serialized payload | [kt-event-specs 02] checkout order excludes identifiers from its serialized payload | adapted: serialization is asserted on the JSON produced by System.Text.Json |
| 3 | events namespace supports all event categories | [kt-event-specs 03] events namespace supports all event categories | ported |
| 4 | predefined event encodes payload as json object and omits nulls | [kt-event-specs 04] predefined event encodes payload as json object and omits nulls | ported |
| 5 | predefined event preserves nested money category and custom properties | [kt-event-specs 05] predefined event preserves nested money category and custom properties | ported |
| 6 | app state serializes with declared serial name | [kt-event-specs 06] app state serializes with declared serial name | ported |
| 7 | legacy app states emit deprecation warnings | [kt-event-specs 07] legacy app states emit deprecation warnings | ported |
| 8 | opened and closed app states do not emit deprecation warnings | [kt-event-specs 08] opened and closed app states do not emit deprecation warnings | ported |
| 9 | identified user payload includes traits and custom properties | [kt-event-specs 09] identified user payload includes traits and custom properties | ported |
| 10 | cart events encode cart object and custom properties | [kt-event-specs 10] cart events encode cart object and custom properties | ported |
| 11 | address and coupon preserve custom properties | [kt-event-specs 11] address and coupon preserve custom properties | ported |

## `JsonPayloadMapperTest.kt` (5 cases) -> `EventSpecsTests`

| # | Reference case | .NET test (DisplayName) | Status |
|---|---|---|---|
| 1 | map payload converts supported primitive and nested values to json | [kt-json-payload 01] map payload converts supported primitive and nested values to json | adapted: dictionary payloads are converted to JSON by `Track` |
| 2 | map payload stringifies unknown value types | n/a | n/a: Kotlin stringifies unknown value types; .NET serializes any value with System.Text.Json |
| 3 | json object converts back to payload map and removes nulls | n/a | n/a: Kotlin-only `toPayloadMap`: .NET exposes the payload as a `JsonElement` |
| 4 | default event returns provided json payload | n/a | n/a: Kotlin-only `DefaultRippleEvent` wrapper type |
| 5 | default metadata returns provided map | n/a | n/a: Kotlin-only `DefaultRippleMetadata` wrapper type |

## `LogMessageFormatterTest.kt` (2 cases) -> `LoggerTests`

| # | Reference case | .NET test (DisplayName) | Status |
|---|---|---|---|
| 1 | format appends args to message | [kt-log-formatter 01] format appends args to message | adapted: the formatter is the console logger's output format (`[Ripple] message args`) |
| 2 | format leaves message unchanged when args are empty | [kt-log-formatter 02] format leaves message unchanged when args are empty | adapted: the formatter is the console logger's output format (`[Ripple] message args`) |

Totals: TS core 213, TS node 17, Kotlin 79.

## Gaps

Guarantees required by the spec but absent from the reference suites, and the .NET tests added for them:

- **429**: dropped without retry like any 4xx (the current spec lists retrying 429 as a future improvement). Tests: `DispatcherEdgeTests.DropsEventsOn429WithoutRetry`, `DeliveryIntegrationTests.ClientErrorsDropTheEventsWithoutRetry`.
- **HTTPS-only endpoint**: required by the spec (FR-018) but not enforced or tested by TypeScript or Kotlin (Go enforces it). Tests: `ConfigValidationTests.ThrowsErrorIfEndpointIsNotHttps`.
- **`orderReviewed` in the events namespace**: the spec, Go and Kotlin have it; `ripple-ts` `events-namespace.ts` does not (reported to the maintainers). Test: `EventsNamespaceTests.SupportsAllEventCategories`.
- **A single event larger than the max payload size** is sent alone. Test: `DispatcherEdgeTests.ASingleEventLargerThanTheMaxPayloadSizeIsStillSentAlone`.
- **Storage quota exceeded** logs a warning with counts (TypeScript dispatcher case 40) and the exception shape is checked by `PublicApiSurfaceTests`.
- **An event that cannot be serialized** is dropped and logged without losing the rest of the batch. Test: `DispatcherEdgeTests.AnEventThatCannotBeSerializedIsDroppedAndTheRestAreSent`.
- **Telemetry is opt-in** (no reporting without an endpoint, or when disabled), flushes on an interval and on dispose, keeps the newest 50 events, and serializes drop reasons in snake_case. Tests: `TelemetryTests`.
- **Throwing hooks** never affect tracking or flushing. Tests: `HookTests`.
- **Failed batch re-queued ahead of newer events** across flushes. Test: `DispatcherEdgeTests.AFailedBatchIsSentAheadOfNewerEventsOnTheNextFlush`.
- **Pre-init queueing in order**, graceful shutdown (`FlushAsync` then `Dispose`), and dispose sending nothing. Tests: `ClientTests.QueuesEventsTrackedBeforeInitAndSendsThemInOrder`, `EndToEndTests`.
- **SC-007 / SC-008**: `PerformanceTests` (p99 `Track` latency under 50 ms with a stalled server; 100,000 events from 16 producers lose none and duplicate none).
