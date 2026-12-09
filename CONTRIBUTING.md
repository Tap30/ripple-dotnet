# Contributing to Ripple .NET

Thanks for helping improve the SDK. Please read the [Code of Conduct](CODE_OF_CONDUCT.md) first.

## Setup

- .NET SDK 10.0 (see `global.json`) and the .NET 8 runtime (tests run on both `net10.0` and `net8.0`).
- `make`, `bash`, `python3` for the repository checks.

```sh
git clone https://github.com/Tap30/ripple-dotnet.git
cd ripple-dotnet
make check
```

## Workflow

1. Open an issue for non-trivial changes before starting.
2. Branch from `main`, make a focused change, and add tests with it.
3. Run `make check`. It runs the same checks as CI: format, warnings-as-errors build, tests with a 100% line coverage
   gate, the reference test-map, scripts self-tests, build, pack, a packaged-library smoke test, the playground smoke
   test, and a vulnerability audit.
4. Open a pull request. **The PR title decides the release**, because PRs are squash-merged and the title becomes the
   commit message:
   - `feat: ...` minor release
   - `fix: ...` patch release
   - `feat!: ...` or `fix!: ...` major release
   - `docs:`, `chore:`, `ci:`, `test:`, `refactor:`, `style:`, `perf:`, `build:` no release

   A bot comment on the PR shows the release the title will trigger.

## Behavior changes

The behavior is defined by the shared [Ripple contract](https://github.com/Tap30/ripple/blob/main/DESIGN_AND_CONTRACTS.md).
A change that alters covered behavior must update the contract and be ported to the other SDKs.

## Tests

- Tests mirror the TypeScript and Kotlin reference suites. Tag a ported case with `[RefFact("file", n)]` and keep
  `tests/TEST_MAP.md` in sync; `make test-map-check` enforces it.
- Use the fake clock (`TimeProvider`) rather than sleeping.
- Coverage must stay at 100%. Exclusions need an inline justification.

## Reporting security issues

See [SECURITY.md](SECURITY.md).
