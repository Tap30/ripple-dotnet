# Ripple .NET SDK - Agent Guide

Guidance for working on `ripple-dotnet`. Read the workspace `AGENTS.md` and the
[Design and API Contract](../ripple/DESIGN_AND_CONTRACTS.md) first. Design history lives in
`../specs/002-add-dotnet-sdk/`.

## Layout

| Path | Responsibility |
| :--- | :--- |
| `src/Tapsi.Ripple/RippleClient.cs` | Client facade: lifecycle, track, identity, convenience events, telemetry wiring. |
| `RippleConfig.cs`, `ConfigValidator.cs`, `DispatcherConfig.cs` | Public config types, validation (HTTPS, ranges), resolved defaults. |
| `Dispatcher.cs`, `RingBuffer.cs`, `AsyncMutex.cs`, `Backoff.cs` | Buffer, batching, flush, TTL, retry, coalesced persistence. |
| `MetadataManager.cs`, `IdGenerator.cs`, `SdkVersion.cs` | Metadata store, ID generation, SDK name/version reported in events. |
| `Models/`, `Json/` | `Event` and platform types; `System.Text.Json` serialization of the wire format. |
| `Adapters/` | `IHttpAdapter`, `IStorageAdapter`, `ILoggerAdapter` and built-ins. |
| `Telemetry/` | Hook types, safe hook invocation, automatic telemetry reporter. |
| `Events/` | Predefined payloads and `EventsNamespace` (generated style; keep names equal to `ripple/EVENT_SPECS.md`). |
| `tests/Tapsi.Ripple.Tests/` | xUnit v3 tests, fakes in `Fakes/`, loopback tests in `Integration/`. |
| `tests/TEST_MAP.md` | Maps each TypeScript/Kotlin reference case to a .NET test (`[RefFact("file", n)]`). |
| `playground/` | Dummy server and interactive client (not packed, not in the solution). |
| `scripts/`, `.github/` | Gates (coverage, test map), smoke tests, CI/CD. |

## Commands

```sh
make test              # all tests on net10.0 and net8.0
make test-cover-check  # tests + 100% line coverage gate
make test-map-check    # reference test-map consistency
make fmt / fmt-check   # dotnet format
make lint              # build with warnings as errors
make check             # everything CI runs
```

Run commands from the repository root. The .NET 8 runtime is required for tests (both target frameworks run).
`make check` must pass before finishing any change.

## Conventions

- Server only; platform is always `{"type":"server"}`. SDK name is `ripple-dotnet`.
- Zero third-party runtime dependencies. HTTPS endpoints only. No hardcoded secrets.
- Only `InitAsync` and `FlushAsync` are async. `Dispose` sends nothing and clears identity.
- Time goes through `TimeProvider` so tests run on a fake clock.
- Coverage stays at 100%. An `[ExcludeFromCodeCoverage]` needs a justification (only `Dispatcher.ContainAsync` today).
- Every new reference-suite case needs a `[RefFact]` test and a row in `tests/TEST_MAP.md`.
- Behavior changes must update `ripple/` and be ported to every SDK.
- Versions come from the squash-merge PR title (Conventional Commits). Do not edit versions by hand.

## Known divergences

- HTTPS-only validation: the spec requires it; TypeScript and Kotlin do not enforce it.
- `EventsNamespace.OrderReviewed` exists (spec, Go, Kotlin); `ripple-ts` lacks it.
- No `BUFFER_FULL` drop reason: eviction is silent, as in TypeScript and the spec (Kotlin emits a hook).
- Anonymous ID is cleared on `Dispose` (spec, Go); Kotlin keeps it.
